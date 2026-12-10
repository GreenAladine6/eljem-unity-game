# Phase 12.6.2 — Present-day exterior façade

The checkpoint develops the standing southern arcade and the remnants in the northern breach. It preserves the Roman-period state and retains all 87 present-day mesh objects from Phase 12.6.1. The source checkpoint remains byte-for-byte unchanged.

## Exterior geometry

| Work | Result |
| --- | --- |
| Southern arcade | Kept all 60 inherited through-openings across three levels. Added individually modeled arch stones to 36 openings within the standing southern run, 12 on each level. |
| Piers and masonry courses | Added 33 engaged pier faces in coursed masonry across Levels I–III and two projecting interstorey courses across the selected span group. |
| Masonry detail | Modeled a representative Level II spandrel and jamb facing with staggered ashlar. The facing, arch stones, and pier elements are editable mesh geometry. |
| Upper masonry | Adjusted six inherited Level III meshes to show the broad crest transitions at the ends of the standing run. The treatment leaves the original openings clear. |
| Northern breach | Retraced eight existing pier footprints and added two visible footprints from the aerial mosaic. The model retains the inherited nominal 2.2 m height. The seven inherited exposed radial walls remain in place. |
| Modern work | Kept the inherited rebuilt north cavea and western access under `MODERN_RESTORATION`, with slate materials. The northern pier remnants use a separate fragmentary masonry material and retain unresolved fabric attribution. |

Phase 12.6.1 contained 60 arcade wall meshes, 15 northern breach meshes, eight modern restoration and access meshes, and four arena-edge meshes. Phase 12.6.2 adds 49 objects, including 44 new mesh objects and datablocks, three cameras, and two evidence records. Of the 87 inherited present-day mesh objects, 14 were refined in place in this new checkpoint and 73 retain their earlier geometry.

## Evidence and limits

- **DOCUMENTED** covers the observed three-level southern standing arc, arch stones, projecting pier treatment, horizontal courses, broken upper termination, and visible low pier masses. Published and dated views support these architectural features at the scale of the observed sector. [Kázmér, 2021, fig. 2](https://d-nb.info/1231217847/34) · [Passage photograph, July 2026](https://commons.wikimedia.org/wiki/File:Amphitheater_el_djem20260719_10.jpg) · [Oblique interior photograph, July 2026](https://commons.wikimedia.org/wiki/File:Amphitheater_el_djem20260719_15.jpg)
- **INFERRED** covers the correspondence between the observed sector and the Phase 12.6.1 model axes and span sequence. The north pier traces use the preserved aerial mosaic and its approximate arena-axis registration. [Aerial location](https://www.google.com/maps/@35.29639,10.70694,408m/data=!3e3)
- **ESTIMATED** applies to every new or refined physical mesh. Ring profiles, projections, stone counts and joints, upper crest transitions, footprint outlines and heights are model estimates. The close-up shows one representative masonry assembly.
- **DOCUMENTED restoration** includes Slim’s account of fully rebuilt and partly raised pier masses in the northern breach and interventions at eastern travées 3–8 and western travées 31–36. The model records that account at sector level. [Hédi Slim, *AFRICA* 10, printed pp. 333–335](https://www.inp2020.tn/periodiques/AFRICA10.pdf)
- **UNKNOWN** covers exact historical bay correspondence, individual stone and repair boundaries, the detailed northeast elevation, attic remnants, and the axial entrance fabric. The checkpoint leaves those details unresolved. [Kázmér, 2021, fig. 2](https://d-nb.info/1231217847/34) · [Hédi Slim, *AFRICA* 10, printed pp. 334–335](https://www.inp2020.tn/periodiques/AFRICA10.pdf)

## Inspection in Blender

| View | Location |
| --- | --- |
| Exterior overview | `PRESENT_DAY_INSPECTION`, frame 1 |
| Front elevation of the surviving southern façade | `PRESENT_DAY_INSPECTION`, frame 20 |
| Side elevation of the western interruption | `PRESENT_DAY_INSPECTION`, frame 60 |
| Representative Level II masonry close-up | `PRESENT_DAY_INSPECTION`, frame 100 |
| Roman-period and present-day comparison | `PRESENT_DAY_EXTERIOR_COMPARISON` scene |

The inspection scene opens on the exterior overview. The comparison scene has a separate collection toggle for each state under `Comparison | State instances` in the Outliner. The inherited comparison view layer remains available. The inspection scenes use metres at one Blender unit per metre.

## Validation

- Reopened the checkpoint in Blender 5.2.3 LTS. All 131 visible present-day meshes passed manifold, winding, positive-volume, and nondegenerate-face checks. All 180 sampled opening rays remained clear.
- Matched the inherited original meshes, object transforms, and Roman collection hierarchy to the Roman baseline. Mesh visibility matched across all six original Roman-period view layers.
- Switched each comparison state off in turn in both comparison modes. The evaluated mesh set for the other state was unchanged. Reviewed small previews of all five requested views.
- Verified the SHA-256 of the original Roman checkpoint and Phase 12.6.1 source against their recorded values. The Phase 12.6.2 checkpoint and backup have identical bytes and share SHA-256 `F21CAE5AA393E2CBA477928B478DE7586EC1440353E3946B5EEA39FC265DAB7C`.

[Phase 12.6.2 checkpoint](ElJem_Phase12_6_2_Present_Day_Exterior.blend) · [Byte-identical backup](ElJem_Phase12_6_2_Present_Day_Exterior_Backup.blend) · [Preserved Phase 12.6.1 source](ElJem_Phase12_6_1_Present_Day_Branch.blend)
