using System;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ElJem.Editor
{
    /// <summary>
    /// Creates polished running and trimmed jump/landing clips and updates
    /// Player_AnimatorController and Player_ElJem prefabs for realistic locomotion,
    /// collision-safe CharacterController sizing, and crisp JumpStart->Rising->Falling->Landing.
    /// Preserves Walk_forwards behavior intact.
    /// </summary>
    public static class ElJemAnimationPolishEditor
    {
        private const string AnimFolder = "Assets/Characters/MainCharacter/Animations";

        [MenuItem("El Jem/Polish Player Run & Jump Animations")]
        public static string ApplyAnimationAndControllerPolish()
        {
            if (!AssetDatabase.IsValidFolder(AnimFolder))
                AssetDatabase.CreateFolder("Assets/Characters/MainCharacter", "Animations");

            AnimationClip runBase = LoadClip("Assets/Characters/Shared/Animations/KinemIQ/FBX/Run_jog_forwards.fbx");
            AnimationClip idleClip = LoadClip("Assets/Characters/Shared/Animations/KinemIQ/FBX/Idle_relaxed.fbx");
            AnimationClip walkClip = LoadClip("Assets/Characters/Shared/Animations/KinemIQ/FBX/Walk_forwards.fbx");
            AnimationClip jumpTakeOff = LoadClip("Assets/Characters/Shared/Animations/KinemIQ/FBX/Jump_take_off.fbx");
            AnimationClip jumpAir = LoadClip("Assets/Characters/Shared/Animations/KinemIQ/FBX/Jump_in_the_air.fbx");
            AnimationClip jumpLand = LoadClip("Assets/Characters/Shared/Animations/KinemIQ/FBX/Jump_landing.fbx");
            AnimationClip victoryClip = LoadClip("Assets/Characters/Shared/Animations/KinemIQ/FBX/Action_dance.fbx")
                                     ?? LoadClip("Assets/Characters/Shared/Animations/KinemIQ/FBX/Action_interact.fbx");

            AnimationClip polishedRun = BuildPolishedRunClip(runBase);
            AnimationClip trimmedStart = BuildTrimmedClip(jumpTakeOff, "Player_JumpStart", 0f, 0.25f, loop: false);
            AnimationClip trimmedLand = BuildTrimmedClip(jumpLand, "Player_JumpLand", 0f, 0.62f, loop: false);

            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimFolder + "/Player_AnimatorController.controller");
            if (ctrl == null)
                throw new InvalidOperationException("Missing Player_AnimatorController.controller");

            EnsureParam(ctrl, "Speed", AnimatorControllerParameterType.Float);
            EnsureParam(ctrl, "IsGrounded", AnimatorControllerParameterType.Bool);
            EnsureParam(ctrl, "VerticalVelocity", AnimatorControllerParameterType.Float);
            EnsureParam(ctrl, "Jump", AnimatorControllerParameterType.Trigger);
            EnsureParam(ctrl, "Victory", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;

            // 1. Update Locomotion BlendTree (preserve Walk_forwards at 2.2, polished run at 5.2 with matched stride speed)
            AnimatorState loco = FindState(sm, "Locomotion");
            if (loco != null)
            {
                var tree = new BlendTree
                {
                    name = "LocomotionTree",
                    blendType = BlendTreeType.Simple1D,
                    blendParameter = "Speed",
                    useAutomaticThresholds = false
                };
                tree.AddChild(idleClip, 0.0f);
                tree.AddChild(walkClip, 2.2f);
                tree.AddChild(polishedRun, 5.2f);

                var children = tree.children;
                if (children.Length == 3)
                {
                    children[0].timeScale = 1.0f;
                    children[1].timeScale = 1.0f; // Keep existing good walking behavior
                    children[2].timeScale = 0.85f; // 6.15 m/s * 0.85 = 5.23 m/s matching runSpeed=5.2
                    tree.children = children;
                }

                // Store blend tree as sub-asset on controller
                var existingAssets = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(ctrl));
                foreach (var a in existingAssets)
                {
                    if (a is BlendTree && a != loco.motion)
                        UnityEngine.Object.DestroyImmediate(a, true);
                }
                if (loco.motion is BlendTree oldBt)
                    UnityEngine.Object.DestroyImmediate(oldBt, true);

                AssetDatabase.AddObjectToAsset(tree, ctrl);
                loco.motion = tree;
            }

            // 2. Rebuild crisp 5-state Jump machine: Locomotion -> JumpStart -> Rising -> Falling -> Landing -> Locomotion
            RemoveStateIfExists(sm, "JumpStart");
            RemoveStateIfExists(sm, "JumpAir");
            RemoveStateIfExists(sm, "Rising");
            RemoveStateIfExists(sm, "Falling");
            RemoveStateIfExists(sm, "JumpLand");
            RemoveStateIfExists(sm, "Landing");
            RemoveStateIfExists(sm, "Combat_Victory");

            // Clear old jump/falling transitions from Locomotion
            if (loco != null)
            {
                var kept = new System.Collections.Generic.List<AnimatorStateTransition>();
                foreach (var tr in loco.transitions)
                {
                    if (tr.destinationState != null)
                        kept.Add(tr);
                }
                loco.transitions = kept.ToArray();
            }

            var sJumpStart = sm.AddState("JumpStart", new Vector3(120, 220, 0));
            sJumpStart.motion = trimmedStart != null ? trimmedStart : jumpTakeOff;
            sJumpStart.speed = 1.25f;

            var sRising = sm.AddState("Rising", new Vector3(320, 290, 0));
            sRising.motion = jumpAir;
            sRising.speed = 1.0f;

            var sFalling = sm.AddState("Falling", new Vector3(540, 220, 0));
            sFalling.motion = jumpAir;
            sFalling.speed = 0.9f;

            var sLanding = sm.AddState("Landing", new Vector3(320, 140, 0));
            sLanding.motion = trimmedLand != null ? trimmedLand : jumpLand;
            sLanding.speed = 1.35f;

            if (loco != null)
            {
                // Grounded -> JumpStart
                var toStart = loco.AddTransition(sJumpStart);
                toStart.hasExitTime = false;
                toStart.duration = 0.05f;
                toStart.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

                // Grounded -> Falling (stepping off ledge/stairs)
                var toFall = loco.AddTransition(sFalling);
                toFall.hasExitTime = false;
                toFall.duration = 0.12f;
                toFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
                toFall.AddCondition(AnimatorConditionMode.Less, -2.0f, "VerticalVelocity");
            }

            // JumpStart -> Rising
            var startToRise = sJumpStart.AddTransition(sRising);
            startToRise.hasExitTime = true;
            startToRise.exitTime = 0.85f;
            startToRise.duration = 0.08f;
            startToRise.AddCondition(AnimatorConditionMode.Greater, 0.1f, "VerticalVelocity");

            // JumpStart -> Falling (if apex passed very quickly)
            var startToFall = sJumpStart.AddTransition(sFalling);
            startToFall.hasExitTime = true;
            startToFall.exitTime = 0.85f;
            startToFall.duration = 0.08f;
            startToFall.AddCondition(AnimatorConditionMode.Less, 0.1f, "VerticalVelocity");

            // JumpStart -> Landing (tiny hop)
            var startToLand = sJumpStart.AddTransition(sLanding);
            startToLand.hasExitTime = true;
            startToLand.exitTime = 0.55f;
            startToLand.duration = 0.06f;
            startToLand.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            startToLand.AddCondition(AnimatorConditionMode.Less, 0.2f, "VerticalVelocity");

            // Rising -> Falling
            var riseToFall = sRising.AddTransition(sFalling);
            riseToFall.hasExitTime = false;
            riseToFall.duration = 0.10f;
            riseToFall.AddCondition(AnimatorConditionMode.Less, 0.2f, "VerticalVelocity");

            // Rising -> Landing (hit ceiling/ledge)
            var riseToLand = sRising.AddTransition(sLanding);
            riseToLand.hasExitTime = false;
            riseToLand.duration = 0.05f;
            riseToLand.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");

            // Falling -> Landing (immediate on ground touch!)
            var fallToLand = sFalling.AddTransition(sLanding);
            fallToLand.hasExitTime = false;
            fallToLand.duration = 0.04f;
            fallToLand.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");

            if (loco != null)
            {
                // Landing -> Locomotion (moving: quick blend back to walk/run)
                var landToMove = sLanding.AddTransition(loco);
                landToMove.hasExitTime = true;
                landToMove.exitTime = 0.35f;
                landToMove.duration = 0.10f;
                landToMove.AddCondition(AnimatorConditionMode.Greater, 0.45f, "Speed");

                // Landing -> Locomotion (stationary)
                var landToIdle = sLanding.AddTransition(loco);
                landToIdle.hasExitTime = true;
                landToIdle.exitTime = 0.78f;
                landToIdle.duration = 0.14f;
            }

            // Landing -> JumpStart (chained jump)
            var landToJump = sLanding.AddTransition(sJumpStart);
            landToJump.hasExitTime = false;
            landToJump.duration = 0.05f;
            landToJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

            // 3. Victory Celebration state
            if (victoryClip != null && loco != null)
            {
                var sVictory = sm.AddState("Combat_Victory", new Vector3(520, -280, 0));
                sVictory.motion = victoryClip;
                sVictory.speed = 1.0f;

                var toVic = sm.AddAnyStateTransition(sVictory);
                toVic.hasExitTime = false;
                toVic.duration = 0.12f;
                toVic.canTransitionToSelf = false;
                toVic.AddCondition(AnimatorConditionMode.If, 0f, "Victory");

                var vicToLoco = sVictory.AddTransition(loco);
                vicToLoco.hasExitTime = true;
                vicToLoco.exitTime = 0.92f;
                vicToLoco.duration = 0.2f;
            }

            EditorUtility.SetDirty(ctrl);

            // 4. Update Player_ElJem prefabs CharacterController dimensions
            UpdatePlayerPrefab("Assets/Prefabs/Characters/Player_ElJem.prefab");
            UpdatePlayerPrefab("Assets/Resources/ElJemCharacters/Player_ElJem.prefab");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "Polished Run/Jump clips, updated Player_AnimatorController 5-state jump machine, and tuned Player_ElJem CharacterController.";
        }

        private static AnimationClip BuildPolishedRunClip(AnimationClip source)
        {
            if (source == null) return null;
            string outPath = AnimFolder + "/Player_Run_Polished.anim";
            if (File.Exists(outPath))
                AssetDatabase.DeleteAsset(outPath);

            var clip = UnityEngine.Object.Instantiate(source);
            clip.name = "Player_Run_Polished";
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            settings.loopBlend = true;
            settings.loopBlendOrientation = true;
            settings.loopBlendPositionY = true;
            settings.loopBlendPositionXZ = true;
            settings.keepOriginalOrientation = false;
            settings.keepOriginalPositionY = true;
            settings.keepOriginalPositionXZ = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            float len = clip.length;
            var bindings = AnimationUtility.GetCurveBindings(clip);
            foreach (var b in bindings)
            {
                AnimationCurve c = AnimationUtility.GetEditorCurve(clip, b);
                if (c == null || c.keys.Length == 0) continue;

                if (b.propertyName == "RootT.x")
                {
                    // Remove lateral drift completely
                    var flat = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(len, 0f));
                    AnimationUtility.SetEditorCurve(clip, b, flat);
                }
                else if (b.propertyName == "RootT.z")
                {
                    // Make root Z progression perfectly linear so in-place subtraction has zero surge/slip
                    float z0 = c.keys[0].value;
                    float z1 = c.keys[c.keys.Length - 1].value;
                    var linear = AnimationCurve.Linear(0f, z0, len, z1);
                    AnimationUtility.SetEditorCurve(clip, b, linear);
                }
                else if (b.propertyName == "RootT.y")
                {
                    // Slightly lower hip at stance (-0.045m) and soften excessive bounce for grounded stride
                    var keys = c.keys;
                    float avg = 0.87f;
                    for (int i = 0; i < keys.Length; i++)
                    {
                        float delta = keys[i].value - avg;
                        keys[i].value = avg + delta * 0.78f - 0.045f;
                    }
                    c.keys = keys;
                    AnimationUtility.SetEditorCurve(clip, b, c);
                }
                else if (b.propertyName == "LeftFootT.x")
                {
                    // Dampen wide lateral crossover toward natural left running lane (-0.09m)
                    var keys = c.keys;
                    for (int i = 0; i < keys.Length; i++)
                        keys[i].value = Mathf.Lerp(keys[i].value, -0.09f, 0.72f);
                    c.keys = keys;
                    AnimationUtility.SetEditorCurve(clip, b, c);
                }
                else if (b.propertyName == "RightFootT.x")
                {
                    // Dampen wide lateral crossover toward natural right running lane (+0.09m)
                    var keys = c.keys;
                    for (int i = 0; i < keys.Length; i++)
                        keys[i].value = Mathf.Lerp(keys[i].value, 0.09f, 0.72f);
                    c.keys = keys;
                    AnimationUtility.SetEditorCurve(clip, b, c);
                }
            }

            AssetDatabase.CreateAsset(clip, outPath);
            return AssetDatabase.LoadAssetAtPath<AnimationClip>(outPath);
        }

        private static AnimationClip BuildTrimmedClip(AnimationClip source, string clipName, float startTime, float endTime, bool loop)
        {
            if (source == null) return null;
            string outPath = $"{AnimFolder}/{clipName}.anim";
            if (File.Exists(outPath))
                AssetDatabase.DeleteAsset(outPath);

            float clampedEnd = Mathf.Min(source.length, endTime);
            float duration = Mathf.Max(0.10f, clampedEnd - startTime);

            var clip = new AnimationClip { name = clipName, frameRate = source.frameRate };
            var bindings = AnimationUtility.GetCurveBindings(source);
            const int sampleSteps = 16;

            foreach (var b in bindings)
            {
                AnimationCurve srcCurve = AnimationUtility.GetEditorCurve(source, b);
                if (srcCurve == null) continue;
                var keys = new Keyframe[sampleSteps + 1];
                for (int i = 0; i <= sampleSteps; i++)
                {
                    float u = (float)i / sampleSteps;
                    float srcT = startTime + u * duration;
                    float dstT = u * duration;
                    keys[i] = new Keyframe(dstT, srcCurve.Evaluate(srcT));
                }
                var trimmed = new AnimationCurve(keys);
                for (int i = 0; i < trimmed.keys.Length; i++)
                    AnimationUtility.SetKeyBroken(trimmed, i, false);
                AnimationUtility.SetEditorCurve(clip, b, trimmed);
            }

            var settings = AnimationUtility.GetAnimationClipSettings(source);
            settings.loopTime = loop;
            settings.loopBlend = loop;
            settings.stopTime = duration;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            AssetDatabase.CreateAsset(clip, outPath);
            return AssetDatabase.LoadAssetAtPath<AnimationClip>(outPath);
        }

        private static void UpdatePlayerPrefab(string prefabPath)
        {
            if (!File.Exists(prefabPath)) return;
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) return;

            var cc = root.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.radius = 0.36f;
                cc.height = 1.80f;
                cc.center = new Vector3(0f, 0.90f, 0f);
                cc.skinWidth = 0.04f;
                cc.stepOffset = 0.32f;
                cc.slopeLimit = 46f;
            }

            foreach (var anim in root.GetComponentsInChildren<Animator>(true))
                anim.applyRootMotion = false;

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void RemoveStateIfExists(AnimatorStateMachine sm, string name)
        {
            AnimatorState st = FindState(sm, name);
            if (st != null) sm.RemoveState(st);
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
    }
}
