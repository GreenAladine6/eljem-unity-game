using System.IO;
using UnityEditor;
using UnityEngine;

namespace ElJem.Editor
{
    public static class ElJemLionBuilder
    {
        [MenuItem("El Jem/Build Lion Prefab")]
        public static void BuildLionPrefab()
        {
            const string matDir = "Assets/Resources/ElJemCharacters/LionMaterials";
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder("Assets/Resources/ElJemCharacters"))
                AssetDatabase.CreateFolder("Assets/Resources", "ElJemCharacters");
            if (!AssetDatabase.IsValidFolder(matDir))
                AssetDatabase.CreateFolder("Assets/Resources/ElJemCharacters", "LionMaterials");

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            Material coatMat = CreateOrUpdateMat(matDir + "/Mat_Lion_Coat.mat", urpLit, new Color(0.76f, 0.56f, 0.25f), 0.14f, 0f);
            Material bellyMat = CreateOrUpdateMat(matDir + "/Mat_Lion_Belly.mat", urpLit, new Color(0.86f, 0.72f, 0.45f), 0.12f, 0f);
            Material maneMat = CreateOrUpdateMat(matDir + "/Mat_Lion_Mane.mat", urpLit, new Color(0.26f, 0.14f, 0.06f), 0.08f, 0f);
            Material darkMat = CreateOrUpdateMat(matDir + "/Mat_Lion_Dark.mat", urpLit, new Color(0.10f, 0.07f, 0.05f), 0.25f, 0f);
            Material eyeMat = CreateOrUpdateMat(matDir + "/Mat_Lion_Eye.mat", urpLit, new Color(0.95f, 0.65f, 0.12f), 0.7f, 0f);
            Material fangMat = CreateOrUpdateMat(matDir + "/Mat_Lion_Fang.mat", urpLit, new Color(0.95f, 0.93f, 0.86f), 0.45f, 0f);

            GameObject root = new GameObject("ElJem_Lion");
            try
            {
                var cc = root.AddComponent<CharacterController>();
                cc.height = 1.25f;
                cc.radius = 0.65f;
                cc.center = new Vector3(0f, 0.72f, 0f);
                cc.slopeLimit = 45f;
                cc.stepOffset = 0.3f;
                cc.skinWidth = 0.04f;

                root.AddComponent<ElJemCombatant>();
                root.AddComponent<ElJemHitFeedback>();
                root.AddComponent<ElJemLionAi>();

                GameObject bodyPivot = new GameObject("BodyPivot");
                bodyPivot.transform.SetParent(root.transform, false);
                bodyPivot.transform.localPosition = new Vector3(0f, 0.72f, 0f);

                // Chest & torso
                Part("Chest", PrimitiveType.Sphere, bodyPivot.transform, new Vector3(0f, 0.06f, 0.38f), Vector3.zero, new Vector3(0.72f, 0.68f, 0.85f), coatMat);
                Part("MidTorso", PrimitiveType.Capsule, bodyPivot.transform, new Vector3(0f, 0.02f, -0.05f), new Vector3(90f, 0f, 0f), new Vector3(0.58f, 0.52f, 0.56f), coatMat);
                Part("Haunches", PrimitiveType.Sphere, bodyPivot.transform, new Vector3(0f, 0.04f, -0.52f), Vector3.zero, new Vector3(0.62f, 0.60f, 0.72f), coatMat);
                Part("Underbelly", PrimitiveType.Capsule, bodyPivot.transform, new Vector3(0f, -0.14f, -0.02f), new Vector3(90f, 0f, 0f), new Vector3(0.42f, 0.46f, 0.34f), bellyMat);

                // Head & Mane
                GameObject headPivot = new GameObject("HeadPivot");
                headPivot.transform.SetParent(bodyPivot.transform, false);
                headPivot.transform.localPosition = new Vector3(0f, 0.24f, 0.76f);

                // Mane collar & radial tufts
                Part("ManeCollar", PrimitiveType.Sphere, headPivot.transform, new Vector3(0f, 0.02f, -0.06f), Vector3.zero, new Vector3(0.84f, 0.86f, 0.70f), maneMat);
                for (int i = 0; i < 8; i++)
                {
                    float ang = i * 45f * Mathf.Deg2Rad;
                    Vector3 mPos = new Vector3(Mathf.Cos(ang) * 0.28f, Mathf.Sin(ang) * 0.28f + 0.02f, -0.04f);
                    Part("ManeTuft_" + i, PrimitiveType.Sphere, headPivot.transform, mPos, new Vector3(0f, 0f, i * 45f), new Vector3(0.42f, 0.44f, 0.36f), maneMat);
                }

                Part("Skull", PrimitiveType.Sphere, headPivot.transform, new Vector3(0f, 0.06f, 0.16f), Vector3.zero, new Vector3(0.48f, 0.46f, 0.54f), coatMat);
                Part("Snout", PrimitiveType.Cube, headPivot.transform, new Vector3(0f, 0.01f, 0.40f), new Vector3(8f, 0f, 0f), new Vector3(0.26f, 0.18f, 0.28f), bellyMat);
                Part("Nose", PrimitiveType.Sphere, headPivot.transform, new Vector3(0f, 0.05f, 0.54f), Vector3.zero, new Vector3(0.11f, 0.08f, 0.09f), darkMat);

                Part("EarL", PrimitiveType.Sphere, headPivot.transform, new Vector3(-0.18f, 0.26f, 0.12f), Vector3.zero, new Vector3(0.11f, 0.13f, 0.07f), coatMat);
                Part("EarR", PrimitiveType.Sphere, headPivot.transform, new Vector3(0.18f, 0.26f, 0.12f), Vector3.zero, new Vector3(0.11f, 0.13f, 0.07f), coatMat);
                Part("EyeL", PrimitiveType.Sphere, headPivot.transform, new Vector3(-0.14f, 0.12f, 0.36f), Vector3.zero, new Vector3(0.06f, 0.05f, 0.05f), eyeMat);
                Part("EyeR", PrimitiveType.Sphere, headPivot.transform, new Vector3(0.14f, 0.12f, 0.36f), Vector3.zero, new Vector3(0.06f, 0.05f, 0.05f), eyeMat);

                // Articulated Lower Jaw + Fangs
                GameObject jawPivot = new GameObject("JawPivot");
                jawPivot.transform.SetParent(headPivot.transform, false);
                jawPivot.transform.localPosition = new Vector3(0f, -0.06f, 0.24f);
                Part("LowerJaw", PrimitiveType.Cube, jawPivot.transform, new Vector3(0f, -0.02f, 0.12f), Vector3.zero, new Vector3(0.20f, 0.09f, 0.26f), bellyMat);
                Part("FangUpperL", PrimitiveType.Cube, headPivot.transform, new Vector3(-0.07f, -0.06f, 0.48f), Vector3.zero, new Vector3(0.03f, 0.07f, 0.03f), fangMat);
                Part("FangUpperR", PrimitiveType.Cube, headPivot.transform, new Vector3(0.07f, -0.06f, 0.48f), Vector3.zero, new Vector3(0.03f, 0.07f, 0.03f), fangMat);

                // 4 Articulated Legs
                BuildLeg("FrontLeftLegPivot", bodyPivot.transform, new Vector3(-0.26f, -0.06f, 0.45f), coatMat, bellyMat, darkMat);
                BuildLeg("FrontRightLegPivot", bodyPivot.transform, new Vector3(0.26f, -0.06f, 0.45f), coatMat, bellyMat, darkMat);
                BuildLeg("BackLeftLegPivot", bodyPivot.transform, new Vector3(-0.24f, -0.04f, -0.52f), coatMat, bellyMat, darkMat);
                BuildLeg("BackRightLegPivot", bodyPivot.transform, new Vector3(0.24f, -0.04f, -0.52f), coatMat, bellyMat, darkMat);

                // Tail
                GameObject tailPivot = new GameObject("TailPivot");
                tailPivot.transform.SetParent(bodyPivot.transform, false);
                tailPivot.transform.localPosition = new Vector3(0f, 0.14f, -0.82f);
                Part("TailShaft", PrimitiveType.Capsule, tailPivot.transform, new Vector3(0f, -0.18f, -0.28f), new Vector3(58f, 0f, 0f), new Vector3(0.07f, 0.34f, 0.07f), coatMat);
                Part("TailTuft", PrimitiveType.Sphere, tailPivot.transform, new Vector3(0f, -0.34f, -0.52f), Vector3.zero, new Vector3(0.14f, 0.14f, 0.18f), maneMat);

                string prefabPath = "Assets/Resources/ElJemCharacters/ElJem_Lion.prefab";
                if (File.Exists(prefabPath))
                    AssetDatabase.DeleteAsset(prefabPath);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[ElJemLionBuilder] Built " + prefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildLeg(string pivotName, Transform parent, Vector3 localPos, Material coatMat, Material pawMat, Material clawMat)
        {
            var pivot = new GameObject(pivotName);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = localPos;
            Part("Upper", PrimitiveType.Capsule, pivot.transform, new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(0.20f, 0.24f, 0.22f), coatMat);
            Part("Lower", PrimitiveType.Capsule, pivot.transform, new Vector3(0f, -0.46f, 0.03f), Vector3.zero, new Vector3(0.15f, 0.20f, 0.16f), coatMat);
            Part("Paw", PrimitiveType.Sphere, pivot.transform, new Vector3(0f, -0.62f, 0.08f), Vector3.zero, new Vector3(0.18f, 0.10f, 0.22f), pawMat);
            Part("Claws", PrimitiveType.Cube, pivot.transform, new Vector3(0f, -0.64f, 0.17f), Vector3.zero, new Vector3(0.14f, 0.04f, 0.06f), clawMat);
        }

        private static GameObject Part(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static Material CreateOrUpdateMat(string path, Shader shader, Color color, float smoothness, float metallic)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
