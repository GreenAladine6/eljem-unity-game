using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ElJem
{
    public static class ElJemGeometry
    {
        private static readonly HashSet<string> Categories = new HashSet<string>
        {
            "Exterior", "Arena", "Cavea", "Galleries", "Stairs", "Underground", "Studies"
        };

        private sealed class Part
        {
            public MeshFilter filter;
            public string category;
            public string region;
            public bool structural;
        }

        public static WalkDestination[] Build(ElJemSite site, out Transform studies)
        {
            string model = site.presentDay ? "PresentDay_ElJem" : "Roman_ElJem";
            GameObject asset = Resources.Load<GameObject>("ElJemModels/" + model);
            Material palette = Resources.Load<Material>("ElJemMaterials/ElJem_Palette");
            if (asset == null || palette == null)
                throw new InvalidOperationException("Missing model or palette for " + model);

            GameObject imported = Object.Instantiate(asset, site.transform, false);
            imported.SetActive(false);
            try
            {
                var markers = imported.GetComponentsInChildren<Transform>(true)
                    .Where(t => t.name.StartsWith("Explore__", StringComparison.Ordinal) ||
                                t.name.StartsWith("ExploreLook__", StringComparison.Ordinal))
                    .ToDictionary(t => t.name, t => t, StringComparer.Ordinal);
                float metre = Vector3.Distance(markers["Explore__Arena"].position, markers["ExploreLook__Arena"].position);
                if (metre < .0001f)
                    throw new InvalidOperationException("The imported metre scale is invalid.");
                if (Mathf.Abs(metre - 1f) > .001f)
                    imported.transform.localScale /= metre;

                Matrix4x4 worldToSite = site.transform.worldToLocalMatrix;
                var destinations = ReadDestinations(markers, worldToSite, site.presentDay);
                if (Mathf.Abs(destinations[2].floor.y - destinations[0].floor.y + 4f) > .04f)
                    throw new InvalidOperationException("FBX vertical axis or metre scale is inconsistent.");

                var categories = new Dictionary<string, Transform>(StringComparer.Ordinal);
                var allParts = imported.GetComponentsInChildren<MeshFilter>(true)
                    .Where(filter => filter.sharedMesh != null)
                    .Select(filter => GetPart(filter, site.presentDay))
                    .OrderBy(part => part.category)
                    .ThenBy(part => part.region)
                    .ToList();
                var projectionBounds = BuildProjectionBounds(allParts, worldToSite);
                var categoryMaterials = new Dictionary<string, Material>(StringComparer.Ordinal);
                foreach (var region in allParts.GroupBy(part => (part.category, part.region)))
                {
                    string category = region.Key.category;
                    if (!categories.TryGetValue(category, out Transform parent))
                    {
                        parent = Group(category, site.transform);
                        categories.Add(category, parent);
                    }
                    if (region.Key.region.Length > 0)
                        parent = Group(region.Key.region, parent);
                    Material regionMaterial = palette;
                    if (site.presentDay)
                    {
                        string photoGroup = PhotoGroupKey(category, region.Key.region);
                        if (!categoryMaterials.TryGetValue(photoGroup, out regionMaterial))
                        {
                            regionMaterial = new Material(palette)
                            {
                                name = "Present-day photo projection · " + photoGroup
                            };
                            Texture2D photo = Resources.Load<Texture2D>("ElJemMaterials/" +
                                PhotoForCategory(category, region.Key.region));
                            if (photo != null && palette.HasProperty("_PresentPhoto"))
                            {
                                regionMaterial.SetTexture("_PresentPhoto", photo);
                                ConfigurePhotoProjection(regionMaterial, photo, category, region.Key.region,
                                                         projectionBounds[photoGroup],
                                                         site.transform, destinations);
                            }
                            site.OwnRuntimePalette(regionMaterial);
                            categoryMaterials.Add(photoGroup, regionMaterial);
                        }
                    }

                    BuildRegion(parent, region.ToArray(), regionMaterial, worldToSite, site.presentDay);
                }
                categories.TryGetValue("Studies", out studies);
                return destinations;
            }
            finally
            {
                imported.transform.SetParent(null, true);
                if (Application.isPlaying)
                    Object.Destroy(imported);
                else
                    Object.DestroyImmediate(imported);
            }
        }

        private static WalkDestination[] ReadDestinations(Dictionary<string, Transform> markers,
                                                          Matrix4x4 worldToSite, bool present)
        {
            var keys = present
                ? new[] { "Arena", "Galleries", "Underground", "Stair_Study", "Vault_Study" }
                : new[] { "Arena", "Galleries", "Underground" };
            var labels = new[] { "Arena", "Galleries", "Underground", "Photographed stair study", "Photographed vault study" };
            var result = new WalkDestination[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                Vector3 floor = worldToSite.MultiplyPoint3x4(markers["Explore__" + keys[i]].position);
                Vector3 target = worldToSite.MultiplyPoint3x4(markers["ExploreLook__" + keys[i]].position);
                result[i] = new WalkDestination
                {
                    name = labels[i],
                    floor = floor,
                    facing = (target - floor).normalized,
                    studyGroup = i >= 3 ? keys[i] : null
                };
            }
            return result;
        }

        private static string PhotoForCategory(string category, string region)
        {
            if (category == "Arena")
                return "PresentDay_ArenaSandPhotoTile";
            return "PresentDay_Stone_Crop";
        }

        private static string PhotoGroupKey(string category, string region)
        {
            return category == "Studies" ? category + ":" + region : category;
        }

        private static Dictionary<string, Bounds> BuildProjectionBounds(List<Part> parts, Matrix4x4 worldToSite)
        {
            var boundsByCategory = new Dictionary<string, Bounds>(StringComparer.Ordinal);
            foreach (Part part in parts)
            {
                string key = PhotoGroupKey(part.category, part.region);
                Mesh mesh = part.filter.sharedMesh;
                Matrix4x4 toSite = worldToSite * part.filter.transform.localToWorldMatrix;
                Bounds source = mesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 local = source.center + Vector3.Scale(source.extents, new Vector3(
                        (corner & 1) == 0 ? -1f : 1f,
                        (corner & 2) == 0 ? -1f : 1f,
                        (corner & 4) == 0 ? -1f : 1f));
                    Vector3 point = toSite.MultiplyPoint3x4(local);
                    if (boundsByCategory.TryGetValue(key, out Bounds bounds))
                    {
                        bounds.Encapsulate(point);
                        boundsByCategory[key] = bounds;
                    }
                    else boundsByCategory.Add(key, new Bounds(point, Vector3.zero));
                }
            }
            return boundsByCategory;
        }

        private static void ConfigurePhotoProjection(Material material, Texture2D photo, string category,
                                                      string region, Bounds localBounds, Transform site,
                                                      WalkDestination[] destinations)
        {
            string projectionStyle = category == "Studies"
                ? (region.IndexOf("Vault", StringComparison.OrdinalIgnoreCase) >= 0 ? "Underground" : "Stairs")
                : category;
            material.SetFloat("_PhotoMode", 0f);
            material.SetFloat("_PhotoFacing", 0f);
            if (projectionStyle == "Arena")
            {
                material.SetFloat("_PhotoStrength", 0.72f);
                material.SetVector("_PhotoTiling", new Vector4(0.095f, 0.095f, 0f, 0f));
                material.SetVector("_PhotoCrop", new Vector4(0f, 0f, 1f, 1f));
                return;
            }

            float strength = projectionStyle == "Underground" ? 0.34f
                           : projectionStyle == "Stairs" ? 0.22f
                           : 0.28f;
            float tiling = projectionStyle == "Underground" ? 0.32f
                         : projectionStyle == "Stairs" ? 0.28f
                         : 0.22f;
            material.SetFloat("_PhotoStrength", strength);
            material.SetVector("_PhotoTiling", new Vector4(tiling, tiling, 0f, 0f));
            material.SetVector("_PhotoCrop", new Vector4(0.04f, 0.04f, 0.92f, 0.92f));
        }

        private static Vector3 ProjectionNormal(string category, Vector3 center, WalkDestination[] destinations)
        {
            Vector3 normal;
            switch (category)
            {
                case "Exterior":
                    normal = destinations.Length > 1 ? destinations[1].floor - center : Vector3.forward;
                    break;
                case "Cavea":
                    normal = destinations.Length > 0 ? -destinations[0].facing : Vector3.forward;
                    break;
                case "Galleries":
                case "Stairs":
                case "Studies":
                    normal = destinations.Length > 1 ? -destinations[1].facing : Vector3.forward;
                    break;
                case "Underground":
                    normal = destinations.Length > 2 ? -destinations[2].facing : Vector3.forward;
                    break;
                default:
                    normal = Vector3.forward;
                    break;
            }
            normal.y = 0f;
            if (normal.sqrMagnitude < 0.001f) normal = Vector3.forward;
            return normal.normalized;
        }

        private static Rect CropForCategory(string category)
        {
            switch (category)
            {
                case "Exterior": return new Rect(0.02f, 0.15f, 0.96f, 0.64f);
                case "Cavea": return new Rect(0.02f, 0.14f, 0.96f, 0.69f);
                case "Galleries": return new Rect(0.04f, 0.08f, 0.92f, 0.86f);
                case "Stairs": return new Rect(0.06f, 0.08f, 0.88f, 0.86f);
                case "Underground": return new Rect(0.04f, 0.10f, 0.92f, 0.84f);
                case "Studies": return new Rect(0.06f, 0.08f, 0.88f, 0.86f);
                default: return new Rect(0f, 0f, 1f, 1f);
            }
        }

        private static Part GetPart(MeshFilter filter, bool present)
        {
            Transform node = filter.transform;
            string region = "";
            while (node != null && !Categories.Contains(node.name))
            {
                if (node.name.StartsWith("Sector_", StringComparison.Ordinal) ||
                    node.name == "Stair_Study" || node.name == "Vault_Study")
                    region = node.name;
                node = node.parent;
            }
            if (node == null)
                throw new InvalidOperationException("Missing architectural group for " + filter.name);
            bool structural = node.name != "Exterior" || ExteriorStructure(filter.name, present);
            return new Part { filter = filter, category = node.name, region = region, structural = structural };
        }

        private static bool ExteriorStructure(string name, bool present)
        {
            if (present)
                return !name.StartsWith("PD Exterior", StringComparison.Ordinal);

            return name.Contains("Piers_Ashlar") || name.Contains("Spandrel_Masonry") ||
                   name.Contains("Arch_17_Radial") || name.Contains("Entablature_Cornice");
        }

        private static void BuildRegion(Transform parent, Part[] parts, Material material, Matrix4x4 worldToSite,
                                        bool presentDay)
        {
            Mesh nearBase = Combine(parts, parent.name + " · scan base", worldToSite);
            if (presentDay && parts[0].category == "Arena")
            {
                Mesh carved = CarveRectHoleXZ(nearBase, -14.2f, 15.6f, -1.85f, 1.85f);
                if (Application.isPlaying) Object.Destroy(nearBase);
                else Object.DestroyImmediate(nearBase);
                nearBase = carved;
            }
            bool scanDetail = false;
            Mesh near = nearBase;
            if (scanDetail)
            {
                if (Application.isPlaying) Object.Destroy(nearBase);
                else Object.DestroyImmediate(nearBase);
            }
            MeshRenderer nearRenderer = Renderer(parent, "Architecture", near, material);
            if (!presentDay && parts[0].category == "Underground")
                nearRenderer.shadowCastingMode = ShadowCastingMode.Off;
            Part[] structure = parts.Where(part => part.structural).ToArray();
            if (structure.Length == 0)
                return;

            bool exteriorLod = parts[0].category == "Exterior" && structure.Length < parts.Length;
            Mesh collision = (scanDetail || structure.Length != parts.Length) && !(presentDay && parts[0].category == "Arena")
                ? Combine(structure, parent.name + " · structure", worldToSite)
                : near;
            var collider = parent.gameObject.AddComponent<MeshCollider>();
            collider.cookingOptions = MeshColliderCookingOptions.CookForFasterSimulation |
                                      MeshColliderCookingOptions.EnableMeshCleaning |
                                      MeshColliderCookingOptions.WeldColocatedVertices |
                                      MeshColliderCookingOptions.UseFastMidphase;
            collider.sharedMesh = collision;

            if (exteriorLod)
            {
                MeshRenderer farRenderer = Renderer(parent, "Distant masonry", collision, material);
                var lod = parent.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[]
                {
                    new LOD(.14f, new Renderer[] { nearRenderer }),
                    new LOD(.001f, new Renderer[] { farRenderer })
                });
                lod.RecalculateBounds();
            }
        }

        private static Mesh CarveRectHoleXZ(Mesh source, float minX, float maxX, float minZ, float maxZ)
        {
            Vector3[] srcVerts = source.vertices;
            Vector3[] srcNorms = source.normals.Length == srcVerts.Length ? source.normals : null;
            Vector2[] srcUvs = source.uv.Length == srcVerts.Length ? source.uv : null;
            int[] srcTris = source.GetIndices(0);

            var outVerts = new List<Vector3>(srcVerts.Length + 64);
            var outNorms = new List<Vector3>(srcVerts.Length + 64);
            var outUvs = new List<Vector2>(srcVerts.Length + 64);
            var outTris = new List<int>(srcTris.Length + 128);

            void EmitTri(Vector3 va, Vector3 vb, Vector3 vc, Vector3 na, Vector3 nb, Vector3 nc, Vector2 ua, Vector2 ub, Vector2 uc)
            {
                int i = outVerts.Count;
                outVerts.Add(va); outVerts.Add(vb); outVerts.Add(vc);
                outNorms.Add(na); outNorms.Add(nb); outNorms.Add(nc);
                outUvs.Add(ua); outUvs.Add(ub); outUvs.Add(uc);
                outTris.Add(i); outTris.Add(i + 1); outTris.Add(i + 2);
            }

            for (int t = 0; t < srcTris.Length; t += 3)
            {
                int ia = srcTris[t], ib = srcTris[t + 1], ic = srcTris[t + 2];
                Vector3 va = srcVerts[ia], vb = srcVerts[ib], vc = srcVerts[ic];
                Vector3 na = srcNorms != null ? srcNorms[ia] : Vector3.up;
                Vector3 nb = srcNorms != null ? srcNorms[ib] : Vector3.up;
                Vector3 nc = srcNorms != null ? srcNorms[ic] : Vector3.up;
                Vector2 ua = srcUvs != null ? srcUvs[ia] : Vector2.zero;
                Vector2 ub = srcUvs != null ? srcUvs[ib] : Vector2.zero;
                Vector2 uc = srcUvs != null ? srcUvs[ic] : Vector2.zero;

                float triMinY = Mathf.Min(va.y, Mathf.Min(vb.y, vc.y));
                float triMaxY = Mathf.Max(va.y, Mathf.Max(vb.y, vc.y));
                float triMinX = Mathf.Min(va.x, Mathf.Min(vb.x, vc.x));
                float triMaxX = Mathf.Max(va.x, Mathf.Max(vb.x, vc.x));
                float triMinZ = Mathf.Min(va.z, Mathf.Min(vb.z, vc.z));
                float triMaxZ = Mathf.Max(va.z, Mathf.Max(vb.z, vc.z));

                // Only carve floor slabs near y=0 overlapping the hypogeum rectangle
                if (triMaxY < 0.55f && triMinY > -0.55f &&
                    triMaxX > minX && triMinX < maxX &&
                    triMaxZ > minZ && triMinZ < maxZ)
                {
                    ClipTriangleOutsideRectXZ(va, vb, vc, na, nb, nc, ua, ub, uc, minX, maxX, minZ, maxZ, EmitTri);
                }
                else
                {
                    EmitTri(va, vb, vc, na, nb, nc, ua, ub, uc);
                }
            }

            var result = new Mesh { name = source.name + " · hypogeum opening", indexFormat = IndexFormat.UInt32 };
            result.SetVertices(outVerts);
            result.SetNormals(outNorms);
            result.SetUVs(0, outUvs);
            result.SetTriangles(outTris, 0, true);
            result.RecalculateBounds();
            return result;
        }

        private struct ClipVtx
        {
            public Vector3 p;
            public Vector3 n;
            public Vector2 uv;
        }

        private static void ClipTriangleOutsideRectXZ(
            Vector3 va, Vector3 vb, Vector3 vc,
            Vector3 na, Vector3 nb, Vector3 nc,
            Vector2 ua, Vector2 ub, Vector2 uc,
            float minX, float maxX, float minZ, float maxZ,
            Action<Vector3, Vector3, Vector3, Vector3, Vector3, Vector3, Vector2, Vector2, Vector2> emit)
        {
            // Decompose outside-rect into up to 4 disjoint half-plane strips:
            // Strip 1: x <= minX
            // Strip 2: x >= maxX
            // Strip 3: minX <= x <= maxX && z <= minZ
            // Strip 4: minX <= x <= maxX && z >= maxZ
            var basePoly = new List<ClipVtx>(3)
            {
                new ClipVtx { p = va, n = na, uv = ua },
                new ClipVtx { p = vb, n = nb, uv = ub },
                new ClipVtx { p = vc, n = nc, uv = uc }
            };

            EmitClipped(ClipHalfPlane(basePoly, v => v.p.x <= minX, (a, b) => InterpX(a, b, minX)), emit);
            EmitClipped(ClipHalfPlane(basePoly, v => v.p.x >= maxX, (a, b) => InterpX(a, b, maxX)), emit);

            var midX = ClipHalfPlane(basePoly, v => v.p.x >= minX, (a, b) => InterpX(a, b, minX));
            midX = ClipHalfPlane(midX, v => v.p.x <= maxX, (a, b) => InterpX(a, b, maxX));
            if (midX.Count >= 3)
            {
                EmitClipped(ClipHalfPlane(midX, v => v.p.z <= minZ, (a, b) => InterpZ(a, b, minZ)), emit);
                EmitClipped(ClipHalfPlane(midX, v => v.p.z >= maxZ, (a, b) => InterpZ(a, b, maxZ)), emit);
            }
        }

        private static void EmitClipped(List<ClipVtx> poly,
            Action<Vector3, Vector3, Vector3, Vector3, Vector3, Vector3, Vector2, Vector2, Vector2> emit)
        {
            if (poly.Count < 3) return;
            for (int i = 1; i < poly.Count - 1; i++)
                emit(poly[0].p, poly[i].p, poly[i + 1].p, poly[0].n, poly[i].n, poly[i + 1].n, poly[0].uv, poly[i].uv, poly[i + 1].uv);
        }

        private static List<ClipVtx> ClipHalfPlane(List<ClipVtx> poly, Func<ClipVtx, bool> inside, Func<ClipVtx, ClipVtx, ClipVtx> intersect)
        {
            var res = new List<ClipVtx>(poly.Count + 2);
            if (poly.Count == 0) return res;
            ClipVtx prev = poly[poly.Count - 1];
            bool prevIn = inside(prev);
            for (int i = 0; i < poly.Count; i++)
            {
                ClipVtx cur = poly[i];
                bool curIn = inside(cur);
                if (curIn)
                {
                    if (!prevIn) res.Add(intersect(prev, cur));
                    res.Add(cur);
                }
                else if (prevIn)
                {
                    res.Add(intersect(prev, cur));
                }
                prev = cur;
                prevIn = curIn;
            }
            return res;
        }

        private static ClipVtx InterpX(ClipVtx a, ClipVtx b, float x)
        {
            float dx = b.p.x - a.p.x;
            float t = Mathf.Abs(dx) > 1e-6f ? (x - a.p.x) / dx : 0f;
            return new ClipVtx
            {
                p = Vector3.Lerp(a.p, b.p, t),
                n = Vector3.Lerp(a.n, b.n, t).normalized,
                uv = Vector2.Lerp(a.uv, b.uv, t)
            };
        }

        private static ClipVtx InterpZ(ClipVtx a, ClipVtx b, float z)
        {
            float dz = b.p.z - a.p.z;
            float t = Mathf.Abs(dz) > 1e-6f ? (z - a.p.z) / dz : 0f;
            return new ClipVtx
            {
                p = Vector3.Lerp(a.p, b.p, t),
                n = Vector3.Lerp(a.n, b.n, t).normalized,
                uv = Vector2.Lerp(a.uv, b.uv, t)
            };
        }

        private static Mesh Combine(IEnumerable<Part> parts, string name, Matrix4x4 worldToSite)
        {
            var combined = new List<CombineInstance>();
            foreach (Part part in parts)
            {
                Mesh mesh = part.filter.sharedMesh;
                Matrix4x4 relative = worldToSite * part.filter.transform.localToWorldMatrix;
                for (int i = 0; i < mesh.subMeshCount; i++)
                    if (mesh.GetIndexCount(i) > 0)
                        combined.Add(new CombineInstance { mesh = mesh, subMeshIndex = i, transform = relative });
            }
            var result = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            result.CombineMeshes(combined.ToArray(), true, true, false);
            result.RecalculateBounds();
            return result;
        }

        private static Mesh AddPhotogrammetryDetail(Mesh source, int subdivisions, float wear)
        {
            var vertices = source.vertices.ToList();
            var normals = source.normals.Length == source.vertexCount
                ? source.normals.ToList()
                : Enumerable.Repeat(Vector3.up, source.vertexCount).ToList();
            var uv = source.uv.ToList();
            if (uv.Count != vertices.Count)
                uv = vertices.Select(p => new Vector2(p.x, p.z)).ToList();
            var triangles = source.GetIndices(0).ToList();
            var midpointCache = new Dictionary<ulong, int>();

            int Midpoint(int a, int b)
            {
                int low = Mathf.Min(a, b);
                int high = Mathf.Max(a, b);
                ulong key = ((ulong)(uint)low << 32) | (uint)high;
                if (midpointCache.TryGetValue(key, out int found)) return found;
                int index = vertices.Count;
                vertices.Add((vertices[a] + vertices[b]) * 0.5f);
                normals.Add((normals[a] + normals[b]).normalized);
                uv.Add((uv[a] + uv[b]) * 0.5f);
                midpointCache[key] = index;
                return index;
            }

            for (int level = 0; level < subdivisions; level++)
            {
                midpointCache.Clear();
                var refined = new List<int>(triangles.Count * 4);
                for (int i = 0; i < triangles.Count; i += 3)
                {
                    int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                    int ab = Midpoint(a, b), bc = Midpoint(b, c), ca = Midpoint(c, a);
                    refined.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca });
                }
                triangles = refined;
            }

            var detailed = new Mesh
            {
                name = source.name + " · photogrammetry surface",
                indexFormat = IndexFormat.UInt32
            };
            float seed = source.vertexCount * 0.173f;
            for (int i = 0; i < vertices.Count; i++)
            {
                Vector3 p = vertices[i];
                Vector3 n = normals[i].sqrMagnitude > 0.001f ? normals[i].normalized : Vector3.up;
                float coarse = ValueNoise(p * 3.4f + Vector3.one * seed);
                float fine = ValueNoise(p * 13.7f + Vector3.one * (seed + 23.1f));
                float displacement = ((coarse - 0.5f) * 2f * wear) + ((fine - 0.5f) * 0.006f);
                vertices[i] = p + n * displacement;
            }

            detailed.SetVertices(vertices);
            detailed.SetUVs(0, uv);
            detailed.SetTriangles(triangles, 0, true);
            detailed.RecalculateNormals();
            detailed.RecalculateBounds();
            detailed.UploadMeshData(false);
            return detailed;
        }

        private static float ValueNoise(Vector3 position)
        {
            Vector3 cell = new Vector3(Mathf.Floor(position.x), Mathf.Floor(position.y), Mathf.Floor(position.z));
            Vector3 f = new Vector3(Mathf.Repeat(position.x, 1f), Mathf.Repeat(position.y, 1f), Mathf.Repeat(position.z, 1f));
            f = Vector3.Scale(Vector3.Scale(f, f), new Vector3(3f - 2f * f.x, 3f - 2f * f.y, 3f - 2f * f.z));
            float a = Lattice(cell);
            float b = Lattice(cell + Vector3.right);
            float c = Lattice(cell + Vector3.up);
            float d = Lattice(cell + Vector3.right + Vector3.up);
            float e = Lattice(cell + Vector3.forward);
            float g = Lattice(cell + Vector3.right + Vector3.forward);
            float h = Lattice(cell + Vector3.up + Vector3.forward);
            float j = Lattice(cell + Vector3.one);
            float low = Mathf.Lerp(Mathf.Lerp(a, b, f.x), Mathf.Lerp(c, d, f.x), f.y);
            float high = Mathf.Lerp(Mathf.Lerp(e, g, f.x), Mathf.Lerp(h, j, f.x), f.y);
            return Mathf.Lerp(low, high, f.z);
        }

        private static float Lattice(Vector3 p)
        {
            float value = Mathf.Sin(Vector3.Dot(p, new Vector3(127.1f, 311.7f, 74.7f)) + 19.19f) * 43758.5453f;
            return Mathf.Repeat(value, 1f);
        }

        private static MeshRenderer Renderer(Transform parent, string name, Mesh mesh, Material material)
        {
            var root = Group(name, parent).gameObject;
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return renderer;
        }

        private static Transform Group(string name, Transform parent)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }
    }
}
