using UnityEngine;

namespace ElJem.Characters.NPC
{
    /// <summary>
    /// Allows toggling a gladiator's helmet visibility in the testing environment
    /// so the character's face and hairstyle can be inspected.
    /// </summary>
    public class GladiatorHelmetToggle : MonoBehaviour
    {
        [SerializeField] private GameObject helmetObject;
        [SerializeField] private bool showHelmet = true;

        public bool ShowHelmet
        {
            get => showHelmet;
            set
            {
                showHelmet = value;
                Apply();
            }
        }

        public void SetHelmetObject(GameObject helmet)
        {
            helmetObject = helmet;
            Apply();
        }

        public void ToggleHelmet()
        {
            ShowHelmet = !showHelmet;
        }

        private void OnValidate() => Apply();
        private void Awake() => Apply();

        private void Apply()
        {
            if (helmetObject != null)
                helmetObject.SetActive(showHelmet);
        }
    }
}
