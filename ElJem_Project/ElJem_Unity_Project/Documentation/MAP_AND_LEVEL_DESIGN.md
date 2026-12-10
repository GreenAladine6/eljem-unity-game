# Map and Level Design

## Existing spatial foundation

Use the Roman and present-day El Jem model exports already supplied in the Unity archive. The Roman model has arena, cavea, exterior, stair, gallery, and underground groups; the present-day model shows surviving fabric and separate stair/vault study pieces. Current exploration anchors provide arena, galleries, and underground viewpoints. Do not create substitute amphitheatre geometry or imply that uncertain study pieces have verified connections.

## Player route

1. **Exterior / entrance:** establish the scale and orientation of the monument. Place the first architecture discovery on the visitor route.
2. **Ground-floor galleries:** lead through an existing modeled passage. Place the stands discovery where the cavea can be viewed.
3. **Central arena:** use the existing arena anchor as the route's visual destination. Place the gladiatorial equipment discovery on the approach and the central arena trigger at the arena floor.
4. **Underground galleries:** provide a short narrated side branch with a clear return path; no combat mission occurs here.
5. **Upper spectator levels:** use existing accessible geometry if the export and walk-collision check confirm safe routes. Otherwise present the stands discovery from the arena/gallery viewpoint; do not promise unverified traversal.

The current export's destination buttons are teleport-assisted development navigation. Replace them with connected walking routes only after collision and headroom inspection in the Editor. Keep a recover/reset point at every destination during development.

## Present-day dressing

Use a restrained archaeological-site palette: conservation signage, unobtrusive visitor wayfinding, a few research tools near an explicitly active work area, and the existing archaeologist/guide/visitor characters from `main`. Keep all equipment outside protected fabric and avoid invented reconstructions presented as current site fixtures.

## Roman-period dressing

Use the existing gladiator, Roman spectator, arena attendant, and Roman citizen prefabs from `main`. Keep animated actors near the arena and gate; use fewer moving actors than static/seated spectators. Place guards and attendants near entrances. Add banners, barrier details, or props only from confirmed existing assets or clearly labeled game dressing.

The Roman-period architecture export is already richer than the present-day state. Visual contrast should come from a bounded warm light/grade, crowd arrangement, and state-specific props rather than duplicate structural geometry.

## Combat layout

Use an open, approximately level arena patch with a readable boundary, gladiator spawn, lion gate/spawn, and clear dodge space. Keep stairs, arena edge, and underground openings outside the combat bounds. Validate attack and dodge distances against the actual imported model scale before tuning health or difficulty.

## Performance and navigation checks

- Preserve existing exterior LOD and structural collision grouping.
- Avoid enabling animators on distant crowd prefabs; use the current NPC animator culling where appropriate.
- Do not bake a NavMesh until the arena collision surface is stable. The lion can use direct arena-plane movement if no NavMesh is required.
- Verify slope, headroom, collider gaps, and fall recovery in every planned route before adding mission gating.
