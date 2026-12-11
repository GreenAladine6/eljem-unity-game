using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;

namespace ElJem
{
    public sealed class ElJemVisualEnhancer : MonoBehaviour
    {
        private Volume runtimeVolume;
        private VolumeProfile profile;
        private Light keyLight;
        private readonly Dictionary<Transform, Transform> siteEnvironments = new Dictionary<Transform, Transform>();

        public void Initialize(bool presentDay, Transform siteRoot = null, WalkDestination[] destinations = null)
        {
            ConfigureLighting(presentDay);
            BuildPostProcessing(presentDay);
            if (Camera.main != null)
                Camera.main.backgroundColor = RenderSettings.fogColor;
            if (siteRoot != null)
            {
                foreach (var entry in siteEnvironments)
                    if (entry.Value != null) entry.Value.gameObject.SetActive(entry.Key == siteRoot);

                if (!siteEnvironments.TryGetValue(siteRoot, out Transform environment) || environment == null)
                    siteEnvironments[siteRoot] = environment = BuildSiteEnvironment(siteRoot, presentDay, destinations);
                environment.gameObject.SetActive(true);
            }
        }

        private Transform BuildSiteEnvironment(Transform siteRoot, bool presentDay, WalkDestination[] destinations)
        {
            var root = new GameObject(presentDay ? "Present Day Stone Forecourt and Olive Trees" : "Roman Stone Forecourt and Olive Grove").transform;
            root.SetParent(siteRoot, false);

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (lit == null) return root;

            var groundMat = new Material(lit) { color = presentDay ? new Color(0.74f, 0.66f, 0.54f) : new Color(0.56f, 0.46f, 0.34f) };
            if (presentDay)
                ApplyDryGroundTexture(groundMat);
            var trunkMat = new Material(lit) { color = new Color(0.31f, 0.22f, 0.14f) };
            var stoneMats = new[]
            {
                new Material(lit) { color = new Color(0.74f, 0.65f, 0.53f) },
                new Material(lit) { color = new Color(0.70f, 0.60f, 0.48f) },
                new Material(lit) { color = new Color(0.78f, 0.69f, 0.56f) },
                new Material(lit) { color = new Color(0.68f, 0.59f, 0.47f) }
            };
            var leafMats = new[]
            {
                new Material(lit) { color = new Color(0.28f, 0.37f, 0.22f) },
                new Material(lit) { color = new Color(0.39f, 0.43f, 0.25f) },
                new Material(lit) { color = new Color(0.47f, 0.49f, 0.31f) }
            };

            if (presentDay)
            {
                // Build surrounding dry ground out of 4 strips leaving the central hypogeum trench [-14.2..15.8, -1.85..1.85] completely open!
                BuildForecourtWithHypogeumOpening(root, groundMat);
            }
            else
            {
                GameObject forecourt = GameObject.CreatePrimitive(PrimitiveType.Plane);
                forecourt.name = "Natural ground surrounding the monument";
                forecourt.transform.SetParent(root, false);
                forecourt.transform.localPosition = new Vector3(0f, -0.18f, 0f);
                forecourt.transform.localScale = new Vector3(13f, 1f, 13f);
                forecourt.GetComponent<Renderer>().sharedMaterial = groundMat;
            }

            BuildStoneApproach(root, stoneMats);
            if (presentDay)
            {
                if (destinations != null && destinations.Length > 1)
                    BuildVisitorApproach(root, stoneMats, destinations[1]);
                BuildCaveaAccessStairway(root, stoneMats, trunkMat);
                ElJemSiteEnricher.BuildPresentDayEnrichment(root);
            }

            var trunks = new List<CombineInstance>();
            var leaves = new List<CombineInstance>[leafMats.Length];
            for (int i = 0; i < leaves.Length; i++) leaves[i] = new List<CombineInstance>();
            Vector2[] grove =
            {
                new Vector2(-57f, -34f), new Vector2(-22f, -53f), new Vector2(24f, -51f), new Vector2(58f, -27f),
                new Vector2(57f, 31f), new Vector2(21f, 53f), new Vector2(-25f, 51f), new Vector2(-58f, 24f)
            };

            for (int i = 0; i < grove.Length; i++)
            {
                Vector3 position = new Vector3(grove[i].x, 0f, grove[i].y);
                float scale = 0.85f + (i % 3) * 0.12f;
                GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.transform.SetParent(root, false);
                trunk.transform.localPosition = position + Vector3.up * (1.2f * scale);
                trunk.transform.localScale = new Vector3(0.28f, 1.2f * scale, 0.28f);
                AddCombinedPart(trunk, trunks, root, trunkMat);

                var trunkColGo = new GameObject("OliveTrunkCollider_" + i);
                trunkColGo.transform.SetParent(root, false);
                trunkColGo.transform.localPosition = position + Vector3.up * (1.2f * scale);
                var capCol = trunkColGo.AddComponent<CapsuleCollider>();
                capCol.radius = 0.26f;
                capCol.height = 2.4f * scale;

                for (int branch = 0; branch < 5; branch++)
                {
                    float angle = (branch * 137.5f + i * 31f) * Mathf.Deg2Rad;
                    Vector3 offset = new Vector3(Mathf.Cos(angle) * 0.72f, (branch % 3) * 0.38f, Mathf.Sin(angle) * 0.72f) * scale;
                    GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    crown.transform.SetParent(root, false);
                    crown.transform.localPosition = position + Vector3.up * (2.6f * scale) + offset;
                    crown.transform.localScale = Vector3.Scale(new Vector3(1.25f, 0.9f, 1.18f), Vector3.one * scale);
                    int shade = (branch + i) % leafMats.Length;
                    AddCombinedPart(crown, leaves[shade], root, leafMats[shade]);
                }
            }

            if (presentDay)
                BuildDryScrub(root, leaves, leafMats);

            AddCombinedRenderer(root, "Olive trunks", trunks, trunkMat);
            for (int i = 0; i < leaves.Length; i++)
                AddCombinedRenderer(root, "Olive foliage " + i, leaves[i], leafMats[i]);
            return root;
        }

        private static void BuildForecourtWithHypogeumOpening(Transform root, Material groundMat)
        {
            // Cover [-75, 75] x [-75, 75] at y = -0.18 using 4 surrounding slabs, leaving [-14.2, 15.8] x [-1.85, 1.85] open.
            var slabs = new (string name, Vector3 center, Vector3 size)[]
            {
                ("Ground_West",  new Vector3(-44.6f, -0.23f,   0.0f), new Vector3(60.8f, 0.1f, 150f)),
                ("Ground_East",  new Vector3( 45.4f, -0.23f,   0.0f), new Vector3(59.2f, 0.1f, 150f)),
                ("Ground_North", new Vector3(  0.8f, -0.23f,  38.425f), new Vector3(30.0f, 0.1f, 73.15f)),
                ("Ground_South", new Vector3(  0.8f, -0.23f, -38.425f), new Vector3(30.0f, 0.1f, 73.15f))
            };
            foreach (var s in slabs)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = s.name;
                go.transform.SetParent(root, false);
                go.transform.localPosition = s.center;
                go.transform.localScale = s.size;
                go.GetComponent<Renderer>().sharedMaterial = groundMat;
            }
        }

        private static void ApplyDryGroundTexture(Material material)
        {
            Texture2D photographedArenaSand = Resources.Load<Texture2D>("ElJemMaterials/PresentDay_ArenaSandPhotoTile");
            if (photographedArenaSand != null)
            {
                ApplyPhotoTexture(material, photographedArenaSand, new Vector2(8f, 8f));
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.06f);
                return;
            }

            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGB24, false, false)
            {
                name = "El Jem dry earth and gravel",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 4
            };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;
                float broad = PeriodicNoise(u, v, 5);
                float stones = PeriodicNoise(u, v, 21);
                float grit = PeriodicNoise(u, v, 67);
                float value = Mathf.Lerp(0.78f, 1.12f, broad * 0.55f + stones * 0.32f + grit * 0.13f);
                texture.SetPixel(x, y, new Color(value, value, value, 1f));
            }
            texture.Apply(false, true);
            string textureProperty = material.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
            material.SetTexture(textureProperty, texture);
            material.SetTextureScale(textureProperty, new Vector2(26f, 26f));
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.12f);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        }

        private static void ApplyPhotoTexture(Material material, Texture2D texture, Vector2 tiling)
        {
            texture.wrapMode = TextureWrapMode.Mirror;
            string textureProperty = material.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
            material.SetTexture(textureProperty, texture);
            material.SetTextureScale(textureProperty, tiling);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", new Color(0.76f, 0.69f, 0.58f, 1f));
            else if (material.HasProperty("_Color")) material.SetColor("_Color", new Color(0.76f, 0.69f, 0.58f, 1f));
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        }

        private static float PeriodicNoise(float u, float v, int cells)
        {
            float x = u * cells;
            float y = v * cells;
            int x0 = Mathf.FloorToInt(x) % cells;
            int y0 = Mathf.FloorToInt(y) % cells;
            int x1 = (x0 + 1) % cells;
            int y1 = (y0 + 1) % cells;
            float fx = Mathf.Repeat(x, 1f);
            float fy = Mathf.Repeat(y, 1f);
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = LatticeValue(x0, y0);
            float b = LatticeValue(x1, y0);
            float c = LatticeValue(x0, y1);
            float d = LatticeValue(x1, y1);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        private static float LatticeValue(int x, int y)
        {
            float raw = Mathf.Sin(x * 127.1f + y * 311.7f + 17.3f) * 43758.5453f;
            return Mathf.Repeat(raw, 1f);
        }

        private static void BuildDryScrub(Transform root, List<CombineInstance>[] leaves, Material[] leafMats)
        {
            for (int i = 0; i < 30; i++)
            {
                float angle = i * 2.39996f;
                float radiusJitter = 0.92f + (i % 5) * 0.035f;
                Vector3 center = new Vector3(58f * Mathf.Cos(angle) * radiusJitter, 0.02f, 44f * Mathf.Sin(angle) * radiusJitter);
                for (int piece = 0; piece < 3; piece++)
                {
                    float bladeAngle = angle + piece * 2.094f;
                    Vector3 offset = new Vector3(Mathf.Cos(bladeAngle), 0f, Mathf.Sin(bladeAngle)) * (0.23f + (piece % 2) * 0.08f);
                    GameObject shrub = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    shrub.name = "Low dry Mediterranean scrub";
                    shrub.transform.SetParent(root, false);
                    shrub.transform.localPosition = center + offset + Vector3.up * (0.13f + (piece % 2) * 0.07f);
                    shrub.transform.localScale = new Vector3(0.34f, 0.20f + (piece % 2) * 0.06f, 0.31f);
                    int shade = (i + piece) % leafMats.Length;
                    AddCombinedPart(shrub, leaves[shade], root, leafMats[shade]);
                }
            }
        }

        private static void BuildStoneApproach(Transform root, Material[] stoneMats)
        {
            var slabs = new List<CombineInstance>[stoneMats.Length];
            for (int i = 0; i < slabs.Length; i++) slabs[i] = new List<CombineInstance>();

            for (int i = 0; i < 72; i++)
            {
                float angle = i * (360f / 72f) * Mathf.Deg2Rad;
                float x = 51f * Mathf.Cos(angle);
                float z = 37f * Mathf.Sin(angle);
                Vector3 tangent = new Vector3(-51f * Mathf.Sin(angle), 0f, 37f * Mathf.Cos(angle));
                int shade = (i * 17 + i / 5) % stoneMats.Length;
                GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                slab.name = "Forecourt paving stone";
                slab.transform.SetParent(root, false);
                slab.transform.localPosition = new Vector3(x, -0.075f, z);
                slab.transform.localRotation = Quaternion.LookRotation(tangent.normalized, Vector3.up);
                slab.transform.localScale = new Vector3(1.8f + (i % 3) * 0.25f, 0.14f, 1.15f + (i % 2) * 0.22f);
                AddCombinedPart(slab, slabs[shade], root, stoneMats[shade]);
            }

            for (int i = 0; i < slabs.Length; i++)
                AddCombinedRenderer(root, "Stone paving variation " + i, slabs[i], stoneMats[i]);
        }

        private static void BuildVisitorApproach(Transform root, Material[] stoneMats, WalkDestination entrance)
        {
            Vector3 outward = -entrance.facing;
            outward.y = 0f;
            if (outward.sqrMagnitude < 0.01f) return;
            outward.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, outward).normalized;
            var slabs = new List<CombineInstance>[stoneMats.Length];
            for (int i = 0; i < slabs.Length; i++) slabs[i] = new List<CombineInstance>();

            for (int i = 0; i < 12; i++)
            {
                Vector3 center = entrance.floor + outward * (1.2f + i * 1.65f);
                float stagger = (i % 2 == 0 ? -0.25f : 0.25f);
                center += side * stagger;
                int shade = (i * 3 + 1) % stoneMats.Length;
                GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                slab.name = "Gallery entrance visitor paving";
                slab.transform.SetParent(root, false);
                slab.transform.localPosition = new Vector3(center.x, entrance.floor.y - 0.075f, center.z);
                slab.transform.localRotation = Quaternion.LookRotation(-outward, Vector3.up);
                slab.transform.localScale = new Vector3(2.6f, 0.14f, 1.45f + (i % 3) * 0.16f);
                AddCombinedPart(slab, slabs[shade], root, stoneMats[shade]);
            }

            for (int i = 0; i < slabs.Length; i++)
                AddCombinedRenderer(root, "Entrance path stone shade " + i, slabs[i], stoneMats[i]);
        }

        /// <summary>
        /// Builds a walkable limestone stairway connecting the Arena floor (z=11.5, y=0)
        /// up onto the rebuilt Present-Day Cavea terrace (z=23.0, y=4.75) so the player can
        /// physically walk up to the elder storyteller and back down to the arena.
        /// </summary>
        private static void BuildCaveaAccessStairway(Transform root, Material[] stoneMats, Material bronzeMat)
        {
            var stairRoot = new GameObject("Cavea Access Stairway").transform;
            stairRoot.SetParent(root, false);

            Vector3 start = new Vector3(0f, 0f, 11.5f);
            Vector3 end = new Vector3(0f, 4.75f, 23.0f);
            Vector3 span = end - start;
            float length = span.magnitude;
            float width = 4.2f;

            // Smooth invisible ramp collider for jitter-free CharacterController ascent/descent.
            var ramp = new GameObject("WalkableRampCollider");
            ramp.transform.SetParent(stairRoot, false);
            ramp.transform.localPosition = (start + end) * 0.5f + new Vector3(0f, -0.18f, 0f);
            ramp.transform.localRotation = Quaternion.LookRotation(span.normalized, Vector3.up);
            var box = ramp.AddComponent<BoxCollider>();
            box.size = new Vector3(width, 0.36f, length + 0.8f);

            // Top landing platform bridging smoothly onto the Cavea terrace (z=23..24.2).
            var landing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            landing.name = "CaveaTopLanding";
            landing.transform.SetParent(stairRoot, false);
            landing.transform.localPosition = new Vector3(0f, 4.62f, 23.4f);
            landing.transform.localScale = new Vector3(width + 0.6f, 0.36f, 2.2f);
            landing.GetComponent<Renderer>().sharedMaterial = stoneMats[0];

            // Visual stepped limestone risers + low side parapets.
            int steps = 22;
            var stepParts = new List<CombineInstance>();
            for (int i = 0; i < steps; i++)
            {
                float t = (i + 0.5f) / steps;
                Vector3 pos = Vector3.Lerp(start, end, t);
                float stepH = 0.23f;
                var riser = GameObject.CreatePrimitive(PrimitiveType.Cube);
                riser.transform.SetParent(stairRoot, false);
                riser.transform.localPosition = new Vector3(pos.x, pos.y - stepH * 0.5f, pos.z);
                riser.transform.localScale = new Vector3(width, stepH + 0.28f, (span.z / steps) + 0.14f);
                AddCombinedPart(riser, stepParts, stairRoot, stoneMats[i % stoneMats.Length]);
            }

            // Side limestone curbs along the stairway.
            for (int side = -1; side <= 1; side += 2)
            {
                var curb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                curb.transform.SetParent(stairRoot, false);
                curb.transform.localPosition = (start + end) * 0.5f + new Vector3(side * (width * 0.5f + 0.14f), 0.32f, 0f);
                curb.transform.localRotation = Quaternion.LookRotation(span.normalized, Vector3.up);
                curb.transform.localScale = new Vector3(0.28f, 0.68f, length + 0.4f);
                AddCombinedPart(curb, stepParts, stairRoot, stoneMats[1]);

                // Stone marker posts at bottom of stairs so player spots the ascent easily.
                var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                post.transform.SetParent(stairRoot, false);
                post.transform.localPosition = new Vector3(side * (width * 0.5f + 0.25f), 0.65f, start.z - 0.35f);
                post.transform.localScale = new Vector3(0.32f, 0.65f, 0.32f);
                AddCombinedPart(post, stepParts, stairRoot, stoneMats[2]);
            }

            AddCombinedRenderer(stairRoot, "Limestone Cavea Steps", stepParts, stoneMats[0]);
        }

        private static void BuildWestEntrancePaving(Transform root, Material[] stoneMats)
        {
            var slabs = new List<CombineInstance>();
            for (int i = 0; i < 10; i++)
            {
                float x = -56f + i * 2.2f;
                for (int side = -1; side <= 1; side += 2)
                {
                    float z = -4f + side * 2.35f;
                    var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    slab.transform.SetParent(root, false);
                    slab.transform.localPosition = new Vector3(x, -0.09f, z);
                    slab.transform.localScale = new Vector3(1.8f, 0.14f, 1.3f);
                    AddCombinedPart(slab, slabs, root, stoneMats[(i + (side > 0 ? 1 : 0)) % stoneMats.Length]);
                }
            }
            AddCombinedRenderer(root, "West Entrance Approach Paving", slabs, stoneMats[0]);
        }

        private static void AddCombinedPart(GameObject source, List<CombineInstance> into, Transform root, Material material)
        {
            Collider collider = source.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            MeshFilter filter = source.GetComponent<MeshFilter>();
            into.Add(new CombineInstance
            {
                mesh = filter.sharedMesh,
                transform = root.worldToLocalMatrix * filter.transform.localToWorldMatrix
            });
            source.GetComponent<MeshRenderer>().sharedMaterial = material;
            Destroy(source);
        }

        private static void AddCombinedRenderer(Transform root, string name, List<CombineInstance> parts, Material singleMaterial)
        {
            if (parts.Count == 0) return;
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            var group = new GameObject(name);
            group.transform.SetParent(root, false);
            group.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = group.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = singleMaterial;
        }

        private void ConfigureLighting(bool presentDay)
        {
            RenderSettings.fogColor = presentDay
                ? new Color(0.76f, 0.82f, 0.88f)
                : new Color(0.76f, 0.69f, 0.56f);
            RenderSettings.fogStartDistance = 145f;
            RenderSettings.fogEndDistance = 360f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            if (presentDay)
            {
                RenderSettings.ambientSkyColor = new Color(0.56f, 0.68f, 0.84f);
                RenderSettings.ambientEquatorColor = new Color(0.78f, 0.74f, 0.66f);
                RenderSettings.ambientGroundColor = new Color(0.42f, 0.36f, 0.28f);
            }
            else
            {
                RenderSettings.ambientSkyColor = new Color(0.58f, 0.67f, 0.80f);
                RenderSettings.ambientEquatorColor = new Color(0.84f, 0.74f, 0.60f);
                RenderSettings.ambientGroundColor = new Color(0.38f, 0.29f, 0.19f);
            }
            RenderSettings.ambientIntensity = presentDay ? 1.02f : 1.08f;
            RenderSettings.reflectionIntensity = presentDay ? 0.85f : 0.95f;

            if (keyLight == null)
                keyLight = RenderSettings.sun;

            if (keyLight == null)
            {
                var sunObject = new GameObject("ElJem Key Light");
                keyLight = sunObject.AddComponent<Light>();
                keyLight.type = LightType.Directional;
                RenderSettings.sun = keyLight;
            }

            keyLight.intensity = presentDay ? 1.24f : 1.15f;
            keyLight.color = presentDay ? new Color(1f, 0.96f, 0.89f) : new Color(1f, 0.92f, 0.79f);
            keyLight.shadows = LightShadows.Soft;
            keyLight.shadowStrength = 0.82f;
            keyLight.shadowBias = 0.04f;
            keyLight.transform.rotation = Quaternion.Euler(46f, presentDay ? -32f : -36f, 0f);

            ConfigureMediterraneanSkybox(presentDay);
        }

        private static void ConfigureMediterraneanSkybox(bool presentDay)
        {
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader == null) return;

            Material skyMat = RenderSettings.skybox;
            if (skyMat == null || skyMat.shader != skyShader)
                skyMat = new Material(skyShader) { name = "ElJem_MediterraneanSky" };

            if (skyMat.HasProperty("_SunSize")) skyMat.SetFloat("_SunSize", 0.035f);
            if (skyMat.HasProperty("_SunSizeConvergence")) skyMat.SetFloat("_SunSizeConvergence", 6f);
            if (skyMat.HasProperty("_AtmosphereThickness")) skyMat.SetFloat("_AtmosphereThickness", presentDay ? 0.78f : 0.92f);
            if (skyMat.HasProperty("_SkyTint")) skyMat.SetColor("_SkyTint", presentDay ? new Color(0.32f, 0.56f, 0.86f) : new Color(0.42f, 0.56f, 0.78f));
            if (skyMat.HasProperty("_GroundColor")) skyMat.SetColor("_GroundColor", presentDay ? new Color(0.72f, 0.65f, 0.54f) : new Color(0.65f, 0.54f, 0.40f));
            if (skyMat.HasProperty("_Exposure")) skyMat.SetFloat("_Exposure", presentDay ? 1.05f : 1.02f);
            RenderSettings.skybox = skyMat;
            DynamicGI.UpdateEnvironment();
        }

        private void BuildPostProcessing(bool presentDay)
        {
            if (runtimeVolume == null)
            {
                var volumeObject = new GameObject("ElJem Visual Volume");
                volumeObject.transform.SetParent(transform, false);
                runtimeVolume = volumeObject.AddComponent<Volume>();
                runtimeVolume.isGlobal = true;
                runtimeVolume.priority = 50f;
                runtimeVolume.weight = 1f;
            }

            if (profile == null)
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
            runtimeVolume.profile = profile;

            profile.components.Clear();

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(presentDay ? 1.32f : 1.15f);
            bloom.intensity.Override(presentDay ? 0.12f : 0.25f);
            bloom.scatter.Override(presentDay ? 0.48f : 0.62f);

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.active = !presentDay;
            vignette.intensity.Override(0.14f);
            vignette.smoothness.Override(0.65f);

            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.active = true;
            color.postExposure.Override(presentDay ? -0.14f : -0.22f);
            color.contrast.Override(presentDay ? 12f : 14f);
            color.saturation.Override(presentDay ? 8f : 12f);

            WhiteBalance white = profile.Add<WhiteBalance>(true);
            white.active = !presentDay;
            white.temperature.Override(9f);
            white.tint.Override(0f);

            Tonemapping tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.active = true;
            tonemapping.mode.Override(TonemappingMode.ACES);
        }

        private void OnDestroy()
        {
            if (profile != null)
                Destroy(profile);
        }
    }
}
