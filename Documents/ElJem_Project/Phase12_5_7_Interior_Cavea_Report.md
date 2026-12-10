# Phase 12.5.7 — Interior Architecture and Cavea

The interior uses the established **64 × 39 m** arena ellipse and **Z = 0** arena floor. Nine existing interior blockout objects were reprofiled, including the arena, podium, three cavea tiers, two promenades and two gallery vaults. The exterior façade remains as validated in Phase 12.5.6.

| Element | Built geometry |
| --- | --- |
| Arena and podium | Arena floor, estimated 3.60 m podium, separate raised promenade and four ground-level service passages from ordinary exterior bays. |
| Cavea | Lower, middle and upper seating tiers with 12, 12 and 13 estimated rows. Sixteen radial stair aisles connect the podium promenade, both praecinctiones and the rear promenade. |
| Support | Eleven concentric wall lines organized from A at the podium through B–J beneath the cavea to K at the existing façade. Sixty-four estimated radial wall lines are interrupted at the two annular galleries. |
| Circulation | Two continuous vaulted galleries at grade. Eight raking-vault vomitoria connect the outer gallery to the first praecinctio. The surface aisles continue to the higher tiers. |

## Evidence and limits

The published inventory of 11 concentric walls and 64 radial walls and its descriptions of annular vaults, raking vaults and vomitoria are recorded under `DOCUMENTED`. The file also has separate `INFERRED`, `ESTIMATED`, `CONJECTURAL` and `UNKNOWN` collections. The active interior solids are all `ESTIMATED`, including wall positions and profiles, row counts and access locations. [Hédi Slim, *AFRICA* 10, pp. 327–334](https://www.inp2020.tn/periodiques/AFRICA10.pdf)

The four arena routes are estimated service passages. The principal axial entrances and survey registration remain unassigned. The 53-object hypogeum schematic remains separately switchable and hidden by default. Its connection to the new arena and circulation remains unresolved.

## Geometry validation

- Reopened in Blender 5.2.3 and checked all 101 active interior mesh objects for closure, manifold edges, winding, and loose or degenerate geometry. Units remain metric with 1 Blender unit per metre.
- Screened 1,088 interior mesh pairs with overlapping bounds. The triangle and interior-point checks found no sampled penetrations deeper than 8 mm. Bearing and butt-joint contacts are part of the assembly.
- Passed 6,504 sampled circulation checks and 200 vault checks. These cover access from all 64 ground-level façade bays into the outer gallery, the four arena service passages, both gallery circuits, all eight vomitoria, the surface stairs and promenades. The narrowest modeled service gate, surface aisle and vomitorium stair are approximately 1.56 m, 1.17 m and 1.92 m, respectively.
- The above-grade interior solids fit inside a separating ellipse that also cleared the validated exterior solids. The grade-level threshold deck reaches the façade datum. The original source file hash and the geometry fingerprint of all 2,304 façade mesh objects matched their pre-assembly values.

[Blender checkpoint](ElJem_Phase12_5_7_Interior_Cavea.blend) · [Byte-identical backup](ElJem_Phase12_5_7_Interior_Cavea_Backup.blend) · [Interior view](Phase12_5_7_Interior_View.png) · [Section view](Phase12_5_7_Section_View.png)

The sectional image cuts through a pair of opposing estimated vomitoria. The cut is confined to the inspection render.

