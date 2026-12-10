# Phase 12.5.3B — Facade Prototype Construction Report

**Date:** 2026-11-27 (Africa/Tunis)  
**Baseline:** `ElJem_Phase12_5_2_Reconstruction_Progress.blend`  
**Deliverable:** `ElJem_Phase12_5_3B_Facade_Prototype.blend`  
**Backup:** `ElJem_Phase12_5_3B_Backup.blend`  
**Blender:** 5.2.3 LTS; metric units, scale length 1.0.

## Summary

One isolated, three-level standard non-axial facade bay was constructed from the existing Phase 12.5.2 bay estimate. The new prototype includes paired ashlar piers, a closed 17-piece radial voussoir arch at each level, curved-head spandrel infill, engaged half-columns, stepped plinths, simple echinus-and-abacus capitals, and a stepped architrave/frieze/cornice profile. It is a reusable geometric prototype, not a surveyed reconstruction.

The prototype is offset 10 m in the tangential X direction from the existing placed estimate for side-by-side review. The existing facade sector and all other baseline geometry remain in place. The two principal-axis entrances are not represented by this standard bay and no modules were propagated around the monument. The optional attic collection is empty and independently hidden; no fourth arcade or attic geometry was added.

## Baseline inspection

The requested baseline existed at the specified project path and was opened directly. Its SHA-256 was `DE659DE536CF3D308CC6672A9E8A09F401BE2AEE3F4251D2D9F31A4CD381C903`; size was 665,409 bytes and its recorded modification time was 2026-11-13 12:13:06. The on-disk hash and timestamp were unchanged after the work.

The file contained 978 objects (925 meshes), 53,304 mesh vertices, 44,027 mesh faces, and 96 collections. Metric units were active at scale 1.0. The placed facade estimate was the 12-object `NORTH_FACADE_SECTOR`, inherited from the Method C placed north-labelled project bay. Its object origins were at approximately `(-3.319, 60.977, 0)` with Z rotation `0.037 rad`; the project-side “North” label is not a verified geographic orientation.

| Existing tier | Pier assembly dimensions (m) | Arch assembly dimensions (m) | Engaged-column assembly dimensions (m) | Entablature dimensions (m) |
|---|---:|---:|---:|---:|
| L1 | 6.64 × 1.55 × 14.40 | 6.20 × 1.59 × 3.139 | 6.64 × 0.55 × 10.40 | 6.64 × 1.75 × 1.20 |
| L2 | 6.64 × 1.58 × 9.70 | 6.20 × 1.59 × 3.139 | 6.64 × 0.52 × 6.30 | 6.64 × 1.75 × 1.20 |
| L3 | 6.64 × 1.58 × 8.50 | 6.00 × 1.59 × 3.039 | 6.64 × 0.50 × 5.70 | 6.64 × 1.75 × 1.20 |

The 12 source objects had no modifiers. Piers, arches, and entablatures were closed meshes. Each existing engaged-column assembly had eight boundary edges. Bases and capitals were not separate components, and the existing assemblies did not establish verified arch-to-column or arch-to-pier fit. Their source meshes/materials were left unchanged.

## Geometry created

New geometry is under `30_DUAL_STATE_RECONSTRUCTION / 30_03_ROMAN_PERIOD / ESTIMATED / 30_08_FACADE_PROTOTYPE_12_5_3B / STANDARD_NON_AXIAL_BAY_ESTIMATED`. Three child level collections (`LEVEL_L1`, `LEVEL_L2`, `LEVEL_L3`) each contain 12 editable mesh objects. A root empty groups and moves the module; the meshes remain separately selectable.

| Component | Prototype dimensions / profile | Classification and rationale |
|---|---|---|
| Module envelope | Core bay width 6.64 m; overall mesh bounds 6.862 × 2.450 × 33.000 m (cornice/column projections included); review placement centered near `(6.681, 60.977, 0)` and rotated 0.037 rad | **ESTIMATED**. Width and orientation derive from the existing project bay; placement is a review offset, not a historic registration. |
| Paired pier masses | 1.18 m pier width; 1.68 m nominal wall depth; 1.36 × 1.80 × 0.42 m plinth blocks; approximately 1.04 m ashlar courses with alternating split joints | **ESTIMATED**. Course pattern, pier section, block size, and bearing heights are new working proportions, not measured El Jem masonry. |
| Three arch assemblies | Each uses 17 closed radial voussoirs; estimated clear span 4.40 m, inner radius/rise 2.20 m, outer radius 2.42 m, nominal ring depth 1.72 m. Approximately 10 mm radial construction joints are intentional. | **ESTIMATED**. Semicircular profile and voussoir construction are a prototype interpretation. The source survey elevations do not document these arch dimensions. |
| Spandrel infill | 6.64 m module span, shaped to the arch extrados and ending at the cornice underside | **ESTIMATED**. The profile closes the modeled arch bay; no archaeological spandrel section was recovered for this placement. |
| Engaged half-columns | Paired closed half-round shafts; approximate diameters taper from 0.72 m to 0.60 m; shaft heights 8.78 m, 5.28 m, and 5.78 m by tier | **ESTIMATED**. The baseline suggests engaged columns, but its open-boundary meshes were not edited or copied as final geometry. Column section, entasis, and heights are provisional. |
| Bases and capitals | Stepped bases up to 0.90 × 0.72 × 0.34 m; restrained echinus profile 0.48 m high with an approximately 0.98 × 0.68 × 0.22 m square abacus; capital tops meet the selected springline | **ESTIMATED**. A simple profile was used; foliage and a named classical order were omitted because the available project sources do not resolve their exact form here. |
| Entablature/cornice | One closed stepped extrusion per tier, 6.64 m wide, 0.45 m high, projecting to a maximum overall bay depth of about 2.04 m | **ESTIMATED**. Horizontal band composition and moulding dimensions are provisional. |

Each new mesh object has `classification=ESTIMATED`, a rationale, and a dimensions-basis note in Blender custom properties. Existing project materials were reused; their nodes and material data were not changed. Fifteen small non-destructive bevel modifiers soften block edges. No decorative foliage, surface damage, entrance specialization, or attic detail was invented.

### Datum and opening decisions

The Phase 12.5.2 references reproduce Slim’s list of plan elevations: 0.00, 5.50, 10.20, 14.00, 20.00, 23.50, 30.00, and 33.00 m. These are plan levels, not a supplied schedule of arcade floors, springlines, or cornices. For this prototype only, the working composition provisionally pairs 10.20/14.00, 20.00/23.50, and 30.00/33.00 m as springline/upper datums. That pairing is an **ESTIMATED modelling assumption**, stored in the root object properties; it is not asserted as the survey’s architectural interpretation. The 5.50 m plane was not assigned a facade role. The four absolute datums 14.00, 23.50, and 33.00 m are not verified cornice elevations.

The bay is explicitly labelled a standard **non-axial** opening. The known difference between principal entrances and ordinary openings remains unresolved; neither entrance is modeled or equated to this module. A future axial entrance module must use its own evidence and dimensions.

## Evidence basis and classification

- The Phase 12.5.2 audit/report establish that the source bay was a project estimate and identify the eight published survey plan elevations; the original Golvin/INAA sheets and verified travée registration were not available in the workspace.
- The Phase 12.5.3A CyArk analysis records that the interactive scenes and gallery pixels could not be visually verified. Its guide/transcript content is qualitative and was not used as metric evidence.
- The prior project report cites UNESCO’s three-level arcaded description, AMVPPC overview dimensions, and Hédi Slim’s 1988 account of the 1973–76 survey. Those sources support the broad three-level context and the existence of survey documentation, not the prototype’s individual profiles or dimensions.
- Consequently, **all new architectural geometry is classified ESTIMATED**. “Three principal arcade levels” is the documented broad arrangement; this does not make the modeled bay proportions documented.

References carried forward:

- [Hédi Slim, 1988, INP PDF](https://www.inp2020.tn/periodiques/AFRICA10.pdf)
- [UNESCO World Heritage Centre, El Jem](https://whc.unesco.org/en/list/38/)
- [AMVPPC, El Jem monument overview](https://www.patrimoinedetunisie.com.tn/en/monuments/the-amphitheatre-of-thysdrus-el-jem/overview/)
- Project files: `Phase12_5_2_Pre_Modelling_Audit.md`, `Phase12_5_2_Reconstruction_Report.md`, `Phase12_5_3A_CyArk_Reference_Analysis.md`, `CyArk_Reference_Register.csv`, and `CyArk_Visual_Reference_Index.md`.

## Geometry changes

| Measure | Before | After | Change |
|---|---:|---:|---:|
| Mesh objects | 925 | 961 | +36 new prototype meshes |
| Mesh vertices | 53,304 | 57,162 | +3,858 |
| Mesh faces | 44,027 | 47,351 | +3,324 |
| Prototype mesh objects | 0 | 36 | +36 |

No original object, mesh datablock, material, arena, hypogeum, radial wall, other facade sector, or present-day state was edited or removed. The baseline’s twelve `NORTH_FACADE_SECTOR` objects remain present.

## Organizational and presentation changes

The scene increased from 978 to 1,025 objects and from 96 to 104 collections. In addition to the 36 new meshes, the scene adds one prototype root empty, seven presentation cameras, and three preview lights. Eight collections organize the new branch: the prototype root, standard-bay group, three level groups, empty optional attic hypothesis, camera group, and preview-light group. The empty attic collection is hidden in viewport and render. The saved scene uses metric units at scale 1.0 and selects `07_Full_Height_Composition` as its camera.

Seven rendered PNGs are in `Phase12_5_3B_Views/`:

1. `01_Front_Orthographic.png`
2. `02_Three_Quarter.png`
3. `03_Side.png`
4. `04_Interior_View.png`
5. `05_Arch_Closeup.png`
6. `06_Column_Capital_Closeup.png`
7. `07_Full_Height_Composition.png`

The interior view checks the through-opening and reveal depth from the inside. The reverse face is a structural opening/reveal view, not a detailed interior arcade treatment.

## Validation results

- **Topology:** all 36 new source meshes had zero boundary/non-manifold edges and zero loose vertices. The 15 bevel-modified meshes were also checked in evaluated form; no boundary/non-manifold edges or loose vertices were found.
- **Visual fit:** front, three-quarter, side, interior, arch, and column/capital views were rendered and reviewed. The arch rings meet the pier masses at their estimated springlines; the spandrels end at the cornice underside; stepped cornices terminate at the selected upper datums. The 10 mm voussoir seams and ashlar bed joints are intentional.
- **Intersection scope:** bearing contacts/overlaps at arch-to-pier and column-to-pier interfaces are intentional. A full pairwise Boolean collision/interference analysis was not run; visual inspection does not prove every hidden interface is clash-free.
- **Saved-file check:** the output reopened in Blender successfully with 1,025 objects, 961 meshes, 57,162 vertices, 47,351 faces, 104 collections, metric units at scale 1.0, the new prototype branch, and the full-height camera.
- **Backup check:** output and backup are byte-identical at SHA-256 `A2CB9DA8F7D34142D95C21E7ADDB98E5B294B354AD39F42DA44F03B738198CEC` (696,171 bytes each).
- **Source preservation:** baseline SHA-256 remained `DE659DE536CF3D308CC6672A9E8A09F401BE2AEE3F4251D2D9F31A4CD381C903` (665,409 bytes).

## Remaining issues and next operations

1. The original Golvin/INAA plans, elevations, sections, scale verification, and travée key are still needed to validate the module width, curvature, datums, arch geometry, and bay-to-axis relationship.
2. The 6.64 m width and all modeled heights/profiles remain project estimates. The datum-to-feature pairing must be revised if the survey sheets show a different interpretation.
3. Confirm the precise engaged-column position/order, capital type, shaft taper, arch depth, masonry course pattern, and cornice profile against registered El Jem documentation. Current shapes are deliberately restrained.
4. Build separate evidence-led modules for the two principal-axis entrances; do not resize or repeat this standard bay to represent them.
5. Complete a pairwise intersection check and test the prototype against the parent facade/radial structure only after a reliable survey registration exists.
6. Keep the attic hypothesis separate and empty until supporting evidence is available. Do not array this bay around all 64 radial positions on the basis of this phase.
