using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace ElJem
{
    // The three serialized scenes use this common loader and two state prefabs.
    public sealed class ElJemBootstrap : MonoBehaviour
    {
        // 0 Roman, 1 present day, 2 comparison.
        public int mode = 2;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(.54f, .62f, .68f);
            RenderSettings.fogStartDistance = 100;
            RenderSettings.fogEndDistance = 245;

            var explorer = new GameObject("First-person explorer");
            explorer.layer = 2; // Ignore Raycast. Architectural collisions remain active.
            var controller = explorer.AddComponent<CharacterController>();
            controller.height = 1.78f;
            controller.radius = .29f;
            controller.center = new Vector3(0, controller.height * .5f, 0);
            controller.slopeLimit = 48;
            controller.stepOffset = .285f;
            controller.skinWidth = .035f;
            controller.minMoveDistance = 0;
            var rig = explorer.AddComponent<ElJemExplorer>();
            rig.roman = mode != 1 ? LoadState("Roman_ElJem") : null;
            rig.present = mode != 0 ? LoadState("PresentDay_ElJem") : null;

            var cameraObject = new GameObject("Walk camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(explorer.transform, false);
            cameraObject.transform.localPosition = new Vector3(0, 1.59f, 0);
            rig.eye = cameraObject.AddComponent<Camera>();
            rig.eye.nearClipPlane = .04f;
            rig.eye.farClipPlane = 265;
            rig.eye.fieldOfView = 69;
            rig.eye.clearFlags = CameraClearFlags.SolidColor;
            rig.eye.backgroundColor = RenderSettings.fogColor;
        }

        private static ElJemSite LoadState(string name)
        {
            var template = Resources.Load<GameObject>("ElJemPrefabs/" + name);
            if (template == null)
                throw new InvalidOperationException("Missing state prefab " + name);
            GameObject instance = Instantiate(template);
            instance.name = name;
            return instance.GetComponent<ElJemSite>();
        }
    }
}
