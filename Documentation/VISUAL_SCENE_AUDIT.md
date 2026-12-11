# El Jem Visual and Technical Scene Audit

Audit date: 2026-12-11  
Project path: `C:\Users\Green Ala\OneDrive\Documents\eljem-unity-game`  
Unity Editor version (`ProjectSettings/ProjectVersion.txt`): `6000.6.0f1`  
Scope: Full-resolution visual inspection of all files under `images/`, serialized scene/prefab/ScriptableObject inspection, C# source inspection, and Unity MCP connectivity verification. No scenes, prefabs, scripts, materials, screenshots, or `.meta` files were modified.

## Evidence key

- **Confirmed**: Directly observed in an image under `images/`, a serialized Unity asset/scene/prefab/settings file, C# source code, or live Unity MCP output in this session.
- **Reasonable interpretation**: Logical reading of observed files and visual evidence, not verified in a running Unity Editor session.
- **Unknown**: Cannot be determined without opening the project in a live Unity Editor session or receiving additional Editor screenshots (Hierarchy, Inspector, Project window).

---

## 1. Screenshot inventory

All eight image files in `images/` were opened and inspected at full available resolution. No nested subfolders exist inside `images/`.

| File | Size | Visible content | Identification & classification |
|---|---:|---|---|
| `images/present day model.png` | 113,037 B | Cropped Unity Scene viewport (grey grid floor, grey horizon). Shows a broad beige tiled ground plane with small green tree-like objects; a dark/shadowed curved multi-tier arched outer wall on the left/back that shifts to light beige on the right; an **orange selection outline** around an oval arena floor with a white vertical line/gizmo extending upward from the center and four tiny blue humanoid/capsule-like figures inside; a dark brown rectangular ramp/bridge extending from the arena toward the back right; a partial grey arched cavea/seating segment on the right of the oval; a ring of small beige blocks along the unbuilt arc; and stepped radial beige wall blocks on the far right. | **Confirmed:** Only Unity Editor Scene view screenshot in `images/`. **Unknown:** Open scene filename (`PresentDay_ElJem.unity`, `ElJem_Main.unity`, or another scene), selected GameObject name, Hierarchy, Inspector, and Project window (none are visible in the crop). **Interpretation:** Likely an early/simplified present-day blockout or partial model view. |
| `images/reel_eljem_picture.png` | 5,811,566 B | High aerial view of the complete El Jem amphitheatre and surrounding modern town streets/buildings. Left overlay nav bar (`home`, `1` active, `2–7`, `flag`), bottom media playback bar, top title `"All roads lead to El Jem"`. | **Confirmed:** External interactive 3D web-tour / photogrammetry capture (not a Unity Editor screenshot). Useful only for real-world spatial reference. |
| `images/reel_eljem_side_picture.png` | 4,922,491 B | Exterior side view of the standing 3-tier arched limestone façade. Left nav (`2` active), bottom media bar (`0:00`–`0:44`), top title `"An architectural feat"`. | **Confirmed:** External 3D web-tour capture (not Unity). |
| `images/eljem_another_side_picture.png` | 5,328,465 B | Wide oblique aerial view showing the ruined lower masonry piers in the foreground/left, standing 3-tier wall on the right, and reconstructed curved seating on the far side of the arena. Left nav (`3` active), top title `"A spectator's view"`. | **Confirmed:** External 3D web-tour capture (not Unity). |
| `images/under_ground.png` | 2,431,458 B | First-person view inside a vaulted stone underground tunnel looking toward an illuminated subterranean gallery opening. Left nav (`5` active), bottom media bar (`0:00`–`0:44`), top title `"Behind the scenes"`. | **Confirmed:** External 3D web-tour capture (not Unity). |
| `images/overview_eljem.png` | 5,136,191 B | Elevated interior oblique view showing reconstructed cavea seating on the left, standing arched interior walls around the arena, and ruined radial piers in foreground. Left nav (`7` active), top title `"An evolving legacy"`. | **Confirmed:** External 3D web-tour capture (not Unity). |
| `images/Capture_2026-11-13_111050_5391468_d83276b784b64acf8fb2e6806e6167c6.png` | 950,324 B | Cropped close-up oblique capture of the lower ruined radial masonry piers, grassy corridors, a stone staircase inside an archway, and the arena floor with a dark rectangular cover above. Cropped media buttons at bottom-left. | **Confirmed:** Cropped 3D web-tour capture (not Unity). |
| `images/real_eljem_entrance.png` | 1,390,636 B | Cropped vertical-aspect capture from a similar angle showing the lower arched corridors, interior staircase, ruined piers, and opposite arena wall above. Bottom-left media buttons visible. | **Confirmed:** Cropped 3D web-tour capture (not Unity). Exact entrance role is suggested by filename only, not labeled visually. |

### Screenshot identification summary

- **Confirmed:** None of the 8 images shows a Unity **Hierarchy** panel, **Inspector** panel, **Project/Assets** window, or **Game** view.
- **Confirmed:** No screenshot can be positively identified as `Roman_ElJem.unity`.
- **Confirmed:** Only `images/present day model.png` depicts a Unity Scene viewport, and it lacks scene tabs, gizmo labels, or panel chrome needed to map it definitively to `PresentDay_ElJem.unity` vs. another scene or prefab stage.

---

## 2. Reconstructed hierarchies (Screenshots vs. Serialized Project Files)

### A. `PresentDay_ElJem.unity`

#### From screenshots
- **Confirmed:** No Hierarchy panel appears in any screenshot, so GameObject names, parent-child indentation, components, and numeric transforms cannot be reconstructed from screenshots alone.
- **Reasonable interpretation:** `images/present day model.png` visually aligns with a present-day partial-amphitheatre layout (one curved standing side, one ruined pier side, partial cavea section, ground plane, and small trees), though whether it captures `PresentDay_ElJem.unity` at edit time, play time, or an earlier prototype scene is **Unknown**.

#### From serialized scene & runtime bootstrap code (Confirmed)
`Assets/Scenes/PresentDay_ElJem.unity` serializes only **one root GameObject**:

```text
PresentDay_ElJem.unity (serialized)
└── El Jem scene loader [Transform (0,0,0), ElJemBootstrap (mode = 1, useCharacterPrototype = true, spawnNpcCrowds = true)]
```

At runtime (`ElJemBootstrap.Awake()`), `mode = 1` instantiates both `Resources/ElJemPrefabs/Roman_ElJem.prefab` (set inactive) and `Resources/ElJemPrefabs/PresentDay_ElJem.prefab` (set active), calls `activeSite.Prepare()` -> `ElJemGeometry.Build()`, and creates additional unparented scene roots:

```text
PresentDay_ElJem.unity (runtime-generated roots inferred from ElJemBootstrap / ElJemGameFlow / ElJemGeometry)
├── El Jem scene loader [serialized]
├── Roman_ElJem [ElJemSite (presentDay = 0), inactive initially]
├── PresentDay_ElJem [ElJemSite (presentDay = 1), active initially]
│   ├── Exterior / Cavea / Stairs / Arena / Galleries / Underground [category groups built by ElJemGeometry]
│   │   └── (Optional Sector_* / Stair_Study / Vault_Study) -> Architecture (MeshFilter + MeshRenderer), Distant masonry, MeshCollider, LODGroup
│   ├── Studies [inactive unless a Study destination is selected]
│   └── Present Day Stone Forecourt and Olive Trees [created by ElJemVisualEnhancer]
│       ├── Natural ground surrounding the monument [Plane at (0, -0.18, 0), scale (13, 1, 13)]
│       ├── Stone paving variation 0..3 / Entrance path stone shade 0..3
│       └── Olive trunks / Olive foliage 0..2
├── Player_ElJem [instantiated from Resources/ElJemCharacters/Player_ElJem.prefab at destination 0 ("Arena")]
│   ├── Player_Modern [active]
│   └── Player_Roman [inactive]
├── Third-person camera [Camera, AudioListener, UniversalAdditionalCameraData, ThirdPersonCameraRig]
├── Visual Enhancer [ElJemVisualEnhancer -> child "ElJem Visual Volume"]
├── Gameplay HUD [ElJemGameplayHud -> runtime Canvas]
├── Game Flow [ElJemGameFlow -> child "Game Flow Canvas" + FadeCurtain]
├── EventSystem [created by ElJemGameFlow if missing]
├── ElJemAudioManager [created by ElJemAudioManager.EnsureExists()]
├── ElJem Key Light [Directional Light created if RenderSettings.sun == null]
└── ModArena_* / ModGallery_* / ModUnderground_* [runtime-spawned NPCs]
```

**Confirmed player spawn & anchor data (`Assets/Resources/ElJemModels/ElJem_ExportManifest.json`):**
- `ElJemBootstrap` spawns the player at `activeSite.destinations[0]`, which `ElJemGeometry.ReadDestinations()` maps to `"Arena"` — **not** the entrance (`"Galleries"`).
- Export manifest Blender-metre anchors (`anchorsBlenderMetres`) for `PresentDay_ElJem`:
  - `Arena`: `[6, -5, 0.0]`
  - `Galleries`: `[-16.183, -35.1212, 0.0]`
  - `Underground`: `[-5.33, 1.22, -4.0]`
  - `Stair_Study`: `[117.7, -8, -4.0]`
  - `Vault_Study`: `[120.45, 8, -4.0]`
- Note: Unity FBX import converts Blender Z-up coordinates to Unity Y-up and `ElJemGeometry` rescales if `Explore__Arena` to `ExploreLook__Arena` != 1m, so final Unity world coordinates require Editor/Play inspection.

### B. `Roman_ElJem.unity`

#### From screenshots
- **Confirmed:** No screenshot shows a Unity Hierarchy or Scene view of `Roman_ElJem.unity`.

#### From serialized scene & runtime bootstrap code (Confirmed)
`Assets/Scenes/Roman_ElJem.unity` also serializes only **one root GameObject**:

```text
Roman_ElJem.unity (serialized)
└── El Jem scene loader [Transform (0,0,0), ElJemBootstrap (mode = 0, useCharacterPrototype = true, spawnNpcCrowds = true)]
```

At runtime (`mode = 0`), `ElJemBootstrap.Awake()` instantiates `Roman_ElJem` only (`present = null`), calls `Prepare()`, and builds the same runtime manager/player/camera/HUD/visual-enhancer roots.

**Export manifest data (`ElJem_ExportManifest.json`) for `Roman_ElJem`:**
- 2,476 source objects; 1,408,348 exported triangles across `Exterior` (2,304), `Underground` (65), `Stairs` (59), `Galleries` (38), `Cavea` (8), `Arena` (2).
- `anchorsBlenderMetres`:
  - `Arena`: `[8, -8, 0.0]`
  - `Galleries`: `[43, 1, 0.0]`
  - `Underground`: `[-9, 0.15, -4.0]`

### C. Other scenes discovered in `Assets/Scenes/` (Confirmed)
- `Historical_Comparison.unity`: Serializes `El Jem scene loader` with `mode: 2` (both eras, opening in present day). Listed first in `ProjectSettings/EditorBuildSettings.asset`.
- `ElJem_Main.unity`: Separate older/non-bootstrap scene containing serialized `ElJem_Systems`, `Main Camera`, `Directional Light`, `ElJem_Ground`, `ModernNPCRoot`, `RomanNPCRoot`, and `ArtifactsRoot` (`Artifact_RomanCoin`, `Artifact_ClaySeal`, `Artifact_MosaicFragment`).
- `CharacterTestingEnvironment.unity`: Character showcase/test scene with Sections 1–8 (`Section_1_MainCharacter_Comparison` through `Section_8_Background_Walking_NPCs`).
- `ElJem_AnimTest.unity`, `SampleScene.unity`: Additional test/template scenes.

**Build Settings (`ProjectSettings/EditorBuildSettings.asset`, Confirmed):**
1. `Assets/Scenes/Historical_Comparison.unity` (enabled: 1)
2. `Assets/Scenes/Roman_ElJem.unity` (enabled: 1)
3. `Assets/Scenes/PresentDay_ElJem.unity` (enabled: 1)

*(Note: `docs/INTEGRATION.md` is outdated and states only `SampleScene` is enabled.)*

---

## 3. Existing players, cameras, NPCs, environment, lighting, and managers

### Players & locomotion (Confirmed)
- `Assets/Prefabs/Characters/Player_ElJem.prefab` (duplicated in `Assets/Resources/ElJemCharacters/Player_ElJem.prefab`): Has `CharacterController` (`height = 1.8`, `radius = 0.3`), `PlayerAppearanceController` (wired to `Player_Modern` and `Player_Roman` child rigs/avatars, initial `activePeriod = 0` = `Modern2026`), and `ThirdPersonCharacterController` (`walkSpeed = 2.2`, `runSpeed = 5.2`, `crouchSpeed = 1`).
- Runtime additions by `ElJemBootstrap` / `ElJemGameFlow`: `PlayerInteractionController`, `ElJemCombatant`, `ElJemHitFeedback`, `ElJemPlayerCombat` (attaches procedural primitive `Player_Gladius` to RightHand bone).

### Cameras (Confirmed)
- Neither `PresentDay_ElJem.unity` nor `Roman_ElJem.unity` serializes a Camera.
- `ElJemBootstrap` creates `"Third-person camera"` (`MainCamera` tag, `Camera`, `AudioListener`, `UniversalAdditionalCameraData` with `renderPostProcessing = true`, `ThirdPersonCameraRig`).

### Environment & Lighting (Confirmed)
- Models: `Assets/Resources/ElJemModels/PresentDay_ElJem.fbx` (46,524 tris) and `Roman_ElJem.fbx` (1,408,348 tris), loaded via `ElJemGeometry.Build()`.
- Materials/Shaders: `ElJem_Palette.mat` + photographic projection textures under `Assets/Resources/ElJemMaterials/` (`PresentDay_ArenaSandPhotoTile.jpg`, `PresentDay_Galleries_2024.jpg`, `PresentDay_Hypogeum_2016.jpg`, `PresentDay_Vomitorium_2024.jpg`, etc.).
- Neither `PresentDay_ElJem.unity` nor `Roman_ElJem.unity` serializes any `Light` or `Volume`. `ElJemBootstrap` configures linear fog; `ElJemVisualEnhancer` creates `"ElJem Key Light"` (Directional) if `RenderSettings.sun == null`, sets trilight ambient, creates a global URP `Volume` (`Bloom`, `Vignette`, `ColorAdjustments`, `WhiteBalance`, `Tonemapping` — all active only in Roman mode `!presentDay`), and builds procedural forecourt plane, paving stones, olive trees, and scrub.

### Modern & Roman Character Inventory (Confirmed)
- **Modern NPCs (`Assets/Prefabs/Characters/NPCs/Modern/` & `Assets/Resources/ElJemCharacters/`):**
  - `NPC_Mod_LocalGuide`
  - `NPC_Mod_FemaleArchaeologist`
  - `NPC_Mod_MaleArchaeologist`
  - `NPC_Mod_MuseumResearcher`
  - `NPC_Mod_Visitor_Female`
  - `NPC_Mod_Visitor_Male`
- **Roman NPCs (`Assets/Prefabs/Characters/NPCs/Roman/` & `Assets/Resources/ElJemCharacters/`):**
  - `NPC_Rom_AmphitheatreWorker`, `NPC_Rom_Craftsman`, `NPC_Rom_ElderCitizen`, `NPC_Rom_FemaleCitizen_1`, `NPC_Rom_FemaleCitizen_2`, `NPC_Rom_MaleCitizen`, `NPC_Rom_Merchant`, `NPC_Rom_PorterWorker`.
- **Chapter Characters (`Assets/Characters/Chapter01`–`Chapter06`, subset copied to `Assets/Resources/ElJemCharacters/`):**
  - Gladiators (Chapter 02): `CH2_GLAD_MURMILLO`, `CH2_GLAD_RETIARIUS`, `CH2_GLAD_THRAEX` (+ `GladiatorHelmetToggle`).
  - Arena crowd/staff (Chapter 02): `CH2_CROWD_01`..`10`, `CH2_SPECTATOR`, `CH2_SPEC_ELDER`, `CH2_SPEC_F1`, `CH2_SPEC_M2`, `CH2_ORDINARY_SPEC`, `CH2_ATTENDANT`, `CH2_OFFICIAL`, `CH2_USHER`, `CH2_VENDOR`, `CH2_WATER_CARRIER`, `CH2_GAIUS`.
  - Underground workers (Chapter 03): `CH3_FELIX`, `CH3_WORKER_CRATE`, `CH3_WORKER_MECH`, `CH3_WORKER_SERV`, `CH3_WORKER_PASSAGE`.
  - Market / Residents / Civic / Returning (Chapters 01, 04, 05, 06): Lucius, Marcus, Aurelia, Diodorus, elders, vendors, etc.

### Dialogue, Artifacts, Combat, and Managers (Confirmed)
- **Dialogue & Interaction:** `NPCInteractable`, `NPCBehaviorController`, `CircularNPCWalker`, `NPCMovementManager`, `PlayerInteractionController` (`E` = `IInteractable`, `T` = prototype talk), `DialogueUIController`, `DialogueData`, `CharacterIdentityData`, `ArchaeologicalArtifactInteractable`.
- **Historical Objects (`Assets/Data/HistoricalObjects/`):** `Artifact_ClaySeal.asset`, `Artifact_MosaicFragment.asset`, `Artifact_RomanCoin.asset`.
- **Timeline / Flashback Manager:** `HistoricalTimelineManager` + `TimelineTransitionUI` + `TimelineObjectToggle` (supports saving modern transform, fade out/in, optional additive scene load, spawn point lookup, `suggestedSceneDuration` auto-return, and `OnFlashbackStarted`/`OnFlashbackEnded`).
- **Combat & Flow:** `ElJemGameFlow`, `ElJemGameplayHud`, `ElJemAudioManager`, `ElJemCombatant`, `ElJemPlayerCombat`, `ElJemEnemyAi`, `ElJemEnemyHealthBar`, `ElJemHitFeedback`.

---

## 4. Missing elements, broken references, and architectural conflicts

### Confirmed script/asset defects in project files
1. **Missing `ElJemCharacterCatalog.asset` in `Assets/Resources/`:**
   - `ElJemBootstrap` loads `Resources.Load<ElJemCharacterCatalog>("ElJemCharacterCatalog")`, which returns `null` because the asset does not exist anywhere in `Assets/`.
   - `Assets/Editor/ElJemUrpAndSetup.cs` has `PopulateCharacterResources()` to create it, so that menu item has not been run (or its output is missing).
   - Consequence: `ElJemGameFlow.PopulateActiveSiteCast()` receives `catalog == null`, skips `romanArenaCastPrefabs` and `undergroundWorkerPrefabs` entirely, and falls back to spawning only 2 modern NPCs or 2 Roman NPCs.
2. **Broken `m_Script` GUIDs & mismatched fields in `Assets/Data/`:**
   - All 4 `Assets/Data/Dialogue/*.asset` (`DLG_ARCHAEOLOGIST_M_01`, `DLG_LOCALGUIDE_01`, `DLG_ROM_CRAFTSMAN_01`, `DLG_ROM_MERCHANT_01`), all 3 `Assets/Data/HistoricalObjects/*.asset` (`Artifact_ClaySeal`, `Artifact_MosaicFragment`, `Artifact_RomanCoin`), and 6 character assets (`NPC_FemaleArchaeologist_Data`, `NPC_LocalGuide_Data`, `NPC_MaleArchaeologist_Data`, `NPC_MuseumResearcher_Data`, `NPC_RomCraftsman_Data`, `NPC_RomMerchant_Data`) serialize `m_Script: {fileID: 11500000, guid: 0000000000000000e000000000000000, type: 0}`.
   - Those assets also use old field names (`artifactId`/`displayTitle`/`historicalDate`/`description` instead of `HistoricalObjectData`'s `objectId`/`objectTitle`/`dateEstimate`/`archaeologicalDescription`; `speakerOverride`/`npcAnimTrigger` instead of `DialogueData`'s `speakerNameOverride`/`npcAnimationTrigger`).
3. **Unwired NPC prefabs:**
   - Across all 14 prefabs in `Assets/Prefabs/Characters/NPCs/`, `NPCInteractable.dialogue` is `{fileID: 0}`, and 10 of 14 also have `identity: {fileID: 0}` (only `NPC_Mod_Visitor_Female/Male` and `NPC_Rom_FemaleCitizen_1/2` have `identity` wired). Therefore `E`-key `NPCInteractable.CanInteract()` currently returns `false` for all of them.
4. **Stale animation paths in `Assets/Editor/ElJemUrpAndSetup.cs`:**
   - `SetupCombatAnimators()` looks for `Assets/Characters/Shared/Animations/Sword_slash.fbx` (etc.), whereas the actual files are under `Assets/Characters/Shared/Animations/KinemIQ/FBX/`.
5. **Two-scene boundary vs. runtime site coexistence:**
   - `PresentDay_ElJem.unity` (`mode = 1`) instantiates **both** `Roman_ElJem` and `PresentDay_ElJem` prefabs into the single loaded scene and toggles them in-place via `ElJemGameFlow` (`F9` or "Roman Flashback Fight").
   - Meanwhile, `HistoricalTimelineManager` supports additive scene loading (`additiveFlashbackSceneName`), saving/restoring the player's modern cavea transform, and auto-ending after `suggestedSceneDuration`, **but it is not instantiated or wired in `PresentDay_ElJem.unity` or `ElJemBootstrap`**.
   - Additionally, `ElJemGameFlow` starts on a combat-centric Title menu (`Enter`/`Space` launches `ArenaCombat` immediately in Roman mode) rather than starting directly at the present-day entrance for exploration.
6. **Missing target gameplay & content elements:**
   - **No lion asset or AI:** Project-wide search for `lion|cat|animal|beast` returned zero assets. `ElJemEnemyAi` only handles humanoid `GladiatorArchetype` (`Thraex`, `Retiarius`, `Murmillo`) in a 3-wave arena battle.
   - **No present-day cavea elder storyteller NPC & dialogue:** `NPC_Rom_ElderCitizen` and `CH2_SPEC_ELDER` are Roman-era assets; no modern older male cavea storyteller prefab/identity/dialogue exists.
   - **No entrance spawn point or cavea-to-arena guided walk:** Present-day spawns at destination 0 (`Arena`), not the entrance, and no artifact triggers or 8–15s non-playable Roman spectacle flashback exist in `PresentDay_ElJem.unity`.
   - **No Roman guards prefab:** Roman cast includes citizens, workers, staff, spectators, and gladiators, but no dedicated Roman guard character prefab was identified.
   - **`ElJemBootstrap.spawnNpcCrowds` is unused** (`ElJemGameFlow.PopulateActiveSiteCast()` runs unconditionally).

---

## 5. Questions requiring live Unity Editor inspection

1. Which scene (`PresentDay_ElJem.unity`, `ElJem_Main.unity`, or another) is depicted in `images/present day model.png`, and what is the selected object outlined in orange?
2. At runtime in `PresentDay_ElJem.unity` and `Roman_ElJem.unity`, do all FBX meshes, colliders, and stairs/ramps allow continuous walking from the entrance up to the cavea and down to the arena floor without gaps or blocked steps?
3. Do `Player_AnimatorController` and `NPC_AnimatorController` already have the `Attack`/`Block`/`Dodge`/`Hit`/`Die`/`Revive` states baked in, or did `ElJemUrpAndSetup.SetupCombatAnimators()` skip them due to the wrong `KinemIQ/FBX` path?
4. Does any lighting or post-processing issue (e.g., `ElJemGeometry` disabling `shadowCastingMode` and `receiveShadows` on architecture renderers) affect visual readability in the Editor Game view?
5. Are the `Explore__Galleries` / `Explore__Arena` / `Explore__Underground` markers in `PresentDay_ElJem.fbx` and `Roman_ElJem.fbx` aligned with the desired entrance spawn, cavea storyteller spot, and arena combat center?

---

## 6. Unity MCP connectivity

- **Confirmed:** Checked `mcpforunity://instances` -> `{"success": true, "transport": "http", "instance_count": 0, "instances": []}`.
- **Confirmed:** Checked `mcpforunity://editor/state` -> `"Unity session not available; please retry" (reason: "no_unity_session")`.
- **Conclusion:** Unity MCP is **not connected** to any running Unity Editor instance. Live scene hierarchies, runtime GameObjects, Inspector component values, and live Scene/Game views could **not** be inspected. No live Unity modifications were attempted.

---

## 7. Recommended implementation sequence

1. **Connect Unity Editor & verify geometry/navigation:** Open `PresentDay_ElJem.unity` and `Roman_ElJem.unity` in Unity `6000.6.0f1` with MCP active; run `El Jem/Validate imported models and walk destinations` and walk-test the actual path from the monument entrance to the cavea and from the cavea down to the arena floor.
2. **Repair broken ScriptableObjects & catalog:** Fix the missing `m_Script` GUIDs and renamed fields on `Assets/Data/HistoricalObjects/*.asset`, `Assets/Data/Dialogue/*.asset`, and `Assets/Data/Characters/*_Data.asset`, fix the animation FBX path in `ElJemUrpAndSetup.cs` (`KinemIQ/FBX/`), and generate `Assets/Resources/ElJemCharacterCatalog.asset`.
3. **Establish clean two-scene separation:** Decide whether `PresentDay_ElJem.unity` transitions to `Roman_ElJem.unity` via `SceneManager.LoadScene` / additive loading (keeping the two scenes genuinely separate at runtime) rather than `ElJemBootstrap` loading both site prefabs simultaneously.
4. **Implement Present-Day exploration (`PresentDay_ElJem.unity`):**
   - Spawn player at the monument entrance (instead of `Arena` index 0) and start directly in exploration mode without the combat-first title screen.
   - Place modern NPCs (archaeologists, guide, visitors) and interactive `ArchaeologicalArtifactInteractable` objects using the repaired `HistoricalObjectData` assets.
   - Create and place the older male modern NPC in the cavea with wired `CharacterIdentityData` + `DialogueData` explaining the Roman spectacles and triggering the short flashback.
5. **Implement the 8–15s non-playable Roman flashback (`Roman_ElJem.unity`):**
   - Save the player's cavea transform, fade/transition into `Roman_ElJem.unity` (or a flashback mode of it) with gameplay input locked, a scripted 8–15s cinematic camera/spectator/gladiator showcase, and automatic fade back to the exact cavea position in `PresentDay_ElJem.unity`.
6. **Implement the Cavea-to-Arena walk & Gladiator-vs-Lion mission (`Roman_ElJem.unity`):**
   - After returning to the cavea, give the player an objective to physically walk down from the cavea to the arena floor in `PresentDay_ElJem.unity`, then trigger the transition to `Roman_ElJem.unity` as a gladiator.
   - Source/import a rigged & animated Lion asset, create `ElJemLionAi` (or adapt `ElJemEnemyAi` + `ElJemCombatant` for quadruped lunge/bite/roar/stagger behaviors), populate Roman citizens/guards/spectators in the cavea, and wire win/loss flow.
