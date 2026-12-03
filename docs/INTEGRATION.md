# Integrating into Another Unity Project

This prototype is organised so its character systems can be copied into a larger project. Copy folders, never individual files without their `.meta` files, so GUID references survive.

## Reusable systems

| System | Location | Depends on |
|---|---|---|
| Player locomotion (`ThirdPersonCharacterController`) | `Assets/Scripts/Characters/Player/` | `CharacterController`, Input System, `PlayerAppearanceController` |
| Camera rig (`ThirdPersonCameraRig`) | `Assets/Scripts/Characters/Player/` | Input System (optional `lookAction`) |
| Outfit switching (`PlayerAppearanceController`, `PrototypeTestingUI`) | `Assets/Scripts/Characters/Player/` | Timeline types (`HistoricalPeriod`), uGUI |
| IK (`CharacterIKController`) | `Assets/Scripts/Characters/Player/` | Animator on a Humanoid rig |
| NPC behaviour, walking, identity | `Assets/Scripts/Characters/NPC/` | `CharacterIdentityData` (ScriptableObject) |
| Interaction (`PlayerInteractionController`, `NPCInteractable`, `IInteractable`) | `Assets/Scripts/Characters/Interaction/` | NPC, Dialogue and Timeline scripts |
| Dialogue UI | `Assets/Scripts/Characters/Dialogue/` | uGUI, `DialogueData` |
| Historical timeline | `Assets/Scripts/Characters/Timeline/` | Player appearance, UI |

All scripts compile into one assembly, `ElJem.Characters` (references: `Unity.InputSystem`, `Unity.InputSystem.ForUI`, `UnityEngine.UI`). Because the systems reference each other, transfer `Assets/Scripts/` as a whole.

## Animator controllers

| Controller | Location | Parameters |
|---|---|---|
| `Player_AnimatorController` | `Assets/Characters/MainCharacter/Animations/` | `Speed` (float), `IsGrounded`, `IsTalking` (bool), `Jump`, `PickUp`, `Talk`, `EndTalk` (triggers) |
| `NPC_AnimatorController` | `Assets/Characters/Shared/Animations/` | `Speed`, `IsGrounded`, `IsSeated`, triggers `Talk`, `Wave`, `LookAround`, `Point`, `Bow`, `PickUp`, `SitDown`, `EndTalk` |

The player locomotion blend tree is driven by `Speed` with thresholds 0 / 1.75 / 4.6, which match the walk and run speeds on `ThirdPersonCharacterController`. If you change those speeds, update the thresholds too.

## Dependencies

| Type | Items |
|---|---|
| Unity packages (restored from `Packages/manifest.json`) | `com.unity.inputsystem` 1.19.0, `com.unity.render-pipelines.universal` 17.6.0, `com.unity.timeline` 6.6.0, `com.unity.ugui` 2.6.0, `com.unity.ai.navigation` 2.0.12 |
| Tags | `Player`, `NPC`, `Artifact`, `ModernPeriod`, `RomanPeriod` are defined in the project; no script references them and the test scene only uses `MainCamera`. Prefabs may still use them, so check before dropping them |
| Scene objects | Player (with `CharacterController`, `PlayerAppearanceController`, `ThirdPersonCharacterController`, `PlayerInteractionController`), Main Camera with `ThirdPersonCameraRig`, NPCs with a collider + `NPCBehaviorController` + `NPCInteractable` |
| Runtime-created objects | `DialogueUIController` creates its own `EventSystem` if needed; `PrototypeTestingUI` builds its own canvas |
| Optional external tool | `ara3d` via `npx`, only to generate new NPC FBX files (see `Assets/Documentation/HowToAddNPCs.md`) |

## What to transfer

| Transfer | Folders |
|---|---|
| Safe to copy as-is | `Assets/Scripts`, `Assets/Characters`, `Assets/Prefabs`, `Assets/Data`, `Assets/Documentation` |
| Copy if you want the demo | `Assets/Scenes/CharacterTestingEnvironment.unity` (and its dependencies) |
| Review before copying | `Assets/InputSystem_Actions.inputactions` (merge into your actions), `Assets/Settings` (URP assets) |
| Do **not** overwrite | `ProjectSettings/*`, `Packages/manifest.json`, your Input settings, render pipeline settings, quality settings, build settings |

## Settings to merge by hand

1. **Packages:** add the packages listed above to the target project's `Packages/manifest.json` through the Package Manager rather than replacing the file.
2. **Active Input Handling:** this project uses the new Input System only (`Active Input Handling = Input System Package`). The scripts read `Keyboard.current` directly, so the target project must have the Input System package enabled.
3. **Tags:** if your copied prefabs use them, add the five project tags under **Edit > Project Settings > Tags and Layers**. Scripts do not depend on them.
4. **Render pipeline:** materials and shaders assume URP. If the target uses Built-in or HDRP, materials need conversion.
5. **Input actions:** the Player does not assign `InputActionReference` fields, so it uses the built-in keyboard fallback. To use your own actions, assign `moveAction`, `runAction`, `jumpAction`, `crouchAction`, `pickUpAction`.
6. **Build settings:** add the scenes you need; only `SampleScene` is enabled here.
7. **Assembly definition:** keep `ElJem.Characters.asmdef` so the scripts compile separately from the target project's code.

## Integration steps

1. Make sure the target project is under version control.
2. Install the packages listed above and set Active Input Handling to the Input System.
3. Copy `Assets/Scripts`, `Assets/Characters`, `Assets/Prefabs`, `Assets/Data` with their `.meta` files.
4. Add the project tags if your copied prefabs use them.
5. Open the demo scene copy and confirm the Console has no errors.
6. Assign any input action references you want to use instead of the fallback.
