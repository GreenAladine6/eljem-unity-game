using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElJem
{
    [Serializable]
    public sealed class WalkDestination
    {
        public string name;
        public Vector3 floor;
        public Vector3 facing;
        public string studyGroup;
    }

    public sealed class ElJemSite : MonoBehaviour
    {
        public bool presentDay;
        [NonSerialized] public WalkDestination[] destinations;
        private Transform studies;
        private readonly List<Material> runtimePalettes = new List<Material>();

        internal void OwnRuntimePalette(Material material)
        {
            if (material != null && !runtimePalettes.Contains(material))
                runtimePalettes.Add(material);
        }

        public void Prepare()
        {
            if (destinations == null)
                destinations = ElJemGeometry.Build(this, out studies);
        }

        public void ShowDestination(WalkDestination place)
        {
            if (studies == null)
                return;

            bool inStudy = !string.IsNullOrEmpty(place.studyGroup);
            foreach (Transform group in transform)
                group.gameObject.SetActive(group == studies ? inStudy : !inStudy);
            if (inStudy)
                foreach (Transform study in studies)
                    study.gameObject.SetActive(study.name == place.studyGroup);
        }

        private void OnDestroy()
        {
            foreach (Material material in runtimePalettes)
            {
                if (Application.isPlaying)
                    Destroy(material);
                else
                    DestroyImmediate(material);
            }
            runtimePalettes.Clear();

            if (destinations == null)
                return;
            var meshes = new HashSet<Mesh>();
            foreach (var filter in GetComponentsInChildren<MeshFilter>(true))
                meshes.Add(filter.sharedMesh);
            foreach (var collider in GetComponentsInChildren<MeshCollider>(true))
                meshes.Add(collider.sharedMesh);
            foreach (Mesh mesh in meshes)
            {
                if (mesh == null || (!mesh.name.Contains(" · ") && !mesh.name.Contains("Olive ") && !mesh.name.Contains("paving") && !mesh.name.Contains("Limestone")))
                    continue;
                if (Application.isPlaying)
                    Destroy(mesh);
                else
                    DestroyImmediate(mesh);
            }
        }

        public string Title => presentDay ? "Present day" : "Roman period";

        public string Description => presentDay
            ? "Surviving masonry, restored seating and the photographed underground aisle. The stair and vault studies have unverified site positions."
            : "The reconstructed Roman amphitheatre, with a complete arena and cavea, annular galleries, and a modeled hypogeum.";
    }
}
