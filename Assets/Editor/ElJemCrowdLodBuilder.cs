using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ElJem.Editor
{
    /// <summary>
    /// Generates simplified 1-material 3D LOD meshes (LOD1 skinned + LOD2 static seated/standing/cheering)
    /// and a lightweight Crowd_Simple_Animator controller so Roman_ElJem keeps ~200+ 3D spectators
    /// at high frame rates without deleting the audience.
    /// </summary>
    public static class ElJemCrowdLodBuilder
    {
        private const string OutputRoot = "Assets/Resources/ElJemCrowdLODs";

        private static readonly string[] CrowdTemplates =
        {
            "CH2_CROWD_01",
            "CH2_CROWD_02",
            "CH2_CROWD_03",
            "CH2_CROWD_04",
            "CH2_CROWD_05",
            "CH2_CROWD_06",
            "CH2_CROWD_07",
            "CH2_CROWD_08",
            "CH2_CROWD_09",
            "CH2_CROWD_10",
            "CH2_ORDINARY_SPEC",
            "CH2_SPECTATOR",
            "CH2_SPEC_ELDER",
            "CH2_SPEC_F1",
            "CH2_SPEC_M2",
            "CH2_GAIUS",
            "CH2_OFFICIAL",
            "CH2_VENDOR",
            "CH2_WATER_CARRIER"
        };

        [MenuItem("El Jem/Build Crowd LOD Assets & Simple Animator")]
        public static string BuildAllCrowdLods()
        {
            if (Application.isPlaying)
                throw new InvalidOperationException("Run Crowd LOD builder outside Play Mode.");

            EnsureFolder("Assets/Resources");
            EnsureFolder(OutputRoot);
            EnsureCrowdLayer();

            BuildSimpleCrowdAnimator();

            AnimationClip standClip = LoadClip("Assets/Characters/Shared/Animations/KinemIQ/FBX/Idle_relaxed.fbx");
            AnimationClip sitClip = LoadClip("Assets/Characters/Shared/Animations/KinemIQ/FBX/Idle_sitting.fbx");
            AnimationClip cheerClip = LoadClip("Assets/Characters/Shared/Animations/KinemIQ/FBX/Action_dance.fbx")
                                   ?? LoadClip("Assets/Characters/Shared/Animations/KinemIQ/FBX/Action_interact.fbx");

            int builtCount = 0;
            long originalTrisTotal = 0;
            long lod1TrisTotal = 0;
            long lod2TrisTotal = 0;

            foreach (string templateName in CrowdTemplates)
            {
                GameObject prefab = Resources.Load<GameObject>("ElJemCharacters/" + templateName);
                if (prefab == null)
                    continue;

                var smr = prefab.GetComponentInChildren<SkinnedMeshRenderer>(true);
                if (smr == null || smr.sharedMesh == null)
                    continue;

                originalTrisTotal += smr.sharedMesh.triangles.Length / 3;

                string folder = $"{OutputRoot}/{templateName}";
                EnsureFolder(folder);

                // 1. Build 512x512 Texture Atlas + single GPU-instanced URP/Lit material
                Dictionary<int, Rect> submeshAtlasRects;
                Material lodMat = BuildAtlasAndMaterial(templateName, smr, folder, out submeshAtlasRects);

                // 2. Build LOD1 Skinned Mesh (~3.5k-5.5k tris, 1 submesh, bone weights preserved)
                Mesh lod1Mesh = BuildSimplifiedSkinnedMesh(smr.sharedMesh, submeshAtlasRects, cellSize: 0.036f);
                lod1Mesh.name = templateName + "_LOD1_Skinned";
                lod1TrisTotal += lod1Mesh.triangles.Length / 3;
                string lod1Path = $"{folder}/{templateName}_LOD1.asset";
                SaveMeshAsset(lod1Mesh, lod1Path);
                lod1Mesh = AssetDatabase.LoadAssetAtPath<Mesh>(lod1Path);

                // 3. Build LOD2 Static 3D Meshes (Stand, Seated, Cheer) (~1.1k-1.7k tris, 1 submesh)
                Mesh lod2Stand = BakeAndSimplifyStaticPose(prefab, standClip, 0.35f, submeshAtlasRects, 0.055f, templateName + "_LOD2_Stand");
                Mesh lod2Seated = BakeAndSimplifyStaticPose(prefab, sitClip, 0.35f, submeshAtlasRects, 0.055f, templateName + "_LOD2_Seated");
                Mesh lod2Cheer = BakeAndSimplifyStaticPose(prefab, cheerClip, 0.45f, submeshAtlasRects, 0.055f, templateName + "_LOD2_Cheer");
                lod2TrisTotal += lod2Stand.triangles.Length / 3;

                string standPath = $"{folder}/{templateName}_LOD2_Stand.asset";
                string sitPath = $"{folder}/{templateName}_LOD2_Seated.asset";
                string cheerPath = $"{folder}/{templateName}_LOD2_Cheer.asset";
                SaveMeshAsset(lod2Stand, standPath);
                SaveMeshAsset(lod2Seated, sitPath);
                SaveMeshAsset(lod2Cheer, cheerPath);

                // 4. Save Bundle ScriptableObject in Resources/ElJemCrowdLODs/<Template>_LOD.asset
                string bundlePath = $"{OutputRoot}/{templateName}_LOD.asset";
                var bundle = AssetDatabase.LoadAssetAtPath<Crowd.CrowdLodBundle>(bundlePath);
                if (bundle == null)
                {
                    bundle = ScriptableObject.CreateInstance<Crowd.CrowdLodBundle>();
                    AssetDatabase.CreateAsset(bundle, bundlePath);
                }
                bundle.templateName = templateName;
                bundle.lodMaterial = lodMat;
                bundle.lod1SkinnedMesh = lod1Mesh;
                bundle.lod2StandMesh = AssetDatabase.LoadAssetAtPath<Mesh>(standPath);
                bundle.lod2SeatedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(sitPath);
                bundle.lod2CheerMesh = AssetDatabase.LoadAssetAtPath<Mesh>(cheerPath);
                EditorUtility.SetDirty(bundle);

                builtCount++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string summary = $"[ElJemCrowdLodBuilder] Built {builtCount} crowd LOD bundles. " +
                             $"Total template tris: LOD0={originalTrisTotal:N0} -> LOD1={lod1TrisTotal:N0} -> LOD2={lod2TrisTotal:N0}.";
            Debug.Log(summary);
            return summary;
        }

        private static void EnsureCrowdLayer()
        {
            var tagAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset").FirstOrDefault();
            if (tagAsset == null) return;
            var so = new SerializedObject(tagAsset);
            var layers = so.FindProperty("layers");
            if (layers == null) return;

            for (int i = 8; i < layers.arraySize; i++)
            {
                string val = layers.GetArrayElementAtIndex(i).stringValue;
                if (val == "Crowd") return;
            }
            for (int i = 8; i < layers.arraySize; i++)
            {
                var el = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(el.stringValue))
                {
                    el.stringValue = "Crowd";
                    so.ApplyModifiedPropertiesWithoutUndo();
                    return;
                }
            }
        }

        private static void BuildSimpleCrowdAnimator()
        {
            const string ctrlPath = OutputRoot + "/Crowd_Simple_Animator.controller";
            if (File.Exists(ctrlPath))
                AssetDatabase.DeleteAsset(ctrlPath);

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("IsSeated", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Wave", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Talk", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Point", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("LookAround", AnimatorControllerParameterType.Trigger);

            AnimationClip idleClip = LoadClip("Assets/Characters/Shared/Animations/KinemIQ/FBX/Idle_relaxed.fbx");
            AnimationClip sitClip = LoadClip("Assets/Characters/Shared/Animations/KinemIQ/FBX/Idle_sitting.fbx");
            AnimationClip talkClip = LoadClip("Assets/Characters/Shared/Animations/KinemIQ/FBX/Idle_talking.fbx");
            AnimationClip waveClip = LoadClip("Assets/Characters/Shared/Animations/KinemIQ/FBX/Action_interact.fbx");
            AnimationClip cheerClip = LoadClip("Assets/Characters/Shared/Animations/KinemIQ/FBX/Action_dance.fbx") ?? waveClip;

            // Layer 0: Base posture (StandingIdle <-> SeatedIdle)
            var baseSm = ctrl.layers[0].stateMachine;
            var standState = baseSm.AddState("StandingIdle", new Vector3(240, 60, 0));
            standState.motion = idleClip;
            baseSm.defaultState = standState;

            var sitState = baseSm.AddState("SeatedIdle", new Vector3(240, 180, 0));
            sitState.motion = sitClip;

            var toSit = standState.AddTransition(sitState);
            toSit.hasExitTime = false;
            toSit.duration = 0.2f;
            toSit.AddCondition(AnimatorConditionMode.If, 0f, "IsSeated");

            var toStand = sitState.AddTransition(standState);
            toStand.hasExitTime = false;
            toStand.duration = 0.2f;
            toStand.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsSeated");

            // Layer 1: Upper-body reaction layer (lets seated spectators stay seated while waving/cheering/talking!)
            AvatarMask upperMask = BuildUpperBodyMask();
            string maskPath = OutputRoot + "/Crowd_UpperBodyMask.mask";
            AssetDatabase.DeleteAsset(maskPath);
            AssetDatabase.CreateAsset(upperMask, maskPath);

            ctrl.AddLayer("UpperBodyReactions");
            var layers = ctrl.layers;
            layers[1].defaultWeight = 1f;
            layers[1].avatarMask = AssetDatabase.LoadAssetAtPath<AvatarMask>(maskPath);
            layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
            ctrl.layers = layers;

            var upperSm = ctrl.layers[1].stateMachine;
            var emptyIdle = upperSm.AddState("EmptyIdle", new Vector3(240, 60, 0));
            emptyIdle.motion = null;
            upperSm.defaultState = emptyIdle;

            AddUpperReaction(upperSm, emptyIdle, "Cheer", cheerClip, "Wave", 1.1f);
            AddUpperReaction(upperSm, emptyIdle, "Talk", talkClip, "Talk", 1.0f);
            AddUpperReaction(upperSm, emptyIdle, "Point", waveClip, "Point", 1.05f);
            AddUpperReaction(upperSm, emptyIdle, "LookAround", waveClip, "LookAround", 0.9f);

            EditorUtility.SetDirty(ctrl);
        }

        private static void AddUpperReaction(AnimatorStateMachine sm, AnimatorState idle, string name, AnimationClip clip, string trigger, float speed)
        {
            if (clip == null) return;
            var state = sm.AddState(name, new Vector3(500, sm.states.Length * 70f, 0));
            state.motion = clip;
            state.speed = speed;

            var enter = idle.AddTransition(state);
            enter.hasExitTime = false;
            enter.duration = 0.14f;
            enter.AddCondition(AnimatorConditionMode.If, 0f, trigger);

            var exit = state.AddTransition(idle);
            exit.hasExitTime = true;
            exit.exitTime = 0.88f;
            exit.duration = 0.22f;
        }

        private static AvatarMask BuildUpperBodyMask()
        {
            var mask = new AvatarMask();
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
                mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);

            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, false);
            return mask;
        }

        private static Material BuildAtlasAndMaterial(
            string templateName,
            SkinnedMeshRenderer smr,
            string folder,
            out Dictionary<int, Rect> submeshAtlasRects)
        {
            submeshAtlasRects = new Dictionary<int, Rect>();
            Material[] mats = smr.sharedMaterials;
            var keptSubmeshes = new List<int>();
            for (int i = 0; i < mats.Length && i < smr.sharedMesh.subMeshCount; i++)
            {
                string mName = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                if (mName.Contains("teeth") || mName.Contains("tongue") || mName.Contains("eyelash"))
                    continue;
                keptSubmeshes.Add(i);
            }
            if (keptSubmeshes.Count == 0)
            {
                for (int i = 0; i < smr.sharedMesh.subMeshCount; i++) keptSubmeshes.Add(i);
            }

            const int grid = 4; // 16 tiles of 128x128 in 512x512 atlas
            const int tile = 128;
            const int atlasSize = grid * tile;
            var atlas = new Texture2D(atlasSize, atlasSize, TextureFormat.RGBA32, mipChain: true, linear: false);

            // Clear atlas to warm neutral
            Color[] clear = new Color[atlasSize * atlasSize];
            for (int i = 0; i < clear.Length; i++) clear[i] = new Color(0.7f, 0.6f, 0.5f, 1f);
            atlas.SetPixels(clear);

            for (int idx = 0; idx < keptSubmeshes.Count && idx < grid * grid; idx++)
            {
                int subIdx = keptSubmeshes[idx];
                Material srcMat = subIdx < mats.Length ? mats[subIdx] : null;

                int gx = idx % grid;
                int gy = idx / grid;
                int px = gx * tile;
                int py = gy * tile;

                Color tint = Color.white;
                Texture srcTex = null;
                if (srcMat != null)
                {
                    if (srcMat.HasProperty("_BaseColor")) tint = srcMat.GetColor("_BaseColor");
                    else if (srcMat.HasProperty("_Color")) tint = srcMat.GetColor("_Color");
                    if (srcMat.HasProperty("_BaseMap")) srcTex = srcMat.GetTexture("_BaseMap");
                    else if (srcMat.HasProperty("_MainTex")) srcTex = srcMat.GetTexture("_MainTex");
                }
                tint.a = 1f;

                Color[] tilePixels = SampleTilePixels(srcTex, tint, tile);
                atlas.SetPixels(px, py, tile, tile, tilePixels);

                // Inset UVs by 2 texels to avoid atlas bleed at mip edges
                float pad = 2f / atlasSize;
                submeshAtlasRects[subIdx] = new Rect(
                    (float)px / atlasSize + pad,
                    (float)py / atlasSize + pad,
                    (float)tile / atlasSize - pad * 2f,
                    (float)tile / atlasSize - pad * 2f);
            }

            atlas.Apply(updateMipmaps: true, makeNoLongerReadable: false);
            string texPath = $"{folder}/{templateName}_Atlas.png";
            File.WriteAllBytes(texPath, atlas.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(atlas);

            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
            var texImporter = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (texImporter != null)
            {
                texImporter.maxTextureSize = 512;
                texImporter.textureCompression = TextureImporterCompression.Compressed;
                texImporter.mipmapEnabled = true;
                texImporter.wrapMode = TextureWrapMode.Clamp;
                texImporter.SaveAndReimport();
            }

            Texture2D importedAtlas = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            string matPath = $"{folder}/{templateName}_LOD_Mat.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = urpLit;
            }
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", importedAtlas);
            else mat.mainTexture = importedAtlas;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.18f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Color[] SampleTilePixels(Texture tex, Color tint, int size)
        {
            Color[] result = new Color[size * size];
            if (tex == null)
            {
                for (int i = 0; i < result.Length; i++) result[i] = tint;
                return result;
            }

            RenderTexture rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture prev = RenderTexture.active;
            Graphics.Blit(tex, rt);
            RenderTexture.active = rt;
            var readable = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
            readable.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            readable.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);

            Color[] src = readable.GetPixels();
            UnityEngine.Object.DestroyImmediate(readable);

            for (int i = 0; i < src.Length; i++)
            {
                Color c = src[i];
                result[i] = new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, 1f);
            }
            return result;
        }

        private static Mesh BuildSimplifiedSkinnedMesh(Mesh src, Dictionary<int, Rect> atlasRects, float cellSize)
        {
            Vector3[] srcVerts = src.vertices;
            Vector3[] srcNorms = src.normals.Length == srcVerts.Length ? src.normals : null;
            Vector2[] srcUvs = src.uv.Length == srcVerts.Length ? src.uv : null;
            BoneWeight[] srcBw = src.boneWeights.Length == srcVerts.Length ? src.boneWeights : null;

            // Spatial vertex clustering per atlas tile (preserves UV boundaries between skin/clothes!)
            var clusterMap = new Dictionary<long, int>();
            var newVerts = new List<Vector3>(6000);
            var newNorms = new List<Vector3>(6000);
            var newUvs = new List<Vector2>(6000);
            var newBw = new List<BoneWeight>(6000);
            var newCounts = new List<int>(6000);
            var newTris = new List<int>(16000);

            float invCell = 1f / Mathf.Max(0.005f, cellSize);

            for (int sub = 0; sub < src.subMeshCount; sub++)
            {
                if (!atlasRects.TryGetValue(sub, out Rect rect))
                    continue;

                int[] tris = src.GetTriangles(sub);
                for (int t = 0; t < tris.Length; t += 3)
                {
                    int[] mapped = new int[3];
                    for (int k = 0; k < 3; k++)
                    {
                        int vi = tris[t + k];
                        Vector3 p = srcVerts[vi];
                        int cx = Mathf.RoundToInt(p.x * invCell);
                        int cy = Mathf.RoundToInt(p.y * invCell);
                        int cz = Mathf.RoundToInt(p.z * invCell);

                        // Pack submesh + 3D cell into 64-bit key
                        long key = ((long)(sub & 0x3F) << 54)
                                 ^ ((long)(cx & 0x3FFFF) << 36)
                                 ^ ((long)(cy & 0x3FFFF) << 18)
                                 ^ (long)(cz & 0x3FFFF);

                        Vector2 uv = srcUvs != null ? srcUvs[vi] : Vector2.zero;
                        Vector2 remappedUv = new Vector2(
                            rect.x + Mathf.Repeat(uv.x, 1f) * rect.width,
                            rect.y + Mathf.Repeat(uv.y, 1f) * rect.height);
                        Vector3 n = srcNorms != null ? srcNorms[vi] : Vector3.up;

                        if (!clusterMap.TryGetValue(key, out int dstIdx))
                        {
                            dstIdx = newVerts.Count;
                            clusterMap[key] = dstIdx;
                            newVerts.Add(p);
                            newNorms.Add(n);
                            newUvs.Add(remappedUv);
                            newBw.Add(srcBw != null ? srcBw[vi] : default);
                            newCounts.Add(1);
                        }
                        else
                        {
                            int cnt = newCounts[dstIdx] + 1;
                            newCounts[dstIdx] = cnt;
                            newVerts[dstIdx] = Vector3.Lerp(newVerts[dstIdx], p, 1f / cnt);
                            newNorms[dstIdx] = (newNorms[dstIdx] + n).normalized;
                        }
                        mapped[k] = dstIdx;
                    }

                    if (mapped[0] != mapped[1] && mapped[1] != mapped[2] && mapped[0] != mapped[2])
                    {
                        newTris.Add(mapped[0]);
                        newTris.Add(mapped[1]);
                        newTris.Add(mapped[2]);
                    }
                }
            }

            var mesh = new Mesh();
            if (newVerts.Count > 65000)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(newVerts);
            mesh.SetNormals(newNorms);
            mesh.SetUVs(0, newUvs);
            if (srcBw != null && newBw.Count == newVerts.Count)
                mesh.boneWeights = newBw.ToArray();
            mesh.bindposes = src.bindposes;
            mesh.SetTriangles(newTris, 0, true);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BakeAndSimplifyStaticPose(
            GameObject prefab,
            AnimationClip clip,
            float sampleTime,
            Dictionary<int, Rect> atlasRects,
            float cellSize,
            string meshName)
        {
            GameObject inst = UnityEngine.Object.Instantiate(prefab);
            try
            {
                var smr = inst.GetComponentInChildren<SkinnedMeshRenderer>(true);
                var anim = inst.GetComponentInChildren<Animator>(true);
                if (clip != null && anim != null)
                {
                    // Sample animation onto the character hierarchy in Editor
                    clip.SampleAnimation(anim.gameObject, Mathf.Clamp(sampleTime, 0f, Mathf.Max(0.01f, clip.length * 0.9f)));
                }

                var baked = new Mesh();
                smr.BakeMesh(baked, useScale: true);

                // Transform baked mesh from SMR local space into prefab root space
                Matrix4x4 smrToRoot = inst.transform.worldToLocalMatrix * smr.transform.localToWorldMatrix;
                Vector3[] bv = baked.vertices;
                Vector3[] bn = baked.normals;
                for (int i = 0; i < bv.Length; i++)
                {
                    bv[i] = smrToRoot.MultiplyPoint3x4(bv[i]);
                    if (i < bn.Length) bn[i] = smrToRoot.MultiplyVector(bn[i]).normalized;
                }
                baked.vertices = bv;
                if (bn.Length == bv.Length) baked.normals = bn;

                Mesh simplified = BuildSimplifiedSkinnedMesh(baked, atlasRects, cellSize);
                simplified.boneWeights = null;
                simplified.bindposes = null;
                simplified.name = meshName;
                UnityEngine.Object.DestroyImmediate(baked);
                return simplified;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(inst);
            }
        }

        private static void SaveMeshAsset(Mesh mesh, string path)
        {
            if (File.Exists(path))
                AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string name = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        private static AnimationClip LoadClip(string fbxPath)
        {
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                    return clip;
            }
            return null;
        }
    }
}
