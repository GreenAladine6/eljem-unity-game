# Phase 12.5.6 — Full Façade Assembly

The Blender 5.2.3 checkpoint contains 64 bays and 192 arch openings across three arcade levels. The first quarter remains in `SECTOR_01`. The other 48 bays reuse its geometry through symmetries of the project ellipse, with a uniform centre-to-centre arc pitch of 6.644264 m. Their geometry is classified `ESTIMATED`.

## Validation after reopening

| Check | Result |
| --- | --- |
| New meshes | 1,152 unique meshes and 1,728 evaluated mesh objects passed closure, manifold topology, winding and loose/degenerate geometry checks. |
| Arch openings | All 192 passed through-thickness obstruction checks. Across the façade, 8,064 opening rays cleared and 768 masonry control rays hit. |
| Spandrel and cornice joints | Compared corresponding profile vertices for 384 joints across all three levels. The maximum mismatch was **0.0121 mm**. All bay geometry stayed on its assigned side of the shared radial plane within the 0.05 mm tolerance. |
| Quarter boundaries | Bays 16/17, 32/33, 48/49 and 64/01 had maximum profile mismatches of 0.0007, 0.0009, 0.0011 and 0.0007 mm, respectively. |
| Pier joints | The minimum radial-plane clearance between adjacent evaluated pier masses ranged from 22.99 to 24.93 mm across the assembly. The inherited joint clearance was retained. |
| Ellipse | All 64 bay centres matched their arc-length stations on the **147.90 × 122.20 m** project datum. The spandrel faces span 149.66 × 123.96 m. With the inherited projecting capitals, the full geometry spans 150.54 × 124.85 m in plan and reaches 33.00 m high. |
| Source preservation | The source file SHA-256 remained unchanged. In the reopened checkpoint, fingerprints of the original 16 bays and the 96 previously edited meshes matched the source, including vertex coordinates, topology, transforms, material assignments and arch Boolean references. |

## Entrance placeholders and alignment

`AXIAL_ENTRANCES_UNLOCATED` contains two labelled empty placeholders with unassigned positions and dimensions. All 64 bays use the standard estimated opening. Alignment uses the existing local project axes. Geographic orientation and survey registration are unassigned.

## Files

- [Full façade checkpoint](ElJem_Phase12_5_6_Full_Facade_Assembly.blend)
- [Separate backup](ElJem_Phase12_5_6_Full_Facade_Assembly_Backup.blend) — SHA-256 matches the checkpoint.
- [Exterior view](Phase12_5_6_Exterior_View.png) and [perspective view](Phase12_5_6_Perspective_View.png). Both cameras are also saved in the checkpoint.
- [Preserved source checkpoint](ElJem_Phase12_5_5_Facade_Prototype_Validated.blend)

Checkpoint and backup SHA-256 `925E4B660D9AD9FF8C18FB6AA62B094982003D878730F6F6684BF753B12B59B2`.
Source SHA-256 `8F40D14ECEFCC04C18902DDC0DA8152D4128F9385B6F97CEDB5D790A8F7E34F7`.

