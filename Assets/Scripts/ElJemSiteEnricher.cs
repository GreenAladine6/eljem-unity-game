using System.Collections.Generic;
using UnityEngine;

namespace ElJem
{
    /// <summary>
    /// Enriches PresentDay_ElJem with authentic Tunisian archaeological site architecture,
    /// walkable hypogeum access stairs, central viewing bridge, ruined radial limestone piers,
    /// weathered stone blocks, museum interpretation panels, protection barriers, and Mediterranean flora.
    /// </summary>
    public static class ElJemSiteEnricher
    {
        public static void BuildPresentDayEnrichment(Transform root)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (lit == null) return;

            var limestoneLight = CreateStoneMat(lit, new Color(0.75f, 0.66f, 0.53f), 0.12f);
            var limestoneWarm = CreateStoneMat(lit, new Color(0.70f, 0.59f, 0.45f), 0.10f);
            var limestoneWeathered = CreateStoneMat(lit, new Color(0.60f, 0.51f, 0.39f), 0.09f);
            var limestoneShadowed = CreateStoneMat(lit, new Color(0.50f, 0.43f, 0.34f), 0.08f);
            var bronzeMat = CreateStoneMat(lit, new Color(0.28f, 0.22f, 0.16f), 0.42f, 0.45f);
            var timberMat = CreateStoneMat(lit, new Color(0.39f, 0.28f, 0.17f), 0.18f);
            var plaqueMat = CreateStoneMat(lit, new Color(0.14f, 0.12f, 0.10f), 0.22f);
            var barkMat = CreateStoneMat(lit, new Color(0.30f, 0.22f, 0.15f), 0.08f);
            var oliveLeafMat = CreateStoneMat(lit, new Color(0.35f, 0.42f, 0.26f), 0.06f);
            var cypressLeafMat = CreateStoneMat(lit, new Color(0.20f, 0.30f, 0.17f), 0.05f);
            var palmFrondMat = CreateStoneMat(lit, new Color(0.28f, 0.39f, 0.20f), 0.08f);

            var stoneMats = new[] { limestoneLight, limestoneWarm, limestoneWeathered, limestoneShadowed };

            BuildWestEntrancePromenade(root, stoneMats, bronzeMat, plaqueMat);
            BuildHypogeumStaircaseAndBridge(root, stoneMats, timberMat, bronzeMat);
            BuildRuinedRadialPiers(root, stoneMats);
            BuildWeatheredMasonryFragments(root, stoneMats);
            BuildProtectionBarriers(root, limestoneWeathered, timberMat, bronzeMat);
            BuildInterpretationPanels(root, limestoneWarm, bronzeMat, plaqueMat);
            BuildMediterraneanFloraAndBenches(root, barkMat, oliveLeafMat, cypressLeafMat, palmFrondMat, timberMat, limestoneWeathered);
            AddHypogeumFillLights(root);
        }

        private static Material CreateStoneMat(Shader shader, Color color, float smoothness, float metallic = 0f)
        {
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            return mat;
        }

        private static void BuildWestEntrancePromenade(Transform root, Material[] stoneMats, Material bronzeMat, Material plaqueMat)
        {
            var group = new GameObject("West Entrance Promenade").transform;
            group.SetParent(root, false);

            var slabs = new List<CombineInstance>();
            // Clean raised limestone promenade covering the west approach (x = -62 to -31, z = -4)
            for (int ix = 0; ix < 18; ix++)
            {
                float x = -61.5f + ix * 1.75f;
                for (int iz = -1; iz <= 1; iz++)
                {
                    float z = -4.0f + iz * 1.95f;
                    var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    slab.transform.SetParent(group, false);
                    slab.transform.localPosition = new Vector3(x, -0.02f, z);
                    slab.transform.localScale = new Vector3(1.68f, 0.14f, 1.86f);
                    AddCombined(slab, slabs, group, true);
                }
            }

            // Low limestone border curbs along the promenade
            for (int side = -1; side <= 1; side += 2)
            {
                for (int ix = 0; ix < 9; ix++)
                {
                    float x = -60f + ix * 3.4f;
                    var curb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    curb.transform.SetParent(group, false);
                    curb.transform.localPosition = new Vector3(x, 0.16f, -4.0f + side * 3.15f);
                    curb.transform.localScale = new Vector3(3.15f, 0.28f, 0.34f);
                    AddCombined(curb, slabs, group, false);
                }
            }

            // Monumental UNESCO Site Entrance Pylons at x = -49.5 (with solid colliders!)
            for (int side = -1; side <= 1; side += 2)
            {
                float z = -4.0f + side * 3.55f;
                var pylon = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pylon.transform.SetParent(group, false);
                pylon.transform.localPosition = new Vector3(-49.5f, 1.35f, z);
                pylon.transform.localScale = new Vector3(1.05f, 2.7f, 1.05f);
                AddCombined(pylon, slabs, group, true);

                var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cap.transform.SetParent(group, false);
                cap.transform.localPosition = new Vector3(-49.5f, 2.78f, z);
                cap.transform.localScale = new Vector3(1.28f, 0.22f, 1.28f);
                AddCombined(cap, slabs, group, false);
            }

            // Walkable collider for the promenade deck
            var walkDeck = new GameObject("PromenadeWalkCollider");
            walkDeck.transform.SetParent(group, false);
            walkDeck.transform.localPosition = new Vector3(-46.5f, -0.02f, -4.0f);
            var deckCol = walkDeck.AddComponent<BoxCollider>();
            deckCol.size = new Vector3(32f, 0.16f, 6.2f);

            BuildCombinedMesh(group, "West Entrance Limestone Paving", slabs, stoneMats[0], addCollider: false);

            // Welcome Banner / Site Sign on the north entrance pylon
            CreateMuseumSign(group, new Vector3(-48.6f, 0f, -0.35f), Quaternion.Euler(0f, -110f, 0f),
                "AMPHITHEATRE OF EL JEM", "ANCIENT THYSDRUS · c. 238 AD · UNESCO WORLD HERITAGE", stoneMats[1], bronzeMat, plaqueMat);
        }

        private static void BuildHypogeumStaircaseAndBridge(Transform root, Material[] stoneMats, Material timberMat, Material bronzeMat)
        {
            var group = new GameObject("Hypogeum Access & Viewing Bridge").transform;
            group.SetParent(root, false);

            // 1. Walkable staircase from Arena floor (-14.1, 0, 0) down to Hypogeum floor (-5.5, -4.0, 0)
            Vector3 top = new Vector3(-14.1f, 0f, 0f);
            Vector3 bottom = new Vector3(-5.5f, -4.0f, 0f);
            Vector3 span = bottom - top;
            float length = span.magnitude;
            float stairWidth = 3.1f;

            var ramp = new GameObject("HypogeumStairRampCollider");
            ramp.transform.SetParent(group, false);
            ramp.transform.localPosition = (top + bottom) * 0.5f + new Vector3(0f, -0.18f, 0f);
            ramp.transform.localRotation = Quaternion.LookRotation(span.normalized, Vector3.up);
            var rampCol = ramp.AddComponent<BoxCollider>();
            rampCol.size = new Vector3(stairWidth, 0.36f, length + 0.6f);

            // Bottom landing pad joining Underground floor smoothly
            var bottomPad = new GameObject("HypogeumBottomLanding");
            bottomPad.transform.SetParent(group, false);
            bottomPad.transform.localPosition = new Vector3(-5.4f, -4.12f, 0f);
            bottomPad.AddComponent<BoxCollider>().size = new Vector3(2.8f, 0.24f, 3.6f);

            var stairParts = new List<CombineInstance>();
            int steps = 20;
            for (int i = 0; i < steps; i++)
            {
                float t = (i + 0.5f) / steps;
                Vector3 p = Vector3.Lerp(top, bottom, t);
                var step = GameObject.CreatePrimitive(PrimitiveType.Cube);
                step.transform.SetParent(group, false);
                step.transform.localPosition = new Vector3(p.x, p.y - 0.14f, p.z);
                step.transform.localScale = new Vector3((span.x / steps) + 0.16f, 0.28f, stairWidth);
                AddCombined(step, stairParts, group, false);
            }

            // Retaining stone walls along the stairwell sides (z = +-1.85)
            for (int side = -1; side <= 1; side += 2)
            {
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.SetParent(group, false);
                wall.transform.localPosition = new Vector3(-9.8f, -2.0f, side * 1.88f);
                wall.transform.localScale = new Vector3(9.4f, 4.15f, 0.36f);
                AddCombined(wall, stairParts, group, true);
            }

            BuildCombinedMesh(group, "Hypogeum Limestone Stairway", stairParts, stoneMats[2], addCollider: true);

            // 2. Central Archaeological Timber & Steel Viewing Bridge over (0, 0, 0)
            var bridgeParts = new List<CombineInstance>();
            for (int i = -4; i <= 4; i++)
            {
                var plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plank.transform.SetParent(group, false);
                plank.transform.localPosition = new Vector3(i * 0.68f, 0.03f, 0f);
                plank.transform.localScale = new Vector3(0.62f, 0.10f, 4.4f);
                AddCombined(plank, bridgeParts, group, false);
            }
            BuildCombinedMesh(group, "Central Arena Viewing Deck", bridgeParts, timberMat, addCollider: false);

            var bridgeColGo = new GameObject("ViewingDeckCollider");
            bridgeColGo.transform.SetParent(group, false);
            bridgeColGo.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            bridgeColGo.AddComponent<BoxCollider>().size = new Vector3(6.4f, 0.14f, 4.5f);

            // 3. Protective archaeological perimeter railings around the open hypogeum slot
            var railParts = new List<CombineInstance>();
            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * 1.92f;
                // Posts from x=-14 to x=15.5, skipping central viewing bridge [-2.6, 2.6]
                for (float x = -14.0f; x <= 15.6f; x += 2.4f)
                {
                    if (Mathf.Abs(x) < 2.5f) continue;
                    var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    post.transform.SetParent(group, false);
                    post.transform.localPosition = new Vector3(x, 0.48f, z);
                    post.transform.localScale = new Vector3(0.08f, 0.48f, 0.08f);
                    AddCombined(post, railParts, group, false);
                }

                // West rail segment (-14.2 to -3.0) and East rail segment (3.0 to 15.6)
                AddRailBar(group, railParts, -8.6f, 0.88f, z, 11.4f, 0.05f, 0.05f);
                AddRailBar(group, railParts, -8.6f, 0.46f, z, 11.4f, 0.04f, 0.04f);
                AddRailBar(group, railParts, 9.3f, 0.88f, z, 12.8f, 0.05f, 0.05f);
                AddRailBar(group, railParts, 9.3f, 0.46f, z, 12.8f, 0.04f, 0.04f);
            }
            // East end cap rail at x = 15.65
            for (int i = -1; i <= 1; i++)
            {
                var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                post.transform.SetParent(group, false);
                post.transform.localPosition = new Vector3(15.65f, 0.48f, i * 1.2f);
                post.transform.localScale = new Vector3(0.08f, 0.48f, 0.08f);
                AddCombined(post, railParts, group, false);
            }
            AddRailBar(group, railParts, 15.65f, 0.88f, 0f, 0.05f, 0.05f, 3.85f);
            BuildCombinedMesh(group, "Hypogeum Guard Railings", railParts, bronzeMat, addCollider: true);
        }

        private static void AddRailBar(Transform group, List<CombineInstance> into, float x, float y, float z, float sx, float sy, float sz)
        {
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.transform.SetParent(group, false);
            bar.transform.localPosition = new Vector3(x, y, z);
            bar.transform.localScale = new Vector3(sx, sy, sz);
            AddCombined(bar, into, group, false);
        }

        private static void BuildRuinedRadialPiers(Transform root, Material[] stoneMats)
        {
            var group = new GameObject("Ruined Radial Masonry Piers").transform;
            group.SetParent(root, false);

            var pierPartsA = new List<CombineInstance>();
            var pierPartsB = new List<CombineInstance>();

            // Place authentic stepped radial piers & broken masonry stubs in the ruined NW, W, N, NE sectors
            // carefully matching El Jem's elliptical plan (a=66m, b=54m) while keeping West Entrance (174..198 deg) open.
            for (int i = 0; i < 48; i++)
            {
                float deg = i * (360f / 48f);
                // Skip standing SE/S/SW facade (215..335 deg) and rebuilt North Cavea (55..125 deg) and West Entrance path (174..198 deg)
                if ((deg >= 210f && deg <= 338f) || (deg >= 54f && deg <= 126f) || (deg >= 173f && deg <= 199f))
                    continue;

                float rad = deg * Mathf.Deg2Rad;
                float cos = Mathf.Cos(rad);
                float sin = Mathf.Sin(rad);
                Vector3 outward = new Vector3(cos, 0f, sin).normalized;
                Quaternion rot = Quaternion.LookRotation(outward, Vector3.up);

                // Outer ring pier stub (a=64, b=52)
                Vector3 outerPos = new Vector3(cos * 64f, 0f, sin * 52f);
                float outerH = 1.6f + ((i * 7) % 5) * 0.85f;
                if (deg > 130f && deg < 172f) outerH += 1.4f; // taller preserved piers near NW breach
                AddSteppedPier(group, (i % 2 == 0) ? pierPartsA : pierPartsB, outerPos, rot, 2.3f, outerH, 2.6f, i);

                // Inner radial rib wall stub (a=51, b=40)
                Vector3 innerPos = new Vector3(cos * 51f, 0f, sin * 40f);
                float innerH = 1.1f + ((i * 11) % 4) * 0.7f;
                AddSteppedPier(group, (i % 2 == 1) ? pierPartsA : pierPartsB, innerPos, rot, 1.85f, innerH, 3.8f, i + 3);
            }

            BuildCombinedMesh(group, "Outer Ruined Ashlar Piers", pierPartsA, stoneMats[1], addCollider: true);
            BuildCombinedMesh(group, "Inner Eroded Radial Masonry", pierPartsB, stoneMats[2], addCollider: true);
        }

        private static void AddSteppedPier(Transform group, List<CombineInstance> into, Vector3 basePos, Quaternion rot, float w, float h, float d, int seed)
        {
            // Plinth footing
            var plinth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plinth.transform.SetParent(group, false);
            plinth.transform.localPosition = basePos + Vector3.up * 0.25f;
            plinth.transform.localRotation = rot;
            plinth.transform.localScale = new Vector3(w + 0.35f, 0.5f, d + 0.35f);
            AddCombined(plinth, into, group, false);

            // Main masonry shaft
            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shaft.transform.SetParent(group, false);
            shaft.transform.localPosition = basePos + Vector3.up * (0.5f + h * 0.5f);
            shaft.transform.localRotation = rot;
            shaft.transform.localScale = new Vector3(w, h, d);
            AddCombined(shaft, into, group, false);

            // Eroded upper step course
            if (seed % 3 != 0)
            {
                var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cap.transform.SetParent(group, false);
                cap.transform.localPosition = basePos + Vector3.up * (0.5f + h + 0.32f) + (rot * new Vector3(0f, 0f, (seed % 2 == 0 ? 0.3f : -0.3f)));
                cap.transform.localRotation = rot;
                cap.transform.localScale = new Vector3(w * 0.78f, 0.64f, d * 0.62f);
                AddCombined(cap, into, group, false);
            }
        }

        private static void BuildWeatheredMasonryFragments(Transform root, Material[] stoneMats)
        {
            var group = new GameObject("Archaeological Stone Fragments").transform;
            group.SetParent(root, false);
            var blocks = new List<CombineInstance>();
            var drums = new List<CombineInstance>();

            // Curated perimeter clusters of fallen ashlar blocks, cornice fragments, and fluted drum remnants
            Vector3[] blockClusters =
            {
                new Vector3(-39f, 0f, -15f), new Vector3(-34f, 0f, 12f), new Vector3(-28f, 0f, 22f),
                new Vector3(32f, 0f, 18f), new Vector3(44f, 0f, -8f), new Vector3(36f, 0f, -26f),
                new Vector3(-18f, 0f, -43f), new Vector3(14f, 0f, -44f), new Vector3(29f, 0f, 34f)
            };

            for (int c = 0; c < blockClusters.Length; c++)
            {
                Vector3 center = blockClusters[c];
                for (int b = 0; b < 4; b++)
                {
                    float angle = (c * 53f + b * 88f) * Mathf.Deg2Rad;
                    Vector3 pos = center + new Vector3(Mathf.Cos(angle) * (0.9f + b * 0.45f), 0.24f, Mathf.Sin(angle) * (0.9f + b * 0.45f));
                    var blk = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    blk.transform.SetParent(group, false);
                    blk.transform.localPosition = pos;
                    blk.transform.localRotation = Quaternion.Euler(0f, c * 31f + b * 47f, (b == 2 ? 6f : 0f));
                    blk.transform.localScale = new Vector3(1.1f + (b % 2) * 0.45f, 0.48f + (b % 3) * 0.14f, 0.72f + (c % 2) * 0.25f);
                    AddCombined(blk, blocks, group, false);
                }

                if (c % 2 == 0)
                {
                    var drum = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    drum.transform.SetParent(group, false);
                    drum.transform.localPosition = center + new Vector3(1.3f, 0.34f, -0.7f);
                    drum.transform.localRotation = Quaternion.Euler(86f, c * 40f, 0f);
                    drum.transform.localScale = new Vector3(0.62f, 0.55f, 0.62f);
                    AddCombined(drum, drums, group, false);
                }
            }

            BuildCombinedMesh(group, "Weathered Stone Blocks", blocks, stoneMats[2], addCollider: true);
            BuildCombinedMesh(group, "Fallen Column Drums", drums, stoneMats[0], addCollider: true);
        }

        private static void BuildProtectionBarriers(Transform root, Material stoneMat, Material timberMat, Material bronzeMat)
        {
            var group = new GameObject("Archaeological Protection Barriers").transform;
            group.SetParent(root, false);
            var woodParts = new List<CombineInstance>();
            var postParts = new List<CombineInstance>();

            // Low wooden rope/rail barriers framing delicate masonry zones in the exterior & arena edge
            Vector3[] barrierStarts =
            {
                new Vector3(-31f, 0f, -15.5f),
                new Vector3(18f, 0f, -17.5f),
                new Vector3(-35f, 0f, 15.5f),
                new Vector3(26f, 0f, 15.0f)
            };
            Vector3[] barrierDirs =
            {
                new Vector3(1f, 0f, -0.35f).normalized,
                new Vector3(0.9f, 0f, 0.42f).normalized,
                new Vector3(0.6f, 0f, 0.8f).normalized,
                new Vector3(0.75f, 0f, -0.65f).normalized
            };

            for (int b = 0; b < barrierStarts.Length; b++)
            {
                Vector3 s = barrierStarts[b];
                Vector3 d = barrierDirs[b];
                for (int p = 0; p < 4; p++)
                {
                    Vector3 pos = s + d * (p * 2.2f);
                    var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    post.transform.SetParent(group, false);
                    post.transform.localPosition = pos + Vector3.up * 0.42f;
                    post.transform.localScale = new Vector3(0.09f, 0.42f, 0.09f);
                    AddCombined(post, postParts, group, false);
                }
                var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rail.transform.SetParent(group, false);
                rail.transform.localPosition = s + d * 3.3f + Vector3.up * 0.72f;
                rail.transform.localRotation = Quaternion.LookRotation(d, Vector3.up);
                rail.transform.localScale = new Vector3(0.07f, 0.07f, 6.7f);
                AddCombined(rail, woodParts, group, false);
            }

            BuildCombinedMesh(group, "Barrier Posts", postParts, stoneMat, addCollider: true);
            BuildCombinedMesh(group, "Barrier Rails", woodParts, timberMat, addCollider: true);
        }

        private static void BuildInterpretationPanels(Transform root, Material stoneMat, Material bronzeMat, Material plaqueMat)
        {
            var group = new GameObject("Museum Interpretation Panels").transform;
            group.SetParent(root, false);

            var specs = new (Vector3 pos, float yaw, string title, string sub)[]
            {
                (new Vector3(-37.8f, 0f, -7.8f), 145f, "WEST MONUMENTAL ENTRANCE", "Thysdrus · Built c. 238 AD"),
                (new Vector3(-24.5f, 0f, -8.5f), 160f, "TRAVERTINE & LIMESTONE", "Quarried locally at Salakta"),
                (new Vector3(-11.5f, 0f, -16.2f), 25f, "ARCHED GALLERIES & CIRCULATION", "64 Radial Bays · 3 Storeys"),
                (new Vector3(1.8f, 4.95f, 23.6f), 185f, "THE CAVEA SEATING TIERS", "Capacity c. 30,000 Spectators"),
                (new Vector3(-9.5f, 0f, 3.2f), 155f, "THE CENTRAL ARENA", "65m × 39m Elliptical Sand Floor"),
                (new Vector3(-2.5f, -4.0f, 1.55f), 180f, "THE HYPOGEUM GALLERIES", "Subterranean Service Corridors"),
                (new Vector3(15.2f, 0f, -4.2f), -125f, "CONSERVATION & LEGACY", "UNESCO World Heritage Site 1979"),
                (new Vector3(-15.5f, 0f, -31.5f), 35f, "SOUTHERN STANDING FACADE", "30-Metre Surviving Elevation")
            };

            foreach (var s in specs)
            {
                CreateMuseumSign(group, s.pos, Quaternion.Euler(0f, s.yaw, 0f), s.title, s.sub, stoneMat, bronzeMat, plaqueMat);
            }
        }

        private static void CreateMuseumSign(Transform parent, Vector3 pos, Quaternion rot, string title, string subtitle,
            Material stoneMat, Material bronzeMat, Material plaqueMat)
        {
            var sign = new GameObject("MuseumSign_" + title);
            sign.transform.SetParent(parent, false);
            sign.transform.localPosition = pos;
            sign.transform.localRotation = rot;

            var basePlinth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            basePlinth.transform.SetParent(sign.transform, false);
            basePlinth.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            basePlinth.transform.localScale = new Vector3(1.1f, 0.24f, 0.5f);
            basePlinth.GetComponent<Renderer>().sharedMaterial = stoneMat;

            for (int side = -1; side <= 1; side += 2)
            {
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                DestroyCollider(leg);
                leg.transform.SetParent(sign.transform, false);
                leg.transform.localPosition = new Vector3(side * 0.42f, 0.62f, 0f);
                leg.transform.localScale = new Vector3(0.06f, 0.48f, 0.06f);
                leg.GetComponent<Renderer>().sharedMaterial = bronzeMat;
            }

            var boardPivot = new GameObject("PlaquePivot").transform;
            boardPivot.SetParent(sign.transform, false);
            boardPivot.localPosition = new Vector3(0f, 1.12f, 0f);
            boardPivot.localRotation = Quaternion.Euler(-22f, 0f, 0f);

            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.transform.SetParent(boardPivot, false);
            board.transform.localScale = new Vector3(1.24f, 0.66f, 0.06f);
            board.GetComponent<Renderer>().sharedMaterial = plaqueMat;

            var textGo = new GameObject("SignText");
            textGo.transform.SetParent(boardPivot, false);
            textGo.transform.localPosition = new Vector3(0f, 0f, -0.036f);
            var tm = textGo.AddComponent<TextMesh>();
            tm.text = $"{title}\n{subtitle}";
            tm.fontSize = 42;
            tm.characterSize = 0.0082f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.96f, 0.86f, 0.60f, 1f);
        }

        private static void BuildMediterraneanFloraAndBenches(Transform root, Material barkMat, Material oliveMat,
            Material cypressMat, Material palmMat, Material timberMat, Material stoneMat)
        {
            var group = new GameObject("Tunisian Mediterranean Surroundings").transform;
            group.SetParent(root, false);

            var trunks = new List<CombineInstance>();
            var oliveCanopies = new List<CombineInstance>();
            var cypressCanopies = new List<CombineInstance>();
            var palmFronds = new List<CombineInstance>();
            var benchWood = new List<CombineInstance>();
            var benchStone = new List<CombineInstance>();

            // Tall Mediterranean cypresses framing the outer perimeter (far outside arena/walls)
            Vector2[] cypresses =
            {
                new Vector2(-66f, -18f), new Vector2(-65f, 12f), new Vector2(-48f, 38f),
                new Vector2(46f, 38f), new Vector2(68f, 12f), new Vector2(66f, -22f),
                new Vector2(-42f, -52f), new Vector2(38f, -52f)
            };
            foreach (var c in cypresses)
            {
                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.transform.SetParent(group, false);
                trunk.transform.localPosition = new Vector3(c.x, 1.8f, c.y);
                trunk.transform.localScale = new Vector3(0.28f, 1.8f, 0.28f);
                AddCombined(trunk, trunks, group, false);

                for (int tier = 0; tier < 3; tier++)
                {
                    var cone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    cone.transform.SetParent(group, false);
                    cone.transform.localPosition = new Vector3(c.x, 3.2f + tier * 1.4f, c.y);
                    float w = 1.45f - tier * 0.34f;
                    cone.transform.localScale = new Vector3(w, 2.2f - tier * 0.25f, w);
                    AddCombined(cone, cypressCanopies, group, false);
                }
            }

            // Date palms near the outer visitor plaza and NE/SE town edge
            Vector2[] palms =
            {
                new Vector2(-60f, -13f), new Vector2(-56f, 6f), new Vector2(56f, -32f), new Vector2(54f, 26f)
            };
            foreach (var p in palms)
            {
                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.transform.SetParent(group, false);
                trunk.transform.localPosition = new Vector3(p.x, 3.1f, p.y);
                trunk.transform.localScale = new Vector3(0.32f, 3.1f, 0.32f);
                AddCombined(trunk, trunks, group, false);

                for (int f = 0; f < 6; f++)
                {
                    float ang = f * 60f * Mathf.Deg2Rad;
                    var frond = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    frond.transform.SetParent(group, false);
                    frond.transform.localPosition = new Vector3(p.x + Mathf.Cos(ang) * 1.0f, 6.25f, p.y + Mathf.Sin(ang) * 1.0f);
                    frond.transform.localRotation = Quaternion.Euler(20f, -f * 60f + 90f, 0f);
                    frond.transform.localScale = new Vector3(0.45f, 0.08f, 2.1f);
                    AddCombined(frond, palmFronds, group, false);
                }
            }

            // Additional weathered olive trees along outer paths
            Vector2[] extraOlives =
            {
                new Vector2(-46f, 16f), new Vector2(-42f, -22f), new Vector2(45f, 19f), new Vector2(0f, -58f)
            };
            for (int i = 0; i < extraOlives.Length; i++)
            {
                Vector2 o = extraOlives[i];
                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.transform.SetParent(group, false);
                trunk.transform.localPosition = new Vector3(o.x, 1.15f, o.y);
                trunk.transform.localScale = new Vector3(0.36f, 1.15f, 0.36f);
                AddCombined(trunk, trunks, group, false);

                for (int b = 0; b < 4; b++)
                {
                    float a = (b * 90f + i * 27f) * Mathf.Deg2Rad;
                    var canopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    canopy.transform.SetParent(group, false);
                    canopy.transform.localPosition = new Vector3(o.x + Mathf.Cos(a) * 0.7f, 2.4f + (b % 2) * 0.35f, o.y + Mathf.Sin(a) * 0.7f);
                    canopy.transform.localScale = new Vector3(1.55f, 0.95f, 1.45f);
                    AddCombined(canopy, oliveCanopies, group, false);
                }
            }

            // Visitor Benches along the promenade and inner terrace
            var benches = new (Vector3 pos, float yaw)[]
            {
                (new Vector3(-44.5f, 0f, -7.2f), 0f),
                (new Vector3(-39.0f, 0f, -0.8f), 180f),
                (new Vector3(-19.0f, 0f, -15.5f), 25f),
                (new Vector3(12.0f, 0f, -13.5f), -25f)
            };
            foreach (var b in benches)
            {
                Quaternion rot = Quaternion.Euler(0f, b.yaw, 0f);
                for (int leg = -1; leg <= 1; leg += 2)
                {
                    var l = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    l.transform.SetParent(group, false);
                    l.transform.localPosition = b.pos + rot * new Vector3(leg * 0.65f, 0.22f, 0f);
                    l.transform.localRotation = rot;
                    l.transform.localScale = new Vector3(0.16f, 0.44f, 0.46f);
                    AddCombined(l, benchStone, group, false);
                }
                var seat = GameObject.CreatePrimitive(PrimitiveType.Cube);
                seat.transform.SetParent(group, false);
                seat.transform.localPosition = b.pos + Vector3.up * 0.47f;
                seat.transform.localRotation = rot;
                seat.transform.localScale = new Vector3(1.65f, 0.08f, 0.52f);
                AddCombined(seat, benchWood, group, false);
            }

            BuildCombinedMesh(group, "Tunisian Tree Trunks", trunks, barkMat, addCollider: true);
            BuildCombinedMesh(group, "Olive Canopies", oliveCanopies, oliveMat, addCollider: false);
            BuildCombinedMesh(group, "Mediterranean Cypresses", cypressCanopies, cypressMat, addCollider: false);
            BuildCombinedMesh(group, "Date Palm Fronds", palmFronds, palmMat, addCollider: false);
            BuildCombinedMesh(group, "Visitor Bench Planks", benchWood, timberMat, addCollider: true);
            BuildCombinedMesh(group, "Visitor Bench Supports", benchStone, stoneMat, addCollider: true);
        }

        private static void AddHypogeumFillLights(Transform root)
        {
            var lightsRoot = new GameObject("Hypogeum Ambient Lanterns").transform;
            lightsRoot.SetParent(root, false);

            float[] xPositions = { -4.5f, 2.0f, 9.5f, 16.5f };
            foreach (float x in xPositions)
            {
                var go = new GameObject($"HypogeumLight_{x:F0}");
                go.transform.SetParent(lightsRoot, false);
                go.transform.localPosition = new Vector3(x, -1.65f, 0f);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1.0f, 0.82f, 0.56f);
                l.intensity = 3.2f;
                l.range = 11.5f;
                l.shadows = LightShadows.None;
            }
        }

        private static void AddCombined(GameObject source, List<CombineInstance> into, Transform root, bool keepCollider)
        {
            if (!keepCollider) DestroyCollider(source);
            MeshFilter mf = source.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                into.Add(new CombineInstance
                {
                    mesh = mf.sharedMesh,
                    transform = root.worldToLocalMatrix * mf.transform.localToWorldMatrix
                });
            }
            if (keepCollider)
            {
                var r = source.GetComponent<Renderer>();
                if (r != null) Object.Destroy(r);
            }
            else
            {
                Object.Destroy(source);
            }
        }

        private static void DestroyCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
        }

        private static void BuildCombinedMesh(Transform parent, string name, List<CombineInstance> parts, Material mat, bool addCollider)
        {
            if (parts.Count == 0) return;
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            if (addCollider)
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }
    }
}
