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
                var parts = imported.GetComponentsInChildren<MeshFilter>(true)
                    .Where(filter => filter.sharedMesh != null)
                    .Select(filter => GetPart(filter, site.presentDay))
                    .OrderBy(part => part.category)
                    .ThenBy(part => part.region);
                foreach (var region in parts.GroupBy(part => (part.category, part.region)))
                {
                    string category = region.Key.category;
                    if (!categories.TryGetValue(category, out Transform parent))
                    {
                        parent = Group(category, site.transform);
                        categories.Add(category, parent);
                    }
                    if (region.Key.region.Length > 0)
                        parent = Group(region.Key.region, parent);
                    BuildRegion(parent, region.ToArray(), palette, worldToSite);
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

        private static void BuildRegion(Transform parent, Part[] parts, Material material, Matrix4x4 worldToSite)
        {
            Mesh near = Combine(parts, parent.name + " · full", worldToSite);
            MeshRenderer nearRenderer = Renderer(parent, "Architecture", near, material);
            Part[] structure = parts.Where(part => part.structural).ToArray();
            if (structure.Length == 0)
                return;

            bool exteriorLod = parts[0].category == "Exterior" && structure.Length < parts.Length;
            Mesh collision = structure.Length == parts.Length ? near : Combine(structure, parent.name + " · structure", worldToSite);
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

        private static MeshRenderer Renderer(Transform parent, string name, Mesh mesh, Material material)
        {
            var root = Group(name, parent).gameObject;
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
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
