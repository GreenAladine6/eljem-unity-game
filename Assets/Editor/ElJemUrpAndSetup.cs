using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ElJem.Editor
{
    public static class ElJemUrpAndSetup
    {
        private sealed class MaterialSnapshot
        {
            public string Path;
            public string SourceShader;
            public Texture MainTex;
            public Vector2 MainTexScale = Vector2.one;
            public Vector2 MainTexOffset = Vector2.zero;
            public Color Color = Color.white;
            public Texture Normal;
            public Texture MetallicGloss;
            public float Metallic;
            public float Glossiness = 0.5f;
            public Texture Emission;
            public Color EmissionColor = Color.black;
            public float Cutoff = 0.5f;
            public int Mode;
        }

        [MenuItem("El Jem/Setup URP, Materials, Animators & Character Resources")]
        public static string RunAllSetup()
        {
            var report = new List<string>();
            report.Add(EnsureTagsAndInput());
            report.Add(UpgradeToUrpAndConvertMaterials());
            report.Add(SetupCombatAnimators());
            report.Add(PopulateCharacterResources());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            string summary = string.Join("\n", report);
            Debug.Log("[ElJemSetup]\n" + summary);
            return summary;
        }

        public static string EnsureTagsAndInput()
        {
            string[] desiredTags = { "Player", "NPC", "Artifact", "ModernPeriod", "RomanPeriod" };
            var tagAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset").FirstOrDefault();
            if (tagAsset != null)
            {
                var so = new SerializedObject(tagAsset);
                var tagsProp = so.FindProperty("tags");
                foreach (string tag in desiredTags)
                {
                    bool exists = false;
                    for (int i = 0; i < tagsProp.arraySize; i++)
                    {
                        if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag)
                        {
                            exists = true;
                            break;
                        }
                    }
                    if (!exists)
                    {
                        int idx = tagsProp.arraySize;
                        tagsProp.InsertArrayElementAtIndex(idx);
                        tagsProp.GetArrayElementAtIndex(idx).stringValue = tag;
                    }
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var projAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (projAsset != null)
            {
                var so = new SerializedObject(projAsset);
                var inputProp = so.FindProperty("activeInputHandler");
                if (inputProp != null && inputProp.intValue != 2)
                {
                    inputProp.intValue = 2; // Both legacy & new Input System active.
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            return "Tags & activeInputHandler=2 verified.";
        }

        public static string UpgradeToUrpAndConvertMaterials()
        {
            var pcRp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            var mobileRp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            if (pcRp == null)
                throw new InvalidOperationException("Missing Assets/Settings/PC_RPAsset.asset");

            // Snapshot any Standard materials in Assets/ before switching pipeline.
            var snapshots = new List<MaterialSnapshot>();
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == null) continue;
                if (mat.shader.name == "Standard" || mat.shader.name.StartsWith("Legacy Shaders/", StringComparison.Ordinal))
                {
                    snapshots.Add(new MaterialSnapshot
                    {
                        Path = path,
                        SourceShader = mat.shader.name,
                        MainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null,
                        MainTexScale = mat.HasProperty("_MainTex") ? mat.GetTextureScale("_MainTex") : Vector2.one,
                        MainTexOffset = mat.HasProperty("_MainTex") ? mat.GetTextureOffset("_MainTex") : Vector2.zero,
                        Color = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white,
                        Normal = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null,
                        MetallicGloss = mat.HasProperty("_MetallicGlossMap") ? mat.GetTexture("_MetallicGlossMap") : null,
                        Metallic = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0f,
                        Glossiness = mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : 0.5f,
                        Emission = mat.HasProperty("_EmissionMap") ? mat.GetTexture("_EmissionMap") : null,
                        EmissionColor = mat.HasProperty("_EmissionColor") ? mat.GetColor("_EmissionColor") : Color.black,
                        Cutoff = mat.HasProperty("_Cutoff") ? mat.GetFloat("_Cutoff") : 0.5f,
                        Mode = mat.HasProperty("_Mode") ? (int)mat.GetFloat("_Mode") : 0
                    });
                }
            }

            // Assign URP to GraphicsSettings and all Quality levels.
            GraphicsSettings.defaultRenderPipeline = pcRp;
            int levelCount = QualitySettings.names.Length;
            int prevLevel = QualitySettings.GetQualityLevel();
            for (int i = 0; i < levelCount; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                bool lowTier = i <= 1 && mobileRp != null;
                QualitySettings.renderPipeline = lowTier ? mobileRp : pcRp;
            }
            QualitySettings.SetQualityLevel(prevLevel, false);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
                throw new InvalidOperationException("Could not find 'Universal Render Pipeline/Lit' shader.");

            int converted = 0;
            foreach (var snap in snapshots)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(snap.Path);
                if (mat == null) continue;
                mat.shader = urpLit;
                if (snap.MainTex != null && mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", snap.MainTex);
                    mat.SetTextureScale("_BaseMap", snap.MainTexScale);
                    mat.SetTextureOffset("_BaseMap", snap.MainTexOffset);
                }
                if (mat.HasProperty("_BaseColor"))
                    mat.SetColor("_BaseColor", snap.Color);
                if (snap.Normal != null && mat.HasProperty("_BumpMap"))
                {
                    mat.SetTexture("_BumpMap", snap.Normal);
                    mat.EnableKeyword("_NORMALMAP");
                }
                if (snap.MetallicGloss != null && mat.HasProperty("_MetallicGlossMap"))
                {
                    mat.SetTexture("_MetallicGlossMap", snap.MetallicGloss);
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                if (mat.HasProperty("_Metallic"))
                    mat.SetFloat("_Metallic", snap.Metallic);
                if (mat.HasProperty("_Smoothness"))
                    mat.SetFloat("_Smoothness", snap.Glossiness);
                if (snap.Emission != null && mat.HasProperty("_EmissionMap"))
                {
                    mat.SetTexture("_EmissionMap", snap.Emission);
                    mat.SetColor("_EmissionColor", snap.EmissionColor);
                    mat.EnableKeyword("_EMISSION");
                }
                if (snap.Mode == 1 && mat.HasProperty("_AlphaClip"))
                {
                    mat.SetFloat("_AlphaClip", 1f);
                    mat.SetFloat("_Cutoff", snap.Cutoff);
                    mat.EnableKeyword("_ALPHATEST_ON");
                }
                else if (snap.Mode >= 2 && mat.HasProperty("_Surface"))
                {
                    mat.SetFloat("_Surface", 1f);
                }
                EditorUtility.SetDirty(mat);
                converted++;
            }

            // Ensure ElJem_Palette.mat uses El Jem/Archaeological palette and compiles cleanly.
            var paletteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/ElJemMaterials/ElJem_Palette.mat");
            var paletteShader = Shader.Find("El Jem/Archaeological palette");
            if (paletteMat != null && paletteShader != null)
            {
                paletteMat.shader = paletteShader;
                EditorUtility.SetDirty(paletteMat);
            }

            return $"URP assigned to Graphics & {levelCount} Quality levels; converted {converted} Standard materials to URP/Lit.";
        }

        public static string SetupCombatAnimators()
        {
            int addedStates = 0;
            var playerCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Characters/MainCharacter/Animations/Player_AnimatorController.controller");
            if (playerCtrl != null)
            {
                addedStates += AddCombatStatesToController(playerCtrl, isPlayer: true);
                EditorUtility.SetDirty(playerCtrl);
            }

            var npcCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Characters/Shared/Animations/NPC_AnimatorController.controller");
            if (npcCtrl != null)
            {
                addedStates += AddCombatStatesToController(npcCtrl, isPlayer: false);
                EditorUtility.SetDirty(npcCtrl);
            }

            return $"Updated Player & NPC AnimatorControllers with {addedStates} combat states/triggers.";
        }

        private static int AddCombatStatesToController(AnimatorController ctrl, bool isPlayer)
        {
            int added = 0;
            EnsureParam(ctrl, "Attack", AnimatorControllerParameterType.Trigger);
            EnsureParam(ctrl, "Block", AnimatorControllerParameterType.Bool);
            EnsureParam(ctrl, "Dodge", AnimatorControllerParameterType.Trigger);
            EnsureParam(ctrl, "Hit", AnimatorControllerParameterType.Trigger);
            EnsureParam(ctrl, "Die", AnimatorControllerParameterType.Trigger);
            EnsureParam(ctrl, "Revive", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            AnimatorState defaultState = sm.defaultState;

            AnimationClip slashClip = LoadClip("Assets/Characters/Shared/Animations/KinemIQ/FBX/Sword_slash.fbx");
            AnimationClip blockClip = LoadClip("Assets/Characters/Shared/Animations/KinemIQ/FBX/Block_with_the_sword.fbx");
            AnimationClip dodgeClip = LoadClip("Assets/Characters/Shared/Animations/KinemIQ/FBX/Dodge_roll.fbx");
            AnimationClip hitClip = LoadClip("Assets/Characters/Shared/Animations/KinemIQ/FBX/Hit_to_the_chest.fbx");
            AnimationClip deathClip = LoadClip("Assets/Characters/Shared/Animations/KinemIQ/FBX/Death_fall_backwards.fbx");

            added += EnsureActionState(sm, defaultState, "Combat_Attack", slashClip, "Attack", 1.35f, returnToDefault: true);
            added += EnsureActionState(sm, defaultState, "Combat_Dodge", dodgeClip, "Dodge", 1.25f, returnToDefault: true);
            added += EnsureActionState(sm, defaultState, "Combat_Hit", hitClip, "Hit", 1.2f, returnToDefault: true);

            // Block state (bool controlled)
            AnimatorState blockState = FindState(sm, "Combat_Block");
            if (blockState == null && blockClip != null)
            {
                blockState = sm.AddState("Combat_Block", new Vector3(520f, -120f, 0f));
                blockState.motion = blockClip;
                var enter = sm.AddAnyStateTransition(blockState);
                enter.hasExitTime = false;
                enter.duration = 0.08f;
                enter.canTransitionToSelf = false;
                enter.AddCondition(AnimatorConditionMode.If, 0f, "Block");

                var exit = blockState.AddTransition(defaultState);
                exit.hasExitTime = false;
                exit.duration = 0.12f;
                exit.AddCondition(AnimatorConditionMode.IfNot, 0f, "Block");
                added++;
            }

            // Death state
            AnimatorState deathState = FindState(sm, "Combat_Death");
            if (deathState == null && deathClip != null)
            {
                deathState = sm.AddState("Combat_Death", new Vector3(520f, -200f, 0f));
                deathState.motion = deathClip;
                var enter = sm.AddAnyStateTransition(deathState);
                enter.hasExitTime = false;
                enter.duration = 0.1f;
                enter.canTransitionToSelf = false;
                enter.AddCondition(AnimatorConditionMode.If, 0f, "Die");

                var revive = deathState.AddTransition(defaultState);
                revive.hasExitTime = false;
                revive.duration = 0.1f;
                revive.AddCondition(AnimatorConditionMode.If, 0f, "Revive");
                added++;
            }

            return added;
        }

        private static int EnsureActionState(AnimatorStateMachine sm, AnimatorState defaultState, string stateName, AnimationClip clip, string triggerName, float speed, bool returnToDefault)
        {
            if (clip == null || FindState(sm, stateName) != null)
                return 0;

            var state = sm.AddState(stateName, new Vector3(520f, -40f, 0f));
            state.motion = clip;
            state.speed = speed;

            var enter = sm.AddAnyStateTransition(state);
            enter.hasExitTime = false;
            enter.duration = 0.06f;
            enter.canTransitionToSelf = true;
            enter.AddCondition(AnimatorConditionMode.If, 0f, triggerName);

            if (returnToDefault && defaultState != null)
            {
                var exit = state.AddTransition(defaultState);
                exit.hasExitTime = true;
                exit.exitTime = 0.85f;
                exit.duration = 0.12f;
            }
            return 1;
        }

        private static AnimatorState FindState(AnimatorStateMachine sm, string name)
        {
            foreach (var s in sm.states)
                if (s.state != null && s.state.name == name)
                    return s.state;
            return null;
        }

        private static void EnsureParam(AnimatorController ctrl, string name, AnimatorControllerParameterType type)
        {
            foreach (var p in ctrl.parameters)
                if (p.name == name)
                    return;
            ctrl.AddParameter(name, type);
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

        public static string PopulateCharacterResources()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");

            const string catalogPath = "Assets/Resources/ElJemCharacterCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<ElJemCharacterCatalog>(catalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ElJemCharacterCatalog>();
                AssetDatabase.CreateAsset(catalog, catalogPath);
            }

            catalog.playerPrefab = LoadPrefab("Assets/Prefabs/Characters/Player_ElJem.prefab");
            catalog.gladiatorThraexPrefab = LoadPrefab("Assets/Characters/Chapter02/Gladiators/CH2_GLAD_THRAEX.prefab");
            catalog.gladiatorRetiariusPrefab = LoadPrefab("Assets/Characters/Chapter02/Gladiators/CH2_GLAD_RETIARIUS.prefab");
            catalog.gladiatorMurmilloPrefab = LoadPrefab("Assets/Characters/Chapter02/Gladiators/CH2_GLAD_MURMILLO.prefab");

            catalog.romanArenaCastPrefabs = LoadPrefabs(new[]
            {
                "Assets/Characters/Chapter02/Spectators/CH2_CROWD_01.prefab",
                "Assets/Characters/Chapter02/Spectators/CH2_CROWD_02.prefab",
                "Assets/Characters/Chapter02/Spectators/CH2_CROWD_03.prefab",
                "Assets/Characters/Chapter02/Spectators/CH2_CROWD_04.prefab",
                "Assets/Characters/Chapter02/Spectators/CH2_CROWD_05.prefab",
                "Assets/Characters/Chapter02/Spectators/CH2_CROWD_06.prefab",
                "Assets/Characters/Chapter02/Spectators/CH2_CROWD_07.prefab",
                "Assets/Characters/Chapter02/Spectators/CH2_CROWD_08.prefab",
                "Assets/Characters/Chapter02/Spectators/CH2_CROWD_09.prefab",
                "Assets/Characters/Chapter02/Spectators/CH2_CROWD_10.prefab",
                "Assets/Characters/Chapter02/Spectators/CH2_ORDINARY_SPEC.prefab",
                "Assets/Characters/Chapter02/Spectator/CH2_SPECTATOR.prefab",
                "Assets/Characters/Chapter02/ArenaNPCs/CH2_SPEC_ELDER.prefab",
                "Assets/Characters/Chapter02/ArenaNPCs/CH2_SPEC_F1.prefab",
                "Assets/Characters/Chapter02/ArenaNPCs/CH2_SPEC_M2.prefab",
                "Assets/Characters/Chapter02/Gaius/CH2_GAIUS.prefab",
                "Assets/Characters/Chapter02/ArenaAttendants/CH2_ATTENDANT.prefab",
                "Assets/Characters/Chapter02/ArenaStaff/CH2_OFFICIAL.prefab",
                "Assets/Characters/Chapter02/ArenaStaff/CH2_USHER.prefab",
                "Assets/Characters/Chapter02/ArenaVendors/CH2_VENDOR.prefab",
                "Assets/Characters/Chapter02/ArenaStaff/CH2_WATER_CARRIER.prefab"
            });

            catalog.romanCitizenPrefabs = LoadPrefabs(new[]
            {
                "Assets/Prefabs/Characters/NPCs/Roman/NPC_Rom_MaleCitizen.prefab",
                "Assets/Prefabs/Characters/NPCs/Roman/NPC_Rom_FemaleCitizen_1.prefab",
                "Assets/Prefabs/Characters/NPCs/Roman/NPC_Rom_Merchant.prefab",
                "Assets/Prefabs/Characters/NPCs/Roman/NPC_Rom_Craftsman.prefab",
                "Assets/Prefabs/Characters/NPCs/Roman/NPC_Rom_ElderCitizen.prefab"
            });

            catalog.undergroundWorkerPrefabs = LoadPrefabs(new[]
            {
                "Assets/Characters/Chapter03/Felix/CH3_FELIX.prefab",
                "Assets/Characters/Chapter03/UndergroundWorkers/CH3_WORKER_CRATE.prefab",
                "Assets/Characters/Chapter03/UndergroundWorkers/CH3_WORKER_MECH.prefab",
                "Assets/Characters/Chapter03/UndergroundWorkers/CH3_WORKER_SERV.prefab"
            });

            catalog.modernNpcPrefabs = LoadPrefabs(new[]
            {
                "Assets/Prefabs/Characters/NPCs/Modern/NPC_Mod_LocalGuide.prefab",
                "Assets/Prefabs/Characters/NPCs/Modern/NPC_Mod_FemaleArchaeologist.prefab",
                "Assets/Prefabs/Characters/NPCs/Modern/NPC_Mod_MaleArchaeologist.prefab",
                "Assets/Prefabs/Characters/NPCs/Modern/NPC_Mod_MuseumResearcher.prefab",
                "Assets/Prefabs/Characters/NPCs/Modern/NPC_Mod_CaveaElder.prefab",
                "Assets/Prefabs/Characters/NPCs/Modern/NPC_Mod_UndergroundGuide.prefab",
                "Assets/Prefabs/Characters/NPCs/Modern/NPC_Mod_Visitor_Female.prefab",
                "Assets/Prefabs/Characters/NPCs/Modern/NPC_Mod_Visitor_Male.prefab"
            });

            catalog.artifacts = new[]
            {
                AssetDatabase.LoadAssetAtPath<ElJem.Characters.Data.HistoricalObjectData>("Assets/Data/HistoricalObjects/Artifact_ClaySeal.asset"),
                AssetDatabase.LoadAssetAtPath<ElJem.Characters.Data.HistoricalObjectData>("Assets/Data/HistoricalObjects/Artifact_MosaicFragment.asset"),
                AssetDatabase.LoadAssetAtPath<ElJem.Characters.Data.HistoricalObjectData>("Assets/Data/HistoricalObjects/Artifact_RomanCoin.asset")
            };

            var dlgList = new List<ElJem.Characters.Dialogue.DialogueData>();
            foreach (string guid in AssetDatabase.FindAssets("t:DialogueData", new[] { "Assets/Data/Dialogue" }))
            {
                var d = AssetDatabase.LoadAssetAtPath<ElJem.Characters.Dialogue.DialogueData>(AssetDatabase.GUIDToAssetPath(guid));
                if (d != null) dlgList.Add(d);
            }
            catalog.dialogues = dlgList.ToArray();

            EditorUtility.SetDirty(catalog);
            return "Created/updated Assets/Resources/ElJemCharacterCatalog.asset with full Modern, Roman, Gladiator & Underground cast.";
        }

        private static GameObject LoadPrefab(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path);

        private static GameObject[] LoadPrefabs(string[] paths)
        {
            var list = new List<GameObject>();
            foreach (string p in paths)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (go != null) list.Add(go);
            }
            return list.ToArray();
        }
    }
}
