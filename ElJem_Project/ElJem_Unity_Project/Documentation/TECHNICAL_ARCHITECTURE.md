# Technical Architecture

## Source projects

The current workspace contains two complementary source trees:

- `main` Git branch: Unity 6000.6.4f1, URP, Input System, uGUI, character prefabs, player/NPC controllers, dialogue, artifacts, and timeline scaffolding.
- `ElJem_Project/ElJem_Unity_Project`: Unity 6000.6.0f1, Built-in pipeline, Roman/present El Jem FBXs, runtime geometry/collision/LOD generation, and exploration anchors.

Integrate by preserving the `main` branch asset GUIDs and keeping the archive's source copy intact. Import only required folders and merge package/settings changes deliberately. The desired final editor baseline is 6000.6.4f1, already installed; a clean editor import is still required.

## Existing main-branch systems to extend

- Player: `ThirdPersonCharacterController`, `ThirdPersonCameraRig`, `PlayerAppearanceController`, optional `CharacterIKController`.
- Interaction: `PlayerInteractionController`, `IInteractable`, `NPCInteractable`, `ArchaeologicalArtifactInteractable`.
- Dialogue: `DialogueData`, `DialogueUIController`.
- NPC: `NPCBehaviorController`, `CircularNPCWalker`, `NPCMovementManager`, `CharacterIdentityData`.
- Timeline: `HistoricalTimelineManager`, `HistoricalPeriod`, `TimelineObjectToggle`, `TimelineTransitionUI`, `HistoricalObjectData`.
- Visual assets: `Player_ElJem`, modern archaeologists/visitors, Roman citizens/staff, gladiator outfit prefabs, spectators, chapter-specific characters, animator controllers, and clips.

These systems already implement general inspect/talk interactions, period toggling, and an artifact flashback callback. Avoid parallel replacements. Add El Jem discoveries through their current data/interaction API, with a small adapter only where the artifact's current “enter flashback” action is too broad.

## Proposed ownership

| Component | Responsibility |
|---|---|
| `ElJemSite` / `ElJemGeometry` | Load and group the two architecture states; build structural collision and LODs |
| `HistoricalTimelineManager` | Own current period, transition lock, saved modern transform, and state change events |
| `DiscoveryData` | Title, historical copy, narration/subtitle text, optional clip, focus point, flashback flag |
| `DiscoveryPresentation` | Panel, focus, subtitle and narration playback; close/continue callbacks |
| `CombatMissionManager` | Mission stage, objectives, restart, victory/defeat outcomes |
| `CombatantHealth` | Health value, damage event, defeated state |
| `GladiatorCombatController` | Attack, dodge, block, hit windows, damage feedback |
| `LionCombatAI` | Idle → approach → attack → recover loop, telegraph and defeat |
| Roman/present state roots | Own timeline-specific geometry, NPCs, ambience, and decoration activation |

Use ScriptableObjects for immutable discovery and mission tuning data. Keep current completion state and actor health in runtime state objects or scene managers rather than modifying shared ScriptableObjects.

## Integration constraints

- Preserve `.meta` files for all reused assets. Main's code is under an assembly definition and depends on Input System and uGUI. Character materials use URP.
- The El Jem archive currently uses legacy `Input`; integration must enable Both input backends or convert those calls to Input System APIs.
- The integrated project uses URP for imported character materials; keep existing architecture material assignments intact. Unity editor validation remains pending because the license client could not initialize.
- The custom low-poly lion is loaded from `Resources/ElJemLion`; its AI and procedural animation are separate components.
- Avoid adding Cinemachine: the existing player camera rig is reusable.
- The Roman model is large; use current runtime batching/LOD and keep animated crowd size small. Static or seated spectators should be preferred.
- The existing Git worktree is dirty with thousands of deletions under `Documents/ElJem_Project` and an untracked replacement directory. Preserve those changes; do not switch branches, reset, or overwrite the index during integration.

## Validation plan

1. Unity import: no compile or missing-reference errors after importing the selected main-branch folders and model assets.
2. Scene check: main player, camera, discovery triggers, architecture roots, and timeline manager resolve.
3. Discovery check: each of five entries opens, subtitles match narration text, completion is unique, and only the arena starts the flashback.
4. Timeline check: correct player/outfit/state root activates; return restores exact saved position; repeated transitions do not duplicate NPCs or listeners.
5. Combat check: attack hit windows, dodge/block damage, lion state loop, each stage, restart, victory, and defeat.
6. Standalone check: main scene launches, state toggles work, and input/camera remain functional in a player build.

Unity editor validation was attempted during the audit but licensing initialization stalled because another Unity license client was active. Repeat this plan once a licensed editor session is available.
