using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ElJem.Editor
{
    public sealed class ElJemModelImport : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Resources/ElJemModels/", StringComparison.Ordinal))
                return;
            var model = (ModelImporter)assetImporter;
            model.isReadable = true;
            model.globalScale = 1f;
            model.useFileScale = true;
            model.bakeAxisConversion = true;
            model.importAnimation = false;
            model.importCameras = false;
            model.importLights = false;
            model.materialImportMode = ModelImporterMaterialImportMode.None;
        }

        [MenuItem("El Jem/Validate imported models and walk destinations")]
        public static void Validate()
        {
            if (Application.isPlaying)
                throw new InvalidOperationException("Run the asset validation outside Play mode.");
            foreach (string name in new[] { "Roman_ElJem", "PresentDay_ElJem" })
            {
                var prefab = Resources.Load<GameObject>("ElJemPrefabs/" + name);
                if (prefab == null)
                    throw new InvalidOperationException("Missing state prefab " + name);
                var instance = Object.Instantiate(prefab);
                try
                {
                    var site = instance.GetComponent<ElJemSite>();
                    site.Prepare();
                    foreach (WalkDestination place in site.destinations)
                    {
                        site.ShowDestination(place);
                        Physics.SyncTransforms();
                        Vector3 point = place.floor;
                        if (!Physics.Raycast(point + Vector3.up * .35f, Vector3.down, out var hit, .7f, 1) ||
                            Mathf.Abs(hit.point.y - point.y) > .10f ||
                            Physics.CheckCapsule(point + Vector3.up * .35f, point + Vector3.up * 1.43f, .27f, 1,
                                                 QueryTriggerInteraction.Ignore))
                            throw new InvalidOperationException("Walk destination obstructed: " + name + " / " + place.name);
                    }
                    var meshes = site.GetComponentsInChildren<MeshFilter>(true);
                    var near = meshes.Where(mesh => mesh.name == "Architecture").ToArray();
                    int triangles = near.Sum(mesh => (int)mesh.sharedMesh.GetIndexCount(0) / 3);
                    Debug.Log($"El Jem: verified {name}, {site.destinations.Length} walk destinations, " +
                              $"{near.Length} render groups and {triangles} near triangles.");
                }
                finally
                {
                    Object.DestroyImmediate(instance);
                }
            }
        }

        public static void BuildForValidation()
        {
            Validate();
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/Validation/ElJem.exe"));
            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length != 3 || !scenes[0].EndsWith("/Historical_Comparison.unity", StringComparison.Ordinal))
                throw new InvalidOperationException("Expected the three El Jem build scenes.");
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                target = BuildTarget.StandaloneWindows64,
                locationPathName = output,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("El Jem validation build failed: " + report.summary.result);
            Debug.Log("ELJEM WINDOWS BUILD PASSED");
        }
    }
}
