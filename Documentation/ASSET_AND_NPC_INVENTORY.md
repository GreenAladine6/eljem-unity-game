# Asset and NPC Inventory

## Inspection limits

This inventory is based on repository paths, JSON source parameters, ScriptableObject text, prefab files, and source code. Unity MCP reported no connected Editor instance, so model visuals, actual imported rig/Avatar validity, Animator assignments, clip import settings, prefab component state, and scene placement remain unverified. Generated character JSON has `animations: false`; shared animation FBXs exist separately.

## Project asset summary

The repository contains 7 scene files, 109 prefab files, 54 FBX files, 96 material files, 31 JPG files, and 205 PNG files under `Assets` at audit time. There are 2 Animator Controller assets. The FBXs comprise the two site models, player/NPC models, and shared animation sources. No standalone `.anim`, `.wav`, `.mp3`, or `.ogg` assets were found by the extension scan used for this inventory. Additional file types may exist and were not exhaustively classified.

## Site and environment assets

| Asset | Location | Recommended use / status |
|---|---|---|
| Present-day El Jem model | `Assets/Resources/ElJemModels/PresentDay_ElJem.fbx` | Runtime present-day architecture source, loaded by `ElJemGeometry`; rendered geometry not Editor-verified. |
| Roman El Jem model | `Assets/Resources/ElJemModels/Roman_ElJem.fbx` | Runtime historical architecture source, loaded by `ElJemGeometry`; rendered geometry not Editor-verified. |
| Export manifest | `Assets/Resources/ElJemModels/ElJem_ExportManifest.json` | Model generation/import metadata. |
| Present site prefab | `Assets/Resources/ElJemPrefabs/PresentDay_ElJem.prefab` | Runtime site data and destinations used by `ElJemBootstrap`. |
| Roman site prefab | `Assets/Resources/ElJemPrefabs/Roman_ElJem.prefab` | Runtime site data and destinations used by `ElJemBootstrap`. |
| Palette material and textures | `Assets/Resources/ElJemMaterials/` | Palette and photographic reference/material resources. Includes present-day arena, cavea, galleries, hypogeum, stone, exterior, forecourt images, photo credits, and material mapping. |
| URP settings | `Assets/Settings/` | PC/mobile render-pipeline assets, renderer assets, default volume profile, and global settings. |
| Historical object assets | `Assets/Data/HistoricalObjects/` | Coin, mosaic fragment, and clay seal data assets. Their interpretation/provenance must be checked before presenting these as finds at El Jem. |

## Character inventory: generated project character set

All 16 entries below have source parameter JSON, FBX model, prefab, and Resources prefab entries. Their model identity/appearance is inferred from names and source parameters, not visual inspection. Age/gender and clothing are catalog data, not historical validation. “Roman” means the project asset is period-themed; it is not proof that a particular garment is an El Jem archaeological reconstruction.

### Modern characters

| Character / prefab | Appearance from source parameters | Available animation evidence | Recommended scene/role |
|---|---|---|---|
| `Player_Modern` | Male, 24; oversized tee, jeans, sneakers | Shared controller/animation sources exist; exact assigned clips need Editor check | Present player appearance |
| `NPC_Mod_FemaleArchaeologist` | Female, 34; field shirt, cargo trousers, sneakers | JSON says no embedded animations; shared clips/controllers exist | Present researcher |
| `NPC_Mod_LocalGuide` | Male, 50; shirt, trousers, loafers | Same limitation | Present historical guide |
| `NPC_Mod_MaleArchaeologist` | Male, 44; field shirt, cargo trousers, boots | Same limitation | Present archaeologist; closest clearly named mature male for the cavea role, but not confirmed visually as “older” |
| `NPC_Mod_MuseumResearcher` | Female, 31; blouse, skirt, loafers | Same limitation | Present researcher / heritage staff |
| `NPC_Mod_Visitor_Female` | Female, 26; peplum top, jeans, sneakers | Same limitation | Present tourist |
| `NPC_Mod_Visitor_Male` | Male, 28; short shirt, shorts, sneakers | Same limitation | Present tourist |

### Roman-themed characters

| Character / prefab | Appearance from source parameters | Available animation evidence | Recommended scene/role |
|---|---|---|---|
| `Player_Roman` | Male, 24; tunic, loincloth, sandals | Shared controller/animation sources exist; exact assignments need Editor check | Roman player appearance / gladiator transition candidate |
| `NPC_Rom_AmphitheatreWorker` | Male, 27; worn shirt, loincloth, sandals | JSON says no embedded animations; shared clips/controllers exist | Roman arena/service attendant |
| `NPC_Rom_Craftsman` | Male, 39; tunic, knee-length wrap, sandals | Same limitation | Roman worker / artisan, not a spectator by default |
| `NPC_Rom_ElderCitizen` | Male, 66; long tunic, loincloth, sandals | Same limitation | Roman spectator; not the modern cavea guide |
| `NPC_Rom_FemaleCitizen_1` | Female, 35; long tunic, wrap, sandals | Same limitation | Roman spectator |
| `NPC_Rom_FemaleCitizen_2` | Female, 23; tunic, wrap, sandals | Same limitation | Roman spectator |
| `NPC_Rom_MaleCitizen` | Male, 41; tunic, loincloth, sandals | Same limitation | Roman spectator |
| `NPC_Rom_Merchant` | Male, 47; long tunic, loincloth, sandals | Same limitation | Roman vendor / merchant |
| `NPC_Rom_PorterWorker` | Male, 31; singlet, wrap, sandals | Same limitation | Roman laborer / attendant |

Character source parameter files are under `Assets/Characters/SourceParams/`; FBXs under `Assets/Characters/MainCharacter/` and `Assets/Characters/NPCs/`; production prefabs under `Assets/Prefabs/Characters/`; runtime Resources prefabs under `Assets/Resources/ElJemCharacters/`; character identity data under `Assets/Data/Characters/`.

## Additional chapter character library

`Assets/Characters/Chapter01/` through `Chapter06/` contain an additional 61 named prefab/data pairs. This includes:

- Chapter 1: Lucius, Marcus, assistant, customer, elder, inspector, vendor, walker, woman.
- Chapter 2: Gaius, attendant, official, usher, vendor, three gladiator archetypes (`CH2_GLAD_MURMILLO`, `CH2_GLAD_RETIARIUS`, `CH2_GLAD_THRAEX`), arena spectators, and a ten-prefab crowd set (`CH2_CROWD_01`–`10`) plus ordinary spectator.
- Chapter 3: Felix and four underground workers (`CH3_WORKER_CRATE`, `MECH`, `PASSAGE`, `SERV`).
- Chapters 4–6: artisans, residents, civic figures, returning characters, and named narrative characters.

The library contains promising historical cast and crowd variants. Clothing, facial appearance, controller assignments, animation states, and suitability for specific roles have not been visually checked. These characters should be considered for reuse after Unity inspection rather than duplicated.

Runtime-accessible chapter character prefabs currently enumerated in `Assets/Resources/ElJemCharacters/` include Chapter 2 attendant/crowd 01–04/Gaius/gladiators/official/usher/vendor and Chapter 3 Felix/workers, plus the generated 16-character set. The rest of the chapter library may not be Resources-loadable without explicit references.

## Animation assets

Animator Controllers:

- `Assets/Characters/MainCharacter/Animations/Player_AnimatorController.controller`
- `Assets/Characters/Shared/Animations/NPC_AnimatorController.controller`

Shared KinemIQ FBX animation sources under `Assets/Characters/Shared/Animations/KinemIQ/FBX/` include idle variants (relaxed, talking, sitting, arms folded, sword, crouching), walk/run variants, jumps, climb, pickup/interact, sit/stand, sword block/slash, punches, zombie attacks, hit reactions, dodge roll, and death fall. These are potential animation sources only; clip import settings, Humanoid compatibility, and controller state/motion assignments require Editor verification. There are no standalone `.anim` clips in the filesystem scan.

## Props, audio, and materials

- Materials: 96 `.mat` files total; inspect shaders and assignments in Unity before modifying.
- Textures: JPG/PNG files include El Jem photographic references and character/environment materials.
- Audio: no `.wav`, `.mp3`, or `.ogg` was found in the extension scan. Check any other formats before deciding audio is absent. Existing `ElJemAudioManager` synthesizes/coordinates some runtime ambience as source code; verify its output in Play Mode when available.
- Props/weapons/lion: no role should be assigned based on filename alone; scene/prefab asset search in Unity is pending. The chapter cast and combat code suggest arena content exists in some form, but this inventory does not claim the lion model or historical prop content has been confirmed.

## Existing character/controller scripts

- `Assets/Scripts/Characters/Player/ThirdPersonCharacterController.cs`
- `Assets/Scripts/Characters/Player/ThirdPersonCameraRig.cs`
- `Assets/Scripts/Characters/Player/PlayerAppearanceController.cs`
- `Assets/Scripts/Characters/Player/CharacterIKController.cs`
- `Assets/Scripts/Characters/NPC/` (behavior and interaction scripts)
- `Assets/Scripts/Characters/Dialogue/` (data and dialogue UI)
- `Assets/Scripts/Characters/Timeline/` (period, timeline transitions, historical-object data, object toggle)
- Root `Assets/Scripts/ElJem*` contains the separate runtime exploration/combat implementation listed in `PROJECT_AUDIT.md`.

## Recommended next inspection

Reconnect Unity MCP, select the project instance, then inspect each target bootstrap scene, its loaded site prefab, the player and camera, NPC/catalog prefabs, Animator components and controllers, all three historical object assets, combat lion template, lighting, audio sources, colliders, and navigation. Update this inventory with actual Inspector evidence before placing or rebuilding characters.
