# Phase 12.5.2 — Reconstruction progression report

**Date:** 2026-11-13  
**Input:** `ElJem_Phase12_4_First_Physical_Sector.blend` (verified SHA-256 `7AFB48AF23BB6A68C18739FA593E86962DE831AF57001F77C8D3B466A144E876`)  
**Output:** `ElJem_Phase12_5_2_Reconstruction_Progress.blend`  
**Backup:** `ElJem_Phase12_5_2_Backup.blend`

## Summary

The deliverable turns the previously disconnected facade and internal blockout experiments into a clearly classified, independently switchable **partial Roman-period study branch**. It does **not** complete either historical state. The present-day branch contains no fabricated fabric: it remains empty until the condition evidence is registered to the model. The Roman-period branch contains an estimated three-level facade bay, inherited geometric massing proxies, a schematic hypogeum, and separately switchable attic/velarium hypotheses.

## Evidence basis and limits

- UNESCO’s World Heritage description identifies the monument as a three-level arcaded amphitheatre and notes surviving supporting infrastructure, podium, arena and underground passages. It is a monument overview, not a current fabric map or measured sector survey. [UNESCO World Heritage Centre](https://whc.unesco.org/en/list/38/)
- AMVPPC publishes principal overall and arena dimensions and a structural overview. The model’s 147.90 × 122.20 m outer ellipse and 64 × 39 m arena references match the project values; agreement does not establish that the model’s bay layout or elevations are surveyed. [AMVPPC monument overview](https://www.patrimoinedetunisie.com.tn/en/monuments/the-amphitheatre-of-thysdrus-el-jem/overview/)
- Hédi Slim’s 1988 restoration account reports the 1973–76 Golvin/INAA survey dossier: plans at eight levels (0, 5.50, 10.20, 14, 20, 23.50, 30, 33 m), sections/elevations and condition documentation; its text describes 11 concentric and 64 radial walls and distinct arch types. The original full-resolution measured sheets and numbered quarter plan have not been recovered. The scale notation is only transcribed from searchable PDF text; the section-scale OCR is suspect and no drawing was rescaled. [Slim, 1988, INP PDF](https://www.inp2020.tn/periodiques/AFRICA10.pdf)
- The existing Phase 12.5 archival report records that no source text yet establishes how travée 1–17 relates to the major/minor axes, the increase direction, or the project Bay 1–64 convention. Equal-spacing remains an unverified project hypothesis.
- INP’s 2024 notice confirms current conservation works affecting galleries, amphitheatre, arena, underground areas and drainage; it does not provide georeferenced as-built extents. Therefore modern restoration is not assigned to a modeled sector. [INP restoration notice, 11 December 2024](https://www.inp2020.tn/en/2024/12/11/travaux_restauration_amphitheatre_el-jem/)
- The prior Phase 12.4 source list also records 2025 survey/laser scanning activities publicized by the Parco archeologico del Colosseo, but no registered point cloud/control-point transform was available in the project folder. [Colosseum Archaeological Park, survey collaboration](https://colosseo.it/en/restauri/mosaics-el-jem-italy-tunisia-collaboration/)

## Current collections and state switching

Under `30_DUAL_STATE_RECONSTRUCTION`, the existing shared references and evidence collection are preserved. `30_02_PRESENT_DAY` has `ANCIENT_SURVIVING`, `MISSING_DOCUMENTED`, `ESTIMATED`, and `UNKNOWN` children; they are intentionally empty. `30_03_ROMAN_PERIOD` has `DOCUMENTED`, `INFERRED`, `ESTIMATED`, and `CONJECTURAL` children. The output opens with Roman-period estimates visible and the present-day branch hidden. Toggle the `30_02_PRESENT_DAY` and `30_03_ROMAN_PERIOD` visibility icons in the Outliner. Do not show both as one indistinguishable state.

Original prototype collections were retained with their memberships and geometry. Their visibility is disabled in this output copy to prevent overlapping alternative prototypes from obscuring the curated state; they can be re-enabled. All new state objects are linked-data object copies, with source object, original source collection, classification, and uncertainty notes stored as custom properties.

## Subsystem status

| Subsystem | Before this phase | Phase work / classification | Validation | Status |
|---|---|---|---|---|
| Exterior facade | A 15-object placed project +Y sector and multiple unplaced alternatives; separate 61-object partial bay experiment; full-ring shells | 12 objects from the existing P12.1.3 north-labelled bay copied to `ROMAN_PERIOD/ESTIMATED/NORTH_FACADE_SECTOR`. Three arcade levels only. Attic wall/pilaster/cornice copies are separated in `CONJECTURAL/ATTIC_HYPOTHESIS`. No new arch profiles were generated. | 6.64 m module width and approximately 36 m combined elevation are inherited project dimensions, not new measurements. Components remain aligned at the existing assumed project +Y placement. Visual preview shows broad flat ashlar assemblies and needs detailing/correction before repeated construction. | PARTIALLY COMPLETED |
| Pier/arch/column/entablature interfaces | Existing sample components in same sector, unverified | Preserved through linked copies; source objects were not corrected. | Mesh check: piers, arches and entablatures inspected as manifold; engaged-column meshes have 8 boundary/non-manifold edges each. Interface fit and archaeological profile remain unverified. | PARTIALLY COMPLETED |
| 64-bay facade organization | A 12-bay naming experiment with 61 components co-located; no installed complete ring | No bays were propagated. Existing 64-wall radial count retained only as a labeled estimated proxy; equal angular positions are not accepted as fact. Wider main-axis openings are not implemented in this phase. | No travée/Bay registration; no verified unequal opening positions. | NOT STARTED |
| Present-day surviving facade | No georeferenced condition mesh/map in baseline; a Phase 12.4 sector anchor is only an empty marker | No present-day masonry fabricated. Present-day classification folders are ready but empty. | This prevents unsupported claims about missing sections, damage, surviving original fabric or modern repairs. | BLOCKED |
| Modern restoration | Phase reports cite restoration campaigns and later conservation, but do not register a current sector | Restoration collection preserved, without spatial meshes. Keep intervention history separate from present condition. | INP 2024 notice is not an as-built survey. | NOT STARTED |
| Arena/podium/cavea | Ellipse references and simple annular/raking envelope meshes | 16 linked estimated interior/podium/cavea copies staged; no seats or circulation routes were added. | Arena outline remains centered and 64 × 39 m in its reference geometry; proxy rings are not a measured cavea profile. | PARTIALLY COMPLETED |
| Radial masonry | A 64-radial-wall envelope and internal radial proxy; no survey registration | Two inherited radial/upper-support proxies staged as estimated. | Count is consistent with the published inventory, but positions/profiles and relation to the two main-axis radial walls are unverified. | PARTIALLY COMPLETED |
| Hypogeum/access | 53-object schematic with central galleries, cells, shafts, arches, hatches and steps | 53 linked copies isolated under `ESTIMATED/HYPOGEUM_BLOCKOUT`, independently hidden by default. | No archaeological plan fit was possible; machinery/shaft and circulation details remain assumptions. | PARTIALLY COMPLETED |
| Upper architecture | Third-level proxy plus fourth-level attic and velarium tests | Attic blockout and velarium retained only as hidden, independent conjectural collections. No fourth arcade generated. | Attic interpretation requires drawing review; velarium remains visual hypothesis. | PARTIALLY COMPLETED |

## Geometric validation versus historical validation

**Geometric checks completed:** shared footprint dimensions and origin reviewed; copies preserve source transforms; three arcade levels and fourth-level attic are separated; state branches are separately toggleable; source collections remain in place; mesh-boundary scan identifies open engaged-column edges; known prototype overlaps are suppressed in the output view. No vertex or face coordinates were edited. Newly staged layers can overlap when several are enabled together; no complete intersection or normal validation has been performed. Keep the independently estimated proxies hidden unless reviewing them individually.

**Not validated:** archaeological accuracy of elevations and profiles, individual bay spacing, geographic azimuth, travée mapping, present-day fabric condition, modern restoration location, cavea-seat counts, vault-to-radial-wall connections, stair connectivity, or excavated hypogeum fit. Geometric consistency is not proof of historical accuracy.

## Checkpoint verification

- Baseline hash before and after: unchanged (`7AFB48AF…A144E876`).
- Output: 978 objects, 96 collections; 91 linked object copies and 10 additional collections relative to the baseline.
- Output file size: 665,409 bytes.
- Backup created as a separate 672,008-byte copy of the saved output checkpoint.
- Both output and backup preserve the scene’s metric unit scale. Reopen verification completed after save: the output reopened successfully with 978 objects, 925 meshes, 96 collections, metric units at scale 1.0, Roman branch visible, present-day branch hidden, and the 12-object facade sector accessible.

## Missing information

1. Full-resolution Golvin/INAA ground plan and all seven additional level plans.
2. Legible travée-numbering key and axis/orientation data for the surveyed quarter.
3. Measured facade elevations/sections and scale verification from the original sheet, not OCR.
4. Current, dated, sector-specific photos or a registered point cloud with control coordinates.
5. A current conservation map separating ancient fabric, repaired masonry, reconstruction and visitor access.
6. Measured seating, vomitoria, stairs, vault and underground arrangements registered to a common datum.

## Recommended next construction operations

1. Reopen and verify the output checkpoint; render a clean view of the estimated project +Y sector and inspect the open column boundaries and arch-to-pier/entablature joins.
2. Obtain a registered current survey or dated orthophoto/photo set with usable control points. Build one present-day sector from the measured condition map, assigning `ORIGINAL_SURVIVING`, `RESTORED_MODERN`, missing, or unknown only where documented.
3. Recover and register the Golvin level plans and travée key; verify scale graphically and report residuals before revising the ellipse, orientation, radial spacing or Bay mapping.
4. Compare the Roman facade sector against those elevations, then refine it as an evidence-based reconstruction and propagate only after main-axis openings and bay variation are established.
5. Rebuild/validate interior and hypogeum from the measured plans; keep velarium and attic details switchable until evidence is resolved.

## Review screenshots

These files are view aids, not claims of archaeological validation. The present-day image is only a footprint/reference diagram labeled unmapped. Roman-period and interior/hypogeum images show partial blockouts, not completed states.

- [Exterior sector overview](Phase12_5_2_Exterior_Overview.png)
- [Roman facade sector](Phase12_5_2_Roman_Facade_Sector.png)
- [Roman-period state (partial)](Phase12_5_2_Roman_Period_State.png)
- [Architectural detail](Phase12_5_2_Architectural_Detail.png)
- [Interior blockout](Phase12_5_2_Interior_Overview.png)
- [Arena and cavea proxies](Phase12_5_2_Arena_Cavea.png)
- [Hypogeum blockout](Phase12_5_2_Hypogeum.png)
- [Present-day condition unmapped](Phase12_5_2_Present_Day_Unmapped.png)
