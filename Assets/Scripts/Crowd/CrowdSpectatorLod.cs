using UnityEngine;
using UnityEngine.Rendering;

namespace ElJem.Crowd
{
    /// <summary>
    /// Manages 3-tier 3D Level of Detail for a single Roman crowd spectator:
    /// - LOD 0 (Near): Full 3D SkinnedMeshRenderer + normal materials + full animation + shadows
    /// - LOD 1 (Medium): Decimated 1-material 3D SkinnedMeshRenderer + simplified animation, no shadows
    /// - LOD 2 (Far): Decimated 1-material GPU-instanced static 3D mesh, Animator disabled, no shadows
    /// </summary>
    public sealed class CrowdSpectatorLod : MonoBehaviour
    {
        public enum LodTier
        {
            Near = 0,
            Medium = 1,
            Far = 2
        }

        private SkinnedMeshRenderer skinnedRenderer;
        private Mesh lod0Mesh;
        private Material[] lod0Materials;
        private MeshFilter lod2Filter;
        private MeshRenderer lod2Renderer;
        private Animator animator;
        private CrowdLodBundle bundle;
        private bool seated;
        private bool cheering;
        private LodTier currentTier = LodTier.Near;
        private MeshRenderer[] extraRenderers;

        public LodTier CurrentTier => currentTier;
        public Animator Animator => animator;
        public bool IsSeated => seated;

        public void Initialize(SkinnedMeshRenderer smr, Animator anim, CrowdLodBundle lodBundle, bool isSeated, int crowdLayer)
        {
            skinnedRenderer = smr;
            animator = anim;
            bundle = lodBundle;
            seated = isSeated;

            if (crowdLayer >= 0)
                SetLayerRecursive(gameObject, crowdLayer);

            if (skinnedRenderer != null)
            {
                lod0Mesh = skinnedRenderer.sharedMesh;
                lod0Materials = skinnedRenderer.sharedMaterials;
                skinnedRenderer.updateWhenOffscreen = false;
            }

            // Cache any auxiliary MeshRenderers (hats, props, water jars) so Medium/Far hides them cleanly.
            var allMrs = GetComponentsInChildren<MeshRenderer>(true);
            if (allMrs != null && allMrs.Length > 0)
                extraRenderers = allMrs;

            if (bundle != null && bundle.lodMaterial != null)
            {
                var lod2Go = new GameObject("LOD2_Static3D");
                lod2Go.transform.SetParent(transform, false);
                if (crowdLayer >= 0)
                    lod2Go.layer = crowdLayer;

                lod2Filter = lod2Go.AddComponent<MeshFilter>();
                lod2Filter.sharedMesh = seated
                    ? (bundle.lod2SeatedMesh != null ? bundle.lod2SeatedMesh : bundle.lod2StandMesh)
                    : bundle.lod2StandMesh;

                lod2Renderer = lod2Go.AddComponent<MeshRenderer>();
                lod2Renderer.sharedMaterial = bundle.lodMaterial;
                lod2Renderer.shadowCastingMode = ShadowCastingMode.Off;
                lod2Renderer.receiveShadows = true;
                lod2Go.SetActive(false);
            }

            ApplyTier(LodTier.Far, force: true);
        }

        public void ApplyTier(LodTier tier, bool force = false)
        {
            if (!force && currentTier == tier)
                return;

            currentTier = tier;

            switch (tier)
            {
                case LodTier.Near:
                    if (lod2Renderer != null) lod2Renderer.gameObject.SetActive(false);
                    if (skinnedRenderer != null)
                    {
                        skinnedRenderer.enabled = true;
                        if (lod0Mesh != null) skinnedRenderer.sharedMesh = lod0Mesh;
                        if (lod0Materials != null) skinnedRenderer.sharedMaterials = lod0Materials;
                        skinnedRenderer.shadowCastingMode = ShadowCastingMode.On;
                        skinnedRenderer.quality = SkinQuality.Auto;
                    }
                    SetExtraRenderersVisible(true, castShadows: true);
                    if (animator != null)
                    {
                        animator.enabled = true;
                        animator.cullingMode = AnimatorCullingMode.CullCompletely;
                    }
                    break;

                case LodTier.Medium:
                    if (lod2Renderer != null) lod2Renderer.gameObject.SetActive(false);
                    if (skinnedRenderer != null)
                    {
                        skinnedRenderer.enabled = true;
                        if (bundle != null && bundle.lod1SkinnedMesh != null && bundle.lodMaterial != null)
                        {
                            skinnedRenderer.sharedMesh = bundle.lod1SkinnedMesh;
                            skinnedRenderer.sharedMaterials = new[] { bundle.lodMaterial };
                        }
                        else if (lod0Mesh != null)
                        {
                            skinnedRenderer.sharedMesh = lod0Mesh;
                            if (lod0Materials != null) skinnedRenderer.sharedMaterials = lod0Materials;
                        }
                        skinnedRenderer.shadowCastingMode = ShadowCastingMode.Off;
                        skinnedRenderer.quality = SkinQuality.Bone2;
                    }
                    SetExtraRenderersVisible(false, castShadows: false);
                    if (animator != null)
                    {
                        animator.enabled = true;
                        animator.cullingMode = AnimatorCullingMode.CullCompletely;
                    }
                    break;

                case LodTier.Far:
                    if (bundle != null && lod2Renderer != null && lod2Filter != null && lod2Filter.sharedMesh != null)
                    {
                        if (skinnedRenderer != null) skinnedRenderer.enabled = false;
                        if (animator != null) animator.enabled = false;
                        SetExtraRenderersVisible(false, castShadows: false);
                        lod2Renderer.gameObject.SetActive(true);
                        UpdateFarPoseMesh();
                    }
                    else
                    {
                        // Fallback if bundle missing: keep LOD1/LOD0 without shadows & cull completely.
                        if (skinnedRenderer != null)
                        {
                            skinnedRenderer.enabled = true;
                            skinnedRenderer.shadowCastingMode = ShadowCastingMode.Off;
                        }
                        if (animator != null) animator.enabled = false;
                    }
                    break;
            }
        }

        public void SetFarCheering(bool isCheering)
        {
            if (cheering == isCheering)
                return;
            cheering = isCheering;
            if (currentTier == LodTier.Far)
                UpdateFarPoseMesh();
        }

        private void UpdateFarPoseMesh()
        {
            if (lod2Filter == null || bundle == null)
                return;

            if (seated)
            {
                lod2Filter.sharedMesh = cheering && bundle.lod2CheerMesh != null
                    ? bundle.lod2CheerMesh
                    : (bundle.lod2SeatedMesh != null ? bundle.lod2SeatedMesh : bundle.lod2StandMesh);
            }
            else
            {
                lod2Filter.sharedMesh = cheering && bundle.lod2CheerMesh != null
                    ? bundle.lod2CheerMesh
                    : bundle.lod2StandMesh;
            }
        }

        private void SetExtraRenderersVisible(bool visible, bool castShadows)
        {
            if (extraRenderers == null)
                return;
            for (int i = 0; i < extraRenderers.Length; i++)
            {
                var r = extraRenderers[i];
                if (r == null || r == lod2Renderer) continue;
                r.enabled = visible;
                r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
        }

        private static void SetLayerRecursive(GameObject root, int layer)
        {
            root.layer = layer;
            foreach (Transform child in root.transform)
                SetLayerRecursive(child.gameObject, layer);
        }
    }
}
