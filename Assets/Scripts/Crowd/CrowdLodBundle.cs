using UnityEngine;

namespace ElJem.Crowd
{
    /// <summary>
    /// Pre-built 3D LOD asset bundle for a single crowd character template.
    /// Generated in Editor under Resources/ElJemCrowdLODs/<Template>_LOD.asset.
    /// </summary>
    public sealed class CrowdLodBundle : ScriptableObject
    {
        public string templateName;
        public Material lodMaterial;
        public Mesh lod1SkinnedMesh;
        public Mesh lod2StandMesh;
        public Mesh lod2SeatedMesh;
        public Mesh lod2CheerMesh;
    }
}
