# El Jem Character Prototype

A Unity third-person character prototype for an archaeological documentary game set in El Jem (ancient Thysdrus). It contains a controllable main character, historically themed NPCs, a Modern (2026) / Roman (238 AD) outfit system, and a dialogue/interaction layer.

**Status:** early prototype. A single test scene is used for character and animation testing.

## Features

Status key: **Verified** = exercised in the Unity Editor in Play Mode; **In code** = implemented in the scripts but not yet runtime-verified here.

| Feature | Status | Notes |
|---|---|---|
| Directional movement (arrows or WASD) | Verified | World-relative, normalized diagonals, smooth accel/decel, `CharacterController` collisions |
| Walk / Run (hold `R`) | Verified | 1.75 m/s walk, 4.6 m/s run, matched to the animator blend tree |
| Jump (`J`) | Verified | ~1 m jump height with jump animation |
| Pick-up animation (`P`) | Verified | Locks movement while it plays |
| Talk to the NPC in front (`T`) | In code | Needs a quick manual check in Play Mode (see Troubleshooting) |
| Inspect nearest NPC/artifact (`E`) | In code | |
| Crouch (`Left Ctrl`) | In code | |
| Main-character outfit switch (`C`) | In code | Modern 2026 and Roman variants |
| Modern/Roman period toggle (`F9`) | In code | Timeline manager transition |
| Stop/resume all NPC movement (`O`) | In code | |
| NPC characters | In code | Modern and Roman NPC models, chapter-based groups in the test scene |

## Technology Stack

| Item | Value |
|---|---|
| Unity | **6000.6.4f1** (see `ProjectSettings/ProjectVersion.txt`) |
| Language | C# |
| Render pipeline | Universal Render Pipeline (URP) 17.6.0 |
| Input | Unity Input System 1.19.0 (new Input System only) |
| Other packages | Timeline 6.6.0, uGUI 2.6.0, AI Navigation 2.0.12, Visual Scripting, Test Framework, plus the packages in `Packages/manifest.json` |
| Scripts assembly | `ElJem.Characters` (`Assets/Scripts/ElJem.Characters.asmdef`) |

## Project Structure

```
unity-game/
├── Assets/
│   ├── Characters/
│   │   ├── MainCharacter/      # Player models (Modern, Roman), animations, materials, textures
│   │   ├── NPCs/               # NPC models (Modern, Roman)
│   │   ├── Chapter01 ... 06/   # Chapter-specific NPC groups
│   │   ├── Shared/             # NPC animator, shared animations and materials
│   │   └── SourceParams/       # JSON parameter files for the character generator
│   ├── Data/                   # ScriptableObjects (Characters, Dialogue, HistoricalObjects)
│   ├── Documentation/          # HowToAddNPCs.md
│   ├── Prefabs/                # Characters, Modern, Roman, Props
│   ├── Scenes/                 # CharacterTestingEnvironment, ElJem_Main, ElJem_AnimTest, SampleScene
│   ├── Scripts/                # Characters/{Player,NPC,Interaction,Dialogue,Timeline}
│   ├── Settings/               # URP assets and renderers
│   └── InputSystem_Actions.inputactions
├── Packages/
│   ├── manifest.json
│   └── packages-lock.json
├── ProjectSettings/
├── docs/INTEGRATION.md         # How to merge this into another Unity project
├── .gitignore
├── .gitattributes
└── README.md
```

## Prerequisites

- **Unity Hub** and the **Unity Editor 6000.6.4f1** (install exactly this version).
- **Git** (any recent version).
- No Git LFS is required: the largest file is about 12 MB.
- No platform build modules are needed to run in the Editor.
- Optional: Node.js, only if you want to generate new NPC models with the `ara3d` tool described in `Assets/Documentation/HowToAddNPCs.md`.

## Installation and Setup

### Clone

```bash
git clone YOUR_REPOSITORY_URL
cd YOUR_PROJECT_DIRECTORY
```

### Open the project

1. Open **Unity Hub** and choose **Add > Add project from disk**.
2. Select the cloned folder.
3. Open it with **Unity 6000.6.4f1**.
4. Let Unity regenerate `Library/` and restore the packages from `Packages/manifest.json`. The first import takes several minutes.
5. Wait for asset import and script compilation to finish.
6. Open `Assets/Scenes/CharacterTestingEnvironment.unity`.

Do not copy a `Library/` folder from another computer.

## How to Run

1. Open `Assets/Scenes/CharacterTestingEnvironment.unity`.
2. Press **Play**. Click the Game view so it has focus.
3. Move with the arrow keys; hold `R` to run.
4. Walk up to an NPC and press `T` to talk; press `T` again to end the conversation.
5. Press `C` to switch the main character's outfit.

Note: only `SampleScene` is currently enabled in **File > Build Profiles**, so add the scene you want to build there.

## Controls

| Input | Action |
|---|---|
| Arrow keys (or `W` `A` `S` `D`) | Move (world-relative) |
| `R` + direction | Run |
| `J` | Jump |
| `P` | Pick-up animation |
| `T` | Talk to the NPC in front of the player (toggle) |
| `E` | Inspect nearest interactable |
| `Left Ctrl` | Crouch (toggle) |
| `C` | Switch main-character outfit |
| `F9` | Toggle Modern/Roman period |
| `O` | Stop/resume all NPC movement |

Movement is world-relative by default. The `Use Camera Relative Movement` option on `ThirdPersonCharacterController` switches to camera-relative movement when a `ThirdPersonCameraRig` is assigned to its `Camera Rig` field.

## Rebuilding on Another Computer

1. `git clone YOUR_REPOSITORY_URL`
2. Install Unity **6000.6.4f1** through Unity Hub.
3. Add the folder in Unity Hub and open it with that version.
4. Wait for the Package Manager to restore packages and for `Library/` to regenerate.
5. Open `Assets/Scenes/CharacterTestingEnvironment.unity` and check the Console is free of errors.

## Troubleshooting

| Problem | Fix |
|---|---|
| Packages missing or pink/empty Package Manager | Check network access; use **Window > Package Manager > Refresh**, or delete `Library/PackageCache` and reopen the project. |
| Compilation errors on first open | Confirm the Unity version is exactly 6000.6.4f1. Older/newer versions may not support the APIs used. |
| Pink materials | URP is required. Check **Edit > Project Settings > Graphics** and **Quality** use the URP assets in `Assets/Settings`. |
| Missing references or scripts | Make sure the `.meta` files were cloned (never ignore them) and open the project once to let Unity re-import. |
| Wrong Unity version warning | Open with 6000.6.4f1 from Unity Hub rather than a different installed editor. |
| Keys do nothing in Play Mode | Click the Game view to give it focus (the Input System ignores keyboard input otherwise). |
| `T` does not start a conversation | The Player needs a `PlayerInteractionController`; stand within about 3 m facing an NPC with a collider. |
| First import is slow | Normal: Unity is regenerating `Library/` (about 3 GB on the original machine). |

## Development Workflow

```bash
git checkout -b feature/my-change
# make changes in Unity, save the scene (File > Save)
git status
git add -A
git commit -m "Describe the change"
git push -u origin feature/my-change
```

Then open a Pull Request on GitHub. Commit `.meta` files together with their assets.

## Future Development

Planned, not yet implemented:

- Hook up the `ThirdPersonCameraRig` to the player for camera-relative movement.
- Add scenes to the Build Profiles list.
- Replace deprecated `FindFirstObjectByType` calls (compiler warnings).
