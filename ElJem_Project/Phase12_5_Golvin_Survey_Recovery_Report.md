# Phase 12.5 — Golvin Survey Recovery Report

**Date:** 2026-11-13  
**Status:** Original dossier identified; complete measured drawing set not recovered. No Blender geometry was changed.

## 1. Phase 12.4 project check

- Expected file exists: `C:\Users\doura\Documents\ElJem_Project\ElJem_Phase12_4_First_Physical_Sector.blend`.
- Observed size: 615,965 bytes; modified 2026-11-13 11:15 (local time); SHA-256 `7AFB48AF23BB6A68C18739FA593E86962DE831AF57001F77C8D3B466A144E876`.
- The running Blender window title showed this project open. Blender MCP was unavailable during this research run, so I did not inspect scene internals or save the file. No geometry, transforms, collections, bay numbering, or file contents were changed by this phase.

## 2. Sources searched and findings

### Primary article and survey record

Hédi Slim, “La sauvegarde et la mise en valeur du grand amphithéâtre d’El-Jem,” *Africa*, vol. X (1988), pp. 325–358. Official INP journal PDF: [AFRICA10.pdf](https://www.inp2020.tn/periodiques/AFRICA10.pdf). A separate local copy of the whole PDF is saved as `Phase12_5_AFRICA10_INP_original.pdf` (25,860,948 bytes; SHA-256 `C568EFCF6A9ED1C446BBE845A773163F54E3D3E21F71223C02C207E3B93957E9`).

Printed pp. 327–329 identify a substantial architectural dossier produced with Jean-Claude Golvin’s participation from 1973 to 1976. Golvin was assisted by INAA draftsmen Hédi Bayoudh and Mohamed Béjaoui. The planned dossier included architectural/circulation and setting-out studies, detailed plans/sections/elevations, a condition dossier, and a photographic dossier. Slim says that a detailed quarter from travée 1 through travée 17 was used as the basis for the other three sectors because of the building’s stated symmetries. This is evidence for a survey quarter, not evidence that the four quarters or every radial wall are identical.

The same account inventories 11 concentric walls (lettered A at the podium to K at the facade), 64 radial walls, and a separate orthogonal substructure-wall category. It distinguishes 55 arch types in the concentric walls and 7 in the radial walls. The text says the radial walls are similar except those on either side of the major axis. It also classifies four vault groups: sloping radial stair vaults (V + number), horizontal radial gallery/landing vaults (W + number), concentric vaults (X + number), and concentric cavea support vaults (V + letter). These labels and counts are survey inventory evidence; they do not validate the project’s equal-angle wall/bay proxy.

### Archives and catalogue leads

- The INP describes its archives as holding site restoration files and an archaeological photographic collection of about 100,000 images. This is the strongest institutional route for the conservation-condition sheets, photographs, and intervention files: [INP library and archives](https://www.inp2020.tn/fr/inp_tunisie/bibliotheque/).
- INP catalogue record 10610, shelfmark **O 50**, lists Hédi Slim and Jean-Claude Golvin, *El Jem : l’antique Thysdrus* (Alif, 1996), 127 pages, one copy, marked unavailable, with no digital-version link: [catalogue record](https://www.biblio.inp2020.tn/api/export/pdf/bibliotheque_centrale_inp/10610). It is a useful lead for published plans, but it is not confirmed to contain the original full survey set.
- ICOMOS’s bibliography identifies **“Rapport sur les travaux de conservation de l’Amphithéâtre d’El Jem (Thysdrus)”**, Hédi Slim and Jean-Claude Golvin, Tunis, 1974, 11 pages, accession **WHC 38**: [ICOMOS bibliography](https://www.icomos.org/images/Doc_centre/BIBLIOGRAPHIES/Bibliography-sport_and_heritage2016OK.pdf). The catalogue record confirms the report’s existence, not that it contains or is identical to the large-format 1973–1976 measured dossier.
- Golvin’s online work archive lists “Thysdrus (El Jem), floor plan of the amphitheatre”: [Golvin work page](https://jeanclaudegolvin.com/en/gallery/thysdrus-el-jem-floor-plan-of-the-amphitheatre-2/). The public catalogue page gives no scale, survey date, drawing dimensions, control points, or statement that it is a facsimile of the measured 1970s sheet. Treat it as a published work/reconstruction reference, not as the recovered survey original.
- UNESCO World Heritage Centre materials and nomination/conservation documentation were searched. The public records found did not expose the eight-level set, elevation sheets, condition dossier, or a downloadable survey archive.

## 3. Drawing inventory reported by Slim

The following are **documented as having been produced**, but the underlying original sheets were **not recovered as standalone files** in this search:

| Drawing / record | Content and source location | Recovery status |
|---|---|---|
| Ground-level plan | Level 0.00 m; one of eight level plans; printed p. 328. | Original sheet not located. |
| Upper plans | Levels 5.50, 10.20, 14.00, 20.00, 23.50, 30.00, and 33.00 m; printed p. 328. | Original sheets not located. |
| Plans from detail surveys | Eight level plans synthesized from detail surveys; quarter travées 1–17. | Original plan set not located. |
| Cross-sections | A series for the quarter travées 1–17, used to locate stairs and determine their orientations; printed p. 328. | Original section sheets not located. |
| Stair synthesis section | One larger-scale synthesis section used to determine stair details and step counts; printed p. 328. | Original sheet not located. |
| Vault-type plans and records | Plans at a stated 1 cm/m scale, drawings by vault type, coordinates, volume, condition, proposed interventions, and post-work quantities/costs; printed pp. 329–330. | Individual original dossiers not located. |
| Condition dossier | Descriptive state-of-conservation file, confirmed at p. 327. | Not recovered. |
| Photographic dossier | Photographic file; Slim also says photographs accompanied intervention phases (note 20, p. 329). | Not recovered as an archive. |
| Intervention drawings reproduced in the article | The 1988 article includes reduced illustrations, including Fig. 5, interventions/consolidations at level 5.50 m, and Figs. 6–16 relating to restoration/conservation. | Reproductions are present in the locally saved article PDF; they are not the full measured originals and are not registered to the Blender model. |

## 4. Travée numbering evidence

The text says the detailed survey quarter runs from **travée 1 to travée 17**, and that symmetry made it useful for the remaining sectors (printed p. 328). It does **not** textually specify where travée 1 begins relative to the major/minor axes, the direction of increasing numbers, the corresponding radial-wall labels, or the transformation between the quarter’s numbers and a complete monument numbering sequence.

| Travée | Position supported by the source text | Axis / adjacent radial wall / project Bay mapping |
|---:|---|---|
| 1–17 | Members of the surveyed quarter, in the cited numbering range. | Not established by the text. Requires the original numbered ground plan or a figure/key that is legible at full resolution. |

The article separately mentions travées throughout the monument (for example 37–64, 48–54, 50–54, and 1–30), which shows that the restoration register uses a broader site-wide numbering system. It does not, by itself, establish a one-to-one mapping to the project’s “Bay 1–64” convention. **No travée-to-Blender-bay or cardinal assignment is made in this phase.**

## 5. Restoration and consolidation evidence register

The 1988 article is a retrospective account of a multi-year campaign. Slim’s 1986 account says the restoration project had then run for a little over ten years; the 1973–1976 dates refer to Golvin’s architectural dossier contribution, not the date of each listed intervention. The 1988 article does not provide a date for each intervention below; do not assign an individual year without the original work schedules. Classifications here are the article’s described work type, not a judgment of present-day condition.

| Location / feature | Intervention stated by Slim | Type and reference |
|---|---|---|
| All levels / vaults | Systematic, individually tailored work; depending on condition, unsafe sections could be removed, reconstructed wholly, or repaired. | Consolidation, removal, repair or reconstruction; pp. 329–330. |
| North annular barrel vault, +10.25 m above gallery 2, travées 37–61 | Consolidated end-to-end. Over travées 38–41, masonry was consolidated with small stones and lime mortar; intrados reinforced from travées 42–60; large holes above travées 42, 43, 46–52, 55, 58 closed with suspended formwork; south face entirely reworked/reinforced and upper part remade with lime-set small-stone floor. | Consolidation and partial/full rebuilding; p. 330. |
| Stair vaults | Named examples: V68, V109, W107 (travée 48); V43 (travée 37, levels 0–5.50); V45 (42, 0–5.50); V64 (40); V65 (42); V29 (41); V296/V297 (11, level 22); V298/V299 (13, level 22); W444/W381 (11); W380 (10); W385 (15). Further consolidation extended to travées 15–30. | Consolidation; pp. 330–331. |
| Cavea support vault Vg, level 14–22 m | Consolidated opposite travées 9–30 and 1–9; cleaned, cracks filled, deep holes repaired. | Consolidation/repair; pp. 330–331. |
| Joints and masonry bases | Open joints throughout the monument were cleaned and lime-mortared; many masonry masses were treated at their bases. Most mass interventions were in interior walls travées 37–40. | Conservation / consolidation; p. 331. |
| 41 circulation vaults | Reconstructed at listed galleries/levels: +10.25 m gallery 5, travées 2–15 (14); +10.25 m gallery 6, text/OCR reads “travée 10, 1 et 64” (3; numbering punctuation unresolved); +10.25 m east gallery, travée 1 (1); +14 m gallery 7, travées 8, 11, 12 (3); +20 m gallery 8, travées 9–15 (7); +22 m gallery 9, travées 4–16 (13). The listed subtotals sum to 41. | Reconstruction; pp. 332–333. The gallery 6 numbering must be checked against the printed page/drawing. |
| Staircases | About 30 reconstructed for a double visitor circuit up to +22 m. Recovered original pieces were reused; some off-route stairs received only a few lower steps (the text specifically notes three successive steps as an interpretive cue). | Partial or more complete reconstruction, depending on route; pp. 332–333. |
| Cavea, travées 48–54 | Large seating-support vaults reconstructed totally and receiving walls mostly reconstructed; a substantial cavea section restored. The two first maeniana at travées 50–54 provided over 500 places. | Reconstruction using recovered material where available; pp. 333–334. |
| Gallery 2 to podium stair, travée 51 | Rebuilt with white marble steps recovered during clearance. | Reconstruction/reassembly; p. 333. |
| Two vomitoria | Reconstructed with lateral walls and stairs. | Reconstruction; p. 333. |
| Podium coping | Recovered marble coping plates reinstalled. Article gives 0.29 m thickness, 0.72 m depth, 0.24 m projection, and groove 0.05 × 0.03 m; it infers a podium at least 1 m wide. | Reassembly of ancient recovered pieces; p. 333. These are printed documentary dimensions, not dimensions measured from a scan. |
| Facade piers, north breach | About 20 facade piers were treated overall. Many truncated masses at the north breach were completely rebuilt; others were repaired and raised. | Partial and complete reconstruction; pp. 333–334, Figs. 11–12. |
| East facade, travées 3–8 | Piers received similar reconstruction/repair and raising. | Partial reconstruction/repair; p. 334, Fig. 13. |
| West facade | Article text reports many reconstructed masses using the string “travées 3-1 et 36”; the exact punctuation/locations remain ambiguous pending visual inspection of the page/plan. A large-depth section along the major axis was nearly destroyed and its delimiting walls were raised to clarify interior symmetry. | Reconstruction; p. 334, Figs. 14–16. Do not normalize the travée reference from OCR alone. |
| Facade restoration method | Reused large original blocks formed the facing; cores used limestone block waste, small stones and mortar; lime joints and patination were used to blend new work. | Modern restoration fabric, not untouched ancient masonry; p. 334, Figs. 15–16. |

## 6. Scale and measurement control

The searchable text of the INP PDF transcribes the eight plan levels at **0.5 cm/m**, equivalent to **1:200**; the synthesis stair section at **2 cm/m**, equivalent to **1:50**; and vault plans at **1 cm/m**, equivalent to **1:100** (printed pp. 328–329). The OCR transcribes the general section series as **0.02 cm/m**, equivalent to **1:5,000**, which is inconsistent with a useful architectural section and may be a misread **0.2 cm/m (1:500)**.

The scale glyphs have not been visually verified against the printed page image in this run. Therefore the scale notation is recorded as searchable-text transcription only, **no pixel/scan measurement or drawing rescaling has been performed**, and the general section scale must not be used until checked against an original page or a better scan. The attached article PDF should be inspected at printed p. 328; ask INP to confirm the original notation and supply the full-resolution sheet border/title block. The published scale also does not alone prove a digital copy has not been resized.

## 7. Registration feasibility

The dossier is likely the right basis for registration, especially the measured ground-level plan, eight level plans, sections, and the numbered condition/intervention sheets. Registration is **not yet feasible** because no original drawing sheet with legible control dimensions, numbered travées, drawing orientation, or border/scale has been recovered. A reduced article figure is not enough to derive residuals or align model bays. Do not rotate or fit the Blender scene from the current evidence.

When the sheets arrive: preserve untouched source scans; record resolution and page/border; confirm scale graphically from known dimensions and written notation; identify ellipse axes and stable wall intersections; register with at least four distributed controls; report residuals per axis and hold out control points; reconcile labels against the article’s lettered concentric walls A–K (A podium, K facade) and numbered radial walls; then compare—not force-fit—the resulting axes, bay spacing, and orientation with Phase 12.4. The text says radial walls are broadly alike **except those on either side of the major axis** (p. 329), so equal angular spacing cannot be treated as verified.

## 8. Remaining archival gaps

Not recovered: original full-resolution ground plan; all seven upper plans; numbered quarter plan showing travée 1–17 and axis orientation; measured facade elevations; quarter sections and detailed stair synthesis; original wall/arch/vault type drawings; complete condition maps; photographs; inventory labels and intervention schedules; survey control/datum notes; and documentation of subsequent changes since the 1970s–80s campaign.

## 9. Recommended next phase

Obtain the source set listed in the attached INP request. First digitize/register the ground-level sheet and its travée key, then verify the axis orientation independently against surveyed/site control. Use the condition and restoration maps to separate surviving ancient fabric from restoration. Only after that comparison should a small present-day facade sector be selected. Keep the 1973–1986 campaign record distinct from present-day conservation state and from Roman-period reconstruction.

## 10. Files and Blender status

- Local source copy: `Phase12_5_AFRICA10_INP_original.pdf` (official INP PDF, full volume).
- INP access request draft: `Phase12_5_INP_Archival_Access_Request_FR.txt`.
- Phase 12.4 Blender project was not edited or saved in this phase; no reference collection was added.
