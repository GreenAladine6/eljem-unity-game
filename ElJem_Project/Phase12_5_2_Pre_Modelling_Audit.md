# Phase 12.5.2 — Pre-modelling audit

**Audit date:** 2026-11-13  
**Verified baseline:** `C:\Users\doura\Documents\ElJem_Project\ElJem_Phase12_4_First_Physical_Sector.blend`  
**Baseline SHA-256:** `7AFB48AF23BB6A68C18739FA593E86962DE831AF57001F77C8D3B466A144E876`  
**Baseline size / modified:** 615,965 bytes / 2026-11-13 11:15:57 (Africa/Tunis)  
**Open verification:** successfully loaded in Blender 5.2.3 LTS. This is the named Phase 12.4 file; no older checkpoint was substituted.

## Preservation and scene inventory

- Before this phase: 887 objects (834 meshes) and 86 collections. Metric units, scale length 1.0; object origin remains the project origin. Existing collections numbered 00–28 and the pre-existing 30 dual-state root were present.
- Existing collection/object memberships were left in place. No existing mesh datablocks were edited or deleted. New state objects in the deliverable are linked-data copies; the source meshes remain shared and unchanged.
- The source file hash matched before and after all work. The recovered source checkpoint was not overwritten.
- The project had a non-centre 3D cursor. The output copy resets only the cursor to (0,0,0); no model geometry or world origin was translated.
- The active camera was `Cam_P12_3_07_CorrProto`; it is a prototype camera and does not constitute a verified full-monument view.

## Existing geometry assessment

| Existing group / objects | Verified condition | Audit assessment |
|---|---|---|
| Shared ellipse references | `Exterior_Ellipse` 147.90 × 122.20 m; `Arena_Ellipse` 64 × 39 m; centred at origin | Useful analytic footprints. Wire boundaries only; they are not a survey registration or fabric model. |
| `03_ARCADE_BAYS` (61 direct objects) | Bay 1–12 component names; parts are co-located at origin, not positioned around the amphitheatre | Unplaced repeated bay experiment; not a 64-bay installed facade. |
| `P12_1_2_CORRECTED_MASTER` (15) | One three-level-plus-attic component family; components at origin | Geometric prototype. “Corrected” is a project label, not archaeological verification. |
| `P12_1_3_CORRECTED_PROTOTYPE` (15) | Three arcade levels and attic parts; objects at origin | Reusable source meshes for a project-sector hypothesis, but dimensions/profiles remain unverified. |
| `P12_1_3_METHOD_C_PLACED_NORTH` (15) | One component family placed around (-3.319, 60.977, 0), rotated about 2.13°; extents about 6.64 m wide and up to ~36 m high | This is the only existing placed, three-level facade sector located during the audit. Its “North” label is a project-side label only; axis azimuth and travée mapping are unverified. |
| `P11B_01_PRIMARY_ARCHITECTURE` (16) | Three continuous facade annular bands (15.6, 10.9, 9.7 m object heights), inner rings, arena, 64 radial-wall mesh | Overall blockout only. The facade rings are continuous shells without arcade openings; cavea/vault bands are simplified envelopes. The count 64 does not validate equal spacing or individual walls. |
| `P11B_02_ESTIMATED_FOURTH_ATTIC` (1) | Continuous fourth-level ring, 4.3 m object height | Explicit attic hypothesis; not evidence for a fourth arcade. |
| `P11B_03_CONJECTURAL_VELARIUM_RIGGING` (1) | 64-mast-style mesh proxy | Conjectural; no evidence basis adequate for a fixed historical reconstruction. |
| `P11B_04_ESTIMATED_INTERNAL_STRUCTURE` (5) | Radial, vault and upper-floor ring envelopes | Estimated blockout, not a measured structural solution. |
| `P11B_05_HYPOGEUM_FULL` (53), plus `17_PHASE9_HYPOGEUM_SUBSTRUCTURES` | Schematic galleries, floors, walls, arches, cells, shafts, hatches and stairs | A useful study model, but layouts and access details are not registered to excavated drawings. Hoist/shaft details must remain hypotheses. |
| Eight `22_PHASE11A_CIRCUMFERENTIAL_TEST` modules | 27 objects per module, most base meshes are cuboids; positions are test origins | Standalone prototypes, not an integrated ring. |
| Historical references | 12 reference empties and several text/status datablocks | Source labels/links exist; they are not the underlying survey drawings or registered photographs. |

### Mesh and presentation checks

The placed P12.1.3 facade objects have no modifiers. The piers, voussoirs and entablatures inspected are closed manifold meshes; the engaged-column meshes each have 8 boundary/non-manifold edges, so their caps and joins require repair. Each component carries two material slots but has not been visually matched to fabric. No complete facade continuity, column/entablature fit, stair connectivity, cavea intersections, or hypogeum-to-arena interface can be certified from this baseline. Several major groups are prototypes sharing the world origin or overlapping as alternative experiments; they should not all be shown simultaneously.

## Before-to-after record

No Phase 12.4 geometry was moved or edited. The output adds 91 linked object copies and 10 classification/reference collections (object total 978; collection total 96). The original 887 objects and their source mesh data remain present. The independent checkpoint backup is a byte-for-byte copy of the saved output.
