# Phase 12.6.3 — Present-day interior reconstruction

The checkpoint develops the arena, cavea supports and southern interior galleries. The Phase 12.6.2 source remains byte-for-byte unchanged. All inherited geometry, including the repaired northern cavea, Phase 12.6.2 exterior and Roman-period state, is preserved in the new checkpoint.

## Interior geometry

| Area | Work |
| --- | --- |
| Arena and podium | Added a walkable arena floor that fits the two inherited aprons and five additional runs of standing podium with shallow coping. The new podium uses the inherited nominal depth of 1.05 m and height of 2.85 m. Axial entrance transitions and exact doorway positions remain UNKNOWN. |
| Restored northern cavea | Retained both tiers, the central stair and intermediate walk. Added a short rear landing and a supporting retaining mass. The slate landing meets the existing top stair. The retaining masonry has unresolved fabric attribution. |
| Southern cavea | Modeled four low radial support remnants traced in the aerial image. Widths and heights are estimates. Ancient seating profiles and the phase of each remnant remain UNKNOWN. |
| Lower southern arcade and gallery | Built eight arched through-openings with piers and approximately 1.8 m deep reveals, a walkable annular floor about 3.9 m wide, and five backing wall sections. |
| Radial stair and vomitorium | Built an arched radial passage, an approach landing, a seven-riser masonry stair and a threshold onto the lower gallery. The study stair uses 170 mm risers and 400 mm goings. Routes beyond the modeled approach landing remain UNKNOWN. |
| Open upper gallery | Built a short exposed deck, three standing arch openings, a wall base and two projecting vault springers. The end faces show the model extent. Vertical access and precise loss boundaries remain UNKNOWN. |

Phase 12.6.2 contained 131 visible present-day meshes. The principal inherited interior geometry included seven rebuilt cavea pieces, four arena-edge pieces, and seven exposed northern radial walls. Those meshes had ESTIMATED dimensions and separate feature evidence. This phase adds **37 mesh objects and datablocks**, five cameras, and four evidence records for **46 new objects**. The present-day inspection scene contains 168 visible meshes.

## Evidence

- **DOCUMENTED** applies to observed structures and forms, including the arena edge, reconstructed cavea, interior arches, exposed corridors and vault springers. Slim records interventions in the seating, staircases and galleries. [Dated arena photograph](https://commons.wikimedia.org/wiki/File:Amphitheater_el_djem20260719_26.jpg) · [Kázmér, 2021, fig. 2](https://d-nb.info/1231217847/34) · [Hédi Slim, *AFRICA* 10, printed pp. 332–335](https://www.inp2020.tn/periodiques/AFRICA10.pdf) · [UNESCO site description](https://whc.unesco.org/en/list/38/)
- **INFERRED** applies to broad alignment of the photographed forms and the visible southern bands in the shared model coordinates, and to the modeled connection between the new north landing and the existing stair. [Aerial imagery](https://www.google.com/maps/@35.29639,10.70694,408m/data=!3e3)
- **ESTIMATED** applies to every new physical mesh. Bay placement, masonry thicknesses and elevations, stair geometry, footprints and terminations are working estimates. Slate differentiates the rebuilt cavea and its inferred landing from the warm standing and fragmentary masonry.
- **UNKNOWN** applies to historical bay identifiers, individual ancient and repaired stone boundaries, ancient seating profiles, exact doorway positions, the axial transitions and most routes between gallery levels. The open upper gallery is a separate modeled run. Gallery and cavea circulation checks apply to the model surfaces within their stated limits.

## Inspection views

| View | Location |
| --- | --- |
| Present-day arena overview | `PRESENT_DAY_INTERIOR_INSPECTION`, frame 1 |
| Cavea and seating | `PRESENT_DAY_INTERIOR_INSPECTION`, frame 35 |
| Interior arcade | `PRESENT_DAY_INTERIOR_INSPECTION`, frame 70 |
| Gallery and corridor at walking height | `PRESENT_DAY_INTERIOR_INSPECTION`, frame 105 |
| Roman-period and present-day interior comparison | `PRESENT_DAY_INTERIOR_COMPARISON` scene |

The checkpoint opens on the arena overview. The two collections under `Comparison | State instances` let you switch the states independently. The inspection and comparison scenes use metres at one Blender unit per metre.

## Validation

- Reopened the checkpoint in Blender 5.2.3 LTS. All 37 new meshes passed manifold, winding, face-area and positive-volume checks.
- Checked **468 locations** for a walking surface and clear overhead space across the arena floor, lower gallery, isolated upper gallery, radial stair and passage, and the rebuilt cavea stair and landing.
- Checked the new interior for intersections with 112 inherited exterior meshes and found none. Matched all 2,866 inherited mesh datablocks and associated object transforms. Existing mesh visibility matched across the nine inherited view layers, including all six Roman-period view layers.
- Verified independent Roman-period and present-day switching in both comparison scenes. Checked the five saved inspection views with small local previews.
- Compared SHA-256 checksums. The Phase 12.6.3 checkpoint and backup share `CF49CA7C811FE28A2A80A4A46ED59CEBC392BE746BA31784A20DEA7FE2DB1EA4`.

[Phase 12.6.3 checkpoint](ElJem_Phase12_6_3_Present_Day_Interior.blend) · [Byte-identical backup](ElJem_Phase12_6_3_Present_Day_Interior_Backup.blend) · [Preserved Phase 12.6.2 source](ElJem_Phase12_6_2_Present_Day_Exterior.blend)
