# Phase 12.4 — Archaeological Alignment and Sector Report

**Status: STOPPED BEFORE PHYSICAL SECTOR MODELING**  
**Project:** El Jem Amphitheatre (Thysdrus), Tunisia  
**Report date:** 2026-11-12

## 1. Starting file and preservation

- Baseline: `ElJem_Phase12_3_Present_Day_Reference.blend` in `C:\Users\doura\Documents\ElJem_Project`.
- Blender opened the exact baseline successfully. The loaded file path was checked before edits.
- A byte-identical backup was made as `ElJem_Phase12_4_Backup.blend`; source and backup SHA-256: `2C33FB8E2A14B0F73D755F0BB633568872C42F8156F47FB602BC253BFFF51E01`.
- The Phase 12.3 source was not saved over or edited on disk. The Phase 12.4 scene was saved to a separate file.
- Baseline scene: 887 objects, 78 collections, 834 mesh objects; metric units, scale length 1.0. The Phase 12.4 deliverable has 887 objects and 86 collections. No object or mesh geometry was added, deleted, regenerated, or modified.
- World/model geometry is centered at `(0, 0, 0)`. The scene cursor is at `(1.3321, -61.1179, 8.5741)` and is not the model origin.

## 2. Sources consulted

| Source | Relevant evidence | Measurement / limitations |
|---|---|---|
| UNESCO World Heritage Centre, [Amphitheatre of El Jem](https://whc.unesco.org/en/list/38/) | Three-level arcaded facade; much of the supporting infrastructure survives; podium wall, arena and underground passages described as practically intact. | Institutional overview, not a sector-specific measured survey or current fabric map. |
| UNESCO, [Geographical data and maps](https://whc.unesco.org/en/list/38/maps/) | Site reference coordinate N35°17′47.004″, E10°42′24.984″. | A point coordinate identifies the property, not its axis bearing or model-to-ground rotation. |
| AMVPPC, [The Amphitheatre of Thysdrus (El-Jem), overview](https://www.patrimoinedetunisie.com.tn/en/monuments/the-amphitheatre-of-thysdrus-el-jem/overview/) | Describes symmetrical sectors along main axes and the structural system; gives principal overall and arena dimensions in its site documentation. | Useful architectural overview; no published registration of this project’s model axes or sector-by-sector fabric. |
| Hédi Slim, “Les amphithéâtres d’El-Jem,” *Comptes rendus des séances de l’Académie des Inscriptions et Belles-Lettres* 130.3 (1986), [Persée](https://www.persee.fr/doc/crai_0065-0536_1986_num_130_3_14403) | Archaeological discussion and documentation of the monument and restoration history, including facade-pier work and consolidation. | Historical plans and intervention narrative; the source reviewed here does not provide a georeferenced transform into the project’s coordinates or a current facade elevation for a selected sector. |
| P.-L. Cadrat, “À l’amphithéâtre d’El-Jem,” *B.S.A.S.* (1909), plan surveyed November 1908, [plan scan and catalogue record](https://commons.wikimedia.org/wiki/File:Plan_amphitheatre_eljem.jpg) | Scaled ensemble plan; useful for plan-form and historical condition comparison. | Visual inspection confirms a scale bar, but no north arrow or surveyed geographic control was visible. It cannot alone establish which project bay is true north. |
| INP, [Restoration work on the El Jem amphitheatre](https://www.inp2020.tn/en/2024/12/11/travaux_restauration_amphitheatre_el-jem/) (11 Dec 2024) | Reports works affecting galleries, amphitheatre, arena, underground level and drainage. | Confirms active conservation/restoration, but does not map the intervention extents to a facade sector or provide an as-built drawing. |
| Parco archeologico del Colosseo, [Italy–Tunisia collaboration and El Jem survey missions](https://colosseo.it/en/restauri/mosaics-el-jem-italy-tunisia-collaboration/) (survey activities reported for 2025) | Describes topographic georeferencing of the archaeological area and 3D laser scanning, including the interior at archway 61. | The public page documents survey activity, but does not expose a downloadable registered facade point cloud, control points, elevations, or a model-axis transform usable here. |
| Rodriguez-Pascua et al., archaeoseismological study of Sousse, Monastir and El Jem, *Arabian Journal of Geosciences* (2021), [paper](https://d-nb.info/1231217847/34) | Records observed seismic damage evidence at El Jem, including displaced/fractured arch masonry and collapsed perimeter-corridor vaults; image captions identify a southeast view. | Useful condition evidence, but the published viewpoint and selected photos are not metrically registered to this model or a detailed facade sector. |

Tourism images and perspective photographs were not used to derive dimensions.

## 3. Coordinate alignment audit

- The existing shared reference ellipses are centered on the world origin. The exterior ellipse is 147.9 × 122.2 m; the arena reference is 64 × 39 m.
- Existing radial-wall and facade-ring objects are analytical/reconstruction proxies. A full ground-level ring proxy is approximately 15.6 m high; it does not represent the present-day surviving facade and is not a verified measured elevation.
- The 64-bay distribution in existing analytical geometry is an inferred/equal-spacing scheme, not a verified bay-by-bay archaeological survey.
- The existing `P12_3_PD_North_Bay16_Sector_Anchor` is at approximately `(-3.3191, 60.9767, 0)` and carries low-confidence orientation metadata. It is a project marker only; it was not treated as geographic north or as a confirmed archaeological bay.
- Model long axis is along project X from the existing ellipse dimensions, but no verified azimuth of that axis relative to true north was available in the reviewed project references. The cursor’s nonzero position does not alter the origin.
- No defensible geographic-to-model rotation or Bay 16 correspondence was assigned.

## 4. Sector identification and stop condition

No sector is assigned an exact bay number or geographic label in this phase. The possible north-breach area remains an unregistered candidate, not a selected/modelled sector. The inspected Cadrat plan has no north arrow/geographic control; available institutional survey notices do not publish the registered survey deliverable needed to tie the monument’s major axis and facade condition to this scene.

The requested stop condition is therefore met: **geographic orientation and reliable sector alignment have not been established, and there is no usable sector-specific measured elevation in the accessible references to support physical geometry.** No ancient-surviving, modern-restoration, missing, estimated, or conjectural physical meshes were created. This avoids representing model geometry as observed present-day fabric.

### Evidence needed to resume

1. A georeferenced orthophoto or topographic plan with north/grid, control points, and the facade bay numbering scheme—or a survey drawing that can be registered to project coordinates.
2. Sector-specific elevations/sections or a registered photogrammetry/laser-scan point cloud of the chosen exterior frontage, with dates and survey control.
3. A current conservation/as-built map distinguishing ancient fabric from restored/repaired masonry, tied to the same sector and survey.
4. If using historic drawings, a rectified scan with documented control points and clear indication of drawing date/interventions.

## 5. Existing geometry assessment

- **Usable as shared analytical references:** centered ellipse references and arena footprint, subject to the stated overall-dimension provenance and no cardinal orientation assignment.
- **Not present-day fabric:** radial-wall proxy and full facade ground-ring proxy; keep as analytical/reconstruction layers and do not present them as a photographic match to the surviving monument.
- **Unverified facade details:** the existing 64-bay scheme, facade elevations, pier/column positions, arch profiles, entablature and attic configuration require archaeological drawing/survey comparison before correction or reuse as historical geometry.
- **Existing anchor:** Bay 16 marker retained unchanged and explicitly not promoted to a real-world north location.
- No destructive correction was made. Original Phase 12.3 collections and objects remain intact.

## 6. Phase 12.4 collection structure and objects

Added empty sector organization under the existing state collections:

```text
30_DUAL_STATE_RECONSTRUCTION
├── 30_02_PRESENT_DAY
│   └── P12_4_SECTOR_01
│       ├── ANCIENT_SURVIVING
│       ├── MISSING_DOCUMENTED
│       ├── ESTIMATED
│       └── UNKNOWN
├── 30_03_ROMAN_PERIOD
│   └── P12_4_SECTOR_01_ROMAN_PERIOD  [unresolved reference only]
├── 30_04_MODERN_RESTORATION
│   └── P12_4_SECTOR_01_MODERN_RESTORATION
└── 30_05_EVIDENCE_REFERENCES
    └── P12_4_SECTOR_01_EVIDENCE
```

New architectural objects: **none**. The sector collections are separate and independently empty. A text datablock named `P12_4_SECTOR_01_ALIGNMENT_STATUS` records the stop reason. The empty layers do not assert that their respective fabric has been surveyed or classified.

## 7. Validation

- Exact input path checked in Blender before changes; Blender reported successful load.
- Separate backup created and verified byte-identical by SHA-256.
- Separate output saved; source and backup were not overwritten.
- Object count remains 887; no new scene objects, meshes, or physical sector geometry.
- Metric unit system and scale length 1.0 retained.
- Object count remains 887; collection count is 86. Existing collections and geometry were preserved; only empty new collections and a text note were added.
- No bay-to-geographic assignment, unsupported facade replication, decorative detail, or inferred damage geometry was introduced.
- Intersections/floating geometry were not newly introduced because no geometry was added. This validation does not certify the archaeological correctness of existing geometry.
- The deliverable file is a structural/evidence checkpoint, not a completed physical sector reconstruction.

## 8. Known limitations and next operation

The available project and cited public sources do not provide the needed coordinate registration and current sector-specific measured facade record. Obtain the georeferenced survey/as-built references above, align the site footprint and model axes with documented control points, then choose a sector and prepare a photographic/elevation condition map. Only after registration should individually classified ancient and restoration components be modeled in the separate present-day and Roman-period states.

## 9. Screenshots

No sector-specific exterior/oblique or separated ancient/restoration geometry screenshots are included because no physical sector or fabric layers could be evidence-classified. Blender viewport images can be captured after a registered sector is established; capturing empty category collections now would imply archaeological separation unsupported by the evidence.
