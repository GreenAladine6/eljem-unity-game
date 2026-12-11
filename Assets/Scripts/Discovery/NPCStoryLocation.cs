using UnityEngine;
using ElJem.Characters.Dialogue;
using ElJem.Characters.Interaction;

namespace ElJem.Discovery
{
    /// <summary>
    /// Attached to storytelling NPCs in PresentDay_ElJem so each important monument location
    /// teaches its history, plays narrator intro context, and marks the discovery completed.
    /// </summary>
    [RequireComponent(typeof(NPCInteractable))]
    public sealed class NPCStoryLocation : MonoBehaviour
    {
        [SerializeField] private string locationId;
        [SerializeField] private string locationTitle;

        private GameObject markerOrb;
        private Material markerMat;
        private bool isDiscovered;
        private float bobOffset;

        public string LocationId => locationId;
        public string LocationTitle => locationTitle;
        public bool IsDiscovered => isDiscovered;

        public void Configure(string id, string title, bool alreadyDiscovered)
        {
            locationId = id;
            locationTitle = title;
            isDiscovered = alreadyDiscovered;
            bobOffset = Random.Range(0f, Mathf.PI * 2f);
            BuildOrUpdateMarker();
        }

        public void SetDiscovered(bool discovered)
        {
            isDiscovered = discovered;
            BuildOrUpdateMarker();
        }

        private void BuildOrUpdateMarker()
        {
            if (markerOrb == null)
            {
                markerOrb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                markerOrb.name = "StoryMarkerOrb";
                var col = markerOrb.GetComponent<Collider>();
                if (col != null) Destroy(col);
                markerOrb.transform.SetParent(transform, false);
                markerOrb.transform.localPosition = new Vector3(0f, 2.28f, 0f);
                markerOrb.transform.localScale = Vector3.one * 0.22f;

                Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
                if (unlit != null)
                {
                    markerMat = new Material(unlit);
                    markerOrb.GetComponent<Renderer>().sharedMaterial = markerMat;
                }
            }

            if (markerMat != null)
            {
                Color c = isDiscovered
                    ? new Color(0.32f, 0.78f, 0.48f, 0.72f)
                    : new Color(0.96f, 0.76f, 0.26f, 0.94f);
                if (markerMat.HasProperty("_BaseColor")) markerMat.SetColor("_BaseColor", c);
                else markerMat.color = c;
            }
            markerOrb.transform.localScale = Vector3.one * (isDiscovered ? 0.14f : 0.23f);
        }

        private void Update()
        {
            if (markerOrb == null) return;
            float baseY = isDiscovered ? 2.18f : 2.30f;
            float bob = Mathf.Sin(Time.time * 2.4f + bobOffset) * 0.08f;
            markerOrb.transform.localPosition = new Vector3(0f, baseY + bob, 0f);
        }

        public void NotifyDialogueStarted()
        {
            ElJemDiscoveryManager.Instance?.NotifyLocationInteracted(locationId);
        }

        public void NotifyDialogueFinished(DialogueData finished)
        {
            ElJemDiscoveryManager.Instance?.CompleteLocationDiscovery(locationId);
        }

        private void OnDestroy()
        {
            if (markerMat != null)
                Destroy(markerMat);
        }
    }
}
