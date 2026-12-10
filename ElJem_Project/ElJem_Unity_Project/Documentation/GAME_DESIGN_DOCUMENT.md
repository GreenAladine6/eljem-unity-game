# Game Design Document

## Premise

**El Jem — Echoes of the Colosseum** is a third-person documentary exploration game set at the Amphitheatre of El Jem. The player is a present-day archaeologist learning about the site through five discoveries. The central arena leads into one clearly dramatized playable memory: a gladiator faces a lion in Roman Thysdrus.

Historical narration describes evidence and uncertainty. The combat encounter is a fictional composite for gameplay; it does not claim that this named event happened at El Jem.

## Player experience

1. Arrive at the exterior and learn the monument's scale.
2. Explore surviving galleries and the arena, with short optional discoveries.
3. Examine a gladiatorial object at the central arena.
4. Transition to the Roman-period amphitheatre and play a short defensive combat encounter.
5. Return to the present, close the discovery, and receive a completion summary.

Other discoveries remain narration and inspection. They do not start additional missions.

## Discovery sequence

| Discovery | Purpose | Flashback |
|---|---|---|
| Amphitheatre architecture | Explain the freestanding stone structure and vaulted support | No |
| Spectators' stands | Describe the cavea and capacity estimate | No |
| Underground galleries | Orient the player to the hypogeum and state the limits of reconstruction | No |
| Gladiatorial equipment | Explain the equipment as a broad Roman arena context; avoid claiming a specific object is from El Jem unless proven | No |
| Central arena | Connect the performance space and the underground routes | Yes; this starts the sole mission |

Each discovery uses the existing artifact inspection panel to present a title and historical text. Completion is tracked once per play session. No voice narration was present in the inspected assets.

## Flashback mission

**Objective:** survive, defend, and take openings to defeat the lion.

- Stage 1: “Survive the first attack.” Telegraph a lunge so dodge timing is learnable.
- Stage 2: “Wait for an opening.” The lion recovers after its attack; player attacks are safest in this window.
- Stage 3: “Defeat the lion.” Increase pressure slightly while preserving readable telegraphs and recovery.
- Controls should reuse the main-branch third-person controller and player input conventions where possible. The combat overlay lists the actual bound actions.
- Guard and dodge reduce damage; attacks use brief hit windows and explicit target range/angle checks rather than frame-perfect input.
- Victory triggers available Roman NPC Wave reactions and returns to the archaeologist at the saved modern discovery position. Crowd ambience is not available in the inspected assets. Defeat offers restart with health, enemy state, and objective restored.

The project now contains a project-authored stylized low-poly lion OBJ with six materials and procedural breathing, attack, hit, and defeat motion. This is prototype art rather than a realistic skinned animal.

## Timeline presentation

Keep present and Roman state roots independent. During transition, lock interaction and movement, fade to a warm high-contrast Roman grade, cross-fade ambience, change the active player model/controls, then fade in. On return, reverse this sequence and restore the saved archaeologist transform. Roman NPCs must be children of the Roman state root so they cannot leak into the present.

## UI and accessibility

- Keep interaction prompts short and show the active key.
- Subtitles display all narrated content, including when audio is unavailable.
- Use readable high-contrast panels and allow narration to be closed or skipped.
- Combat feedback must communicate incoming attacks, block/dodge outcomes, health, and objective changes without relying on color alone.
- Avoid forced camera shake and provide a pause/restart path.

## Scope boundary

The first complete release has one playable mission: gladiator versus lion. Architecture, stands, hypogeum, and equipment are discovery stops. Crowd behavior is ambient and bounded; spectators do not become combatants.
