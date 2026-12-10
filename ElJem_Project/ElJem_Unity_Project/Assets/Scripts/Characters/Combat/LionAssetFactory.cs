using System.Collections.Generic;
using UnityEngine;

namespace ElJem.Characters.Combat
{
    public static class LionAssetFactory
    {
        private const string ModelPath = "ElJemLion/ElJem_Lion";
        private const string MaterialPath = "ElJemLion/Materials/";
        private static readonly Dictionary<string, Material> palette = new Dictionary<string, Material>();

        public static GameObject Create(Transform parent, Vector3 position, Quaternion rotation)
        {
            GameObject model = Resources.Load<GameObject>(ModelPath);
            if (model == null)
            {
                Debug.LogError("The generated lion model is missing from Resources/" + ModelPath + ".");
                return null;
            }

            GameObject lion = Object.Instantiate(model, position, rotation, parent);
            lion.name = "Thysdrus Lion";
            ApplyPalette(lion);

            CapsuleCollider collider = lion.GetComponent<CapsuleCollider>();
            if (collider == null)
                collider = lion.AddComponent<CapsuleCollider>();
            collider.direction = 1;
            collider.center = new Vector3(0f, 0.92f, 0.05f);
            collider.height = 1.82f;
            collider.radius = 0.52f;

            lion.AddComponent<LionProceduralAnimator>();
            lion.AddComponent<CombatantHealth>().Initialize(150f);
            lion.AddComponent<LionCombatAI>();
            return lion;
        }

        private static void ApplyPalette(GameObject root)
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                Material[] slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    string name = slots[i] != null ? slots[i].name.Replace(" (Instance)", "") : "";
                    if (name.Contains("LionMane")) slots[i] = LoadMaterial("LionMane");
                    else if (name.Contains("LionMuzzle")) slots[i] = LoadMaterial("LionMuzzle");
                    else if (name.Contains("LionPaw")) slots[i] = LoadMaterial("LionPaw");
                    else if (name.Contains("LionDark")) slots[i] = LoadMaterial("LionDark");
                    else if (name.Contains("LionEye")) slots[i] = LoadMaterial("LionEye");
                    else slots[i] = LoadMaterial("LionCoat");
                }
                renderer.sharedMaterials = slots;
            }
        }

        private static Material LoadMaterial(string name)
        {
            if (palette.TryGetValue(name, out Material cached) && cached != null)
                return cached;

            Material material = Resources.Load<Material>(MaterialPath + name);
            if (material == null)
                Debug.LogWarning("Missing lion palette material: " + name);
            palette[name] = material;
            return material;
        }
    }
}
