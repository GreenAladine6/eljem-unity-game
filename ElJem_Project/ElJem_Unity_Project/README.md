# El Jem - Echoes of the Colosseum

A Unity documentary exploration game about the Roman amphitheatre at El Jem (ancient Thysdrus), Mahdia, Tunisia.

## Unity version and launch

Open with **Unity 6000.6.4f1**. In Unity Hub, add this folder (`ElJem_Project/ElJem_Unity_Project`) from disk, allow packages and assets to import, open `Assets/Scenes/ElJem_Main.unity`, and press **Play**.

## Gameplay

The existing third-person player explores the present-day and Roman architectural states. Five present-day discoveries provide historical narration; only the central arena discovery starts the playable flashback. The flashback switches the player to the existing Roman appearance, spawns an original low-poly lion model, and runs a three-stage combat mission with attack, dodge, block, health, victory, defeat, and restart.

- Explore: WASD/arrows move, R runs, J jumps, C crouches, E inspects, T talks.
- Arena: WASD is camera-relative; left mouse attacks while the lion recovers, Left Shift dodges, and right mouse blocks.
- Press R during a flashback to return to the present. Press Enter after defeat to restart.

## Project structure

- `Assets/Characters`, `Assets/Prefabs`, `Assets/Data`: selected player, NPC, dialogue, animation, and prefab assets imported from branch `main` with existing GUIDs preserved.
- `Assets/Resources/ElJemModels` and `ElJemPrefabs`: Roman and present-day monument geometry and runtime state prefabs from the model archive.
- `Assets/Resources/ElJemDiscoveries`: five discovery records.
- `Assets/Resources/ElJemLion`: authored lion OBJ and its six project materials.
- `Assets/Scripts`: reused character systems, runtime architecture/discovery bootstrap, and combat systems.
- `Assets/Scenes`: integrated `ElJem_Main` plus the original architecture review scenes.
- `Packages` and `ProjectSettings`: merged runtime dependencies and Unity project configuration.
- `Documentation`: audit, design, architecture, map, historical references, and progress notes.

There are no paid asset dependencies. Narration text is implemented; narration and crowd/combat audio are not available in the inspected source assets. See `Documentation/DEVELOPMENT_PROGRESS.md` for current status and Unity validation limitations.
