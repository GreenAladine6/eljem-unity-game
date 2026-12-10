# Phase 12.5.4 — Facade Module Validation Report

**Date:** 2026-11-27 (Africa/Tunis)  
**Source:** `ElJem_Phase12_5_3B_Facade_Prototype.blend`  
**Output:** `ElJem_Phase12_5_4_Facade_Module_Validated.blend`  
**Backup:** `ElJem_Phase12_5_4_Backup.blend`  
**Blender:** 5.2.3 LTS  
**Status:** Passed as an editable geometric prototype for controlled testing. This is not an archaeological validation or authorization for a full 64-bay array.

## Source and preservation

The source checkpoint was opened and inspected without saving changes to it. The original standard-bay root and its 36 meshes remain in the source branch. The original `NORTH_FACADE_SECTOR` is also retained. The new module is a distinct editable copy under `30_DUAL_STATE_RECONSTRUCTION / 30_03_ROMAN_PERIOD / FACADE_MODULES / ELJEM_STANDARD_NONAXIAL_BAY_ESTIMATED / MODULE_LEVEL_L1|L2|L3`. The adjacent-bay arrangement is retained in the isolated `ADJACENT_BAY_COMPATIBILITY_TEST` collection and is hidden in the saved viewport and render state.

| File | Size | SHA-256 |
|---|---:|---|
| Phase 12.5.3B source | 696,171 bytes | `A2CB9DA8F7D34142D95C21E7ADDB98E5B294B354AD39F42DA44F03B738198CEC` |
| Phase 12.5.4 output | 743,194 bytes | `66F0EF2DB3A88605CA336924F55DCD3BFB45B4DD58B8536517608369003F6D82` |
| Phase 12.5.4 backup | 743,194 bytes | `66F0EF2DB3A88605CA336924F55DCD3BFB45B4DD58B8536517608369003F6D82` |

The source hash is unchanged from pre-operation verification. Output and backup hashes match byte-for-byte. The output was reopened in Blender for verification.

## Scene inventory and module dimensions

| Measure | Phase 12.5.3B source | Phase 12.5.4 output |
|---|---:|---:|
| Objects | 1,025 | 1,136 |
| Mesh objects | 961 | 1,069 |
| Collections | 104 | 112 |
| Mesh vertices counted per object instance | 57,162 | 68,736 |
| Mesh faces counted per object instance | 47,351 | 57,323 |
| Dedicated prototype meshes | 36 original | 36 new independent module meshes |
| Adjacent compatibility objects | 0 | 72 mesh instances + 2 root empties |

The additional 111 objects comprise one module root and 36 independent module meshes, plus two test roots and 72 test mesh objects. The test meshes link to the independent module mesh data; they do not create another 72 unique mesh datablocks. Temporary render cameras and lights were removed before saving. Metric units and scale length 1.0 remain active; the world origin is unchanged.

The independent module root remains at `(26.681, 60.977, 0)` with Z rotation `0.037 rad` (2.119941°). Its bounds are approximately `6.862 × 2.450 × 33.000 m`. This placement is a project review offset and is not a verified archaeological registration. A 36-row evaluated dimension schedule is in [`Phase12_5_4_Component_Dimensions.csv`](Phase12_5_4_Component_Dimensions.csv). Width and depth there are world-axis-aligned evaluated bounds, not intrinsic dimensions in a local architectural datum.

## Geometry validation

The 36 new module meshes were checked in evaluated form, including their bevel and Boolean modifiers. All 36 returned zero boundary/non-manifold edges, zero loose vertices, and zero degenerate faces. The evaluated L1, L2, and L3 spandrel cuts each returned nonempty closed meshes with zero boundary/non-manifold edges and zero loose vertices. The cuts remain non-destructive Boolean modifiers named `ARCH_EXTRADOS_SEAT_DIFFERENCE_EDITABLE`, each using the matching tier's arch as its operand. The source meshes/modifiers were not destructively applied.

The paired pier/coursing, 17-piece radial voussoir arch, spandrel backing, cornice, engaged shaft, two-piece capital profiles, and bases remain separate editable objects. There are 12 meshes per level. Vertical datum alignment and the three-level arrangement are preserved. Interior reveal depth and through-opening geometry are present. No fourth arcade or attic model was added; the attic hypothesis remains separate from this standard module.

### Contacts and intersections

The source-bay pairwise evaluated-geometry check had 59 broad-phase AABB candidates and 21 positive-volume overlap results. These comprised three arch-to-spandrel backing overlaps and 18 designed support penetrations between pier masses and capitals/engaged columns (six abacus-to-pier, six echinus-to-pier, and six shaft-to-pier contacts). This is why a raw intersection is not automatically classified as a defect. In the independent module copy, matching editable Boolean cuts remove the three arch/spandrel backing overlaps. The remaining 18 support penetrations are classified **ACCEPTABLE_OVERLAP** because the capitals and engaged shafts intentionally seat into supporting piers. No independent module intersections were found that were classified **UNINTENDED_INTERSECTION**.

For the radial two-module test, 28 broad-phase candidates were examined; no positive-volume Boolean intersections were found across the tested neighboring interfaces after the estimated pier-footing trim. The test leaves an approximately 20 mm mortar joint between neighboring pier-footing ends. Continuous arch/spandrel/cornice boundary samples align to less than 0.004 mm numerically under the selected curvature transform. These are project-geometry checks, not stone-by-stone archaeological tolerances. The Boolean tests do not prove structural adequacy or historical correctness.

The six upper-tier pier-footing blocks were narrowed to a 1.20 m span in the derived module copy after the first compatibility run identified two upper-tier overlaps. This is an interface adjustment made for a radial module test; it remains **ESTIMATED** and must be reviewed against original drawings before use on the monument. Column base upper blocks were raised 10 mm in the module copy to eliminate a self-overlap and produce face contact. Neither change was made to the Phase 12.5.3B source meshes.

## Radial compatibility test

The derived module uses a cylindrical coordinate warp around an assumed project radius `R = 61.10 m` with the local mapping `theta = x/R`, `rho = R+y`, `X = rho sin(theta)`, `Y = rho cos(theta)-R`; Z is unchanged. The radius is an analytic project ellipse assumption taken from the prior project representation, not a registered Golvin survey measurement. The module width/core chord used for the adjacent placement is `W = 6.64 m`; the angular step is `W/R = 0.1086743044 rad = 6.226578985°`.

| Test root | Translation (m) | Z rotation |
|---|---|---:|
| BAY A | `(0, 61.100, 0)` | `0°` |
| BAY B | `(6.626938, 60.739556, 0)` | `-6.226578985°` |

The chord spacing is approximately 6.636733 m. The compatibility test collection is intentionally retained, isolated, and hidden by default. The test models two instances only; there is no 64-bay repetition. No axial entrance-specific module is represented, and the two principal entrances must not be treated as ordinary bays.

## Evidence classification and archaeological limits

All 36 module meshes remain classified `ESTIMATED`. Their object properties record a rationale, dimension basis, and project references. No dimensional value was upgraded because it passed geometry checks. The three-level arrangement is supported as a broad monument description, but this prototype's bay width, piers, arch radii, voussoir count/profile, cornice, columns, capitals, courses, and level-to-feature pairing are not established as measured El Jem values.

The selected project datum pairings (10.20/14.00 m, 20.00/23.50 m, 30.00/33.00 m as provisional springline/upper datum pairs) remain working assumptions. Slim's listed survey levels are plan levels; the available secondary account does not by itself establish that each is a facade floor, springline, or cornice. The original survey plates and a verified travée registration key remain necessary. The radius/ellipse orientation is not survey-registered. CyArk qualitative imagery is not metric evidence. The module is specifically a standard non-axial estimate, not the wider main-axis entrance condition.

## Visual review files

Eight saved PNG views are in [`Phase12_5_4_Views`](Phase12_5_4_Views/):

1. [Front orthographic](Phase12_5_4_Views/01_Front_Orthographic.png)
2. [Three-quarter](Phase12_5_4_Views/02_Three_Quarter.png)
3. [Side](Phase12_5_4_Views/03_Side.png)
4. [Interior](Phase12_5_4_Views/04_Interior_View.png)
5. [Top](Phase12_5_4_Views/05_Top.png)
6. [Arch-to-pier close-up](Phase12_5_4_Views/06_Arch_Pier_Closeup.png)
7. [Cornice junction](Phase12_5_4_Views/07_Cornice_Junction.png)
8. [Two-module compatibility test](Phase12_5_4_Views/08_Adjacent_Bay_Compatibility_Test.png)

The renders show the current estimate geometry with a simple validation lighting setup. They are for visual inspection of composition and adjacency, not documentary evidence of historic surface or dimensions.

## Remaining defects and next operations

- The 20 mm neighboring-pier mortar joint, upper footing trim, 10 mm column-base adjustment, circular warp, radius, and bay pitch are all unverified estimates.
- The module's architectural level datums, exact bay width, arch/entablature profiles, order, shaft geometry, and material layout still require original measured sheets or reliable field documentation.
- The evidence does not yet establish the relation between model bay numbers, survey travée numbers, radial-wall axes, or the two principal entrance assemblies.
- Pairwise results are limited to the modeled module and two adjacent copies. Test contact classifications and curved seam tolerances should be reviewed with the recovered drawing registration when available.
- Do not array this module around all 64 positions yet. Next, obtain/scan the original Golvin/INAA plans, elevations, sections and condition dossier; verify printed scale and control points; register a small surveyed facade sector; then re-evaluate the entrance and ordinary-bay variants and their interfaces.

**Disposition:** the module is technically reusable for another controlled sector test, but not archaeologically validated for full circumferential replication.
