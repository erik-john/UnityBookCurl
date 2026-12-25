using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BookCurlSample.Editor
{
    public static class BookCurlTools
    {
        private const string ScenePath = "Assets/Scenes/BookCurlSample.unity";

        [MenuItem("Book Curl/Open Sample Scene")]
        public static void OpenSample()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Book Curl/Rebuild Sample Scene")]
        public static void RebuildSample()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!EditorUtility.DisplayDialog("Rebuild sample?", "This replaces only the sample scene at " + ScenePath + ". Any custom objects in that scene will be removed.", "Rebuild", "Cancel")) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Book Curl Sample").AddComponent<BookCurlController>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Book Curl sample scene rebuilt. Press Play to generate and test the book.");
        }

        [MenuItem("Book Curl/Validate Geometry")]
        public static void ValidateGeometry()
        {
            try
            {
                var result = RunChecks();
                Debug.Log(result);
                EditorUtility.DisplayDialog("Book Curl validation passed", result, "OK");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog("Book Curl validation failed", e.Message, "OK");
            }
        }

        // Also usable from batch mode: -executeMethod BookCurlSample.Editor.BookCurlTools.ValidateGeometryBatch
        public static void ValidateGeometryBatch()
        {
            Debug.Log(RunChecks());
        }

        private static string RunChecks()
        {
            const double h = 1.28;
            const double eps = 1e-10;
            long spineSamples = 0, finiteSamples = 0;
            var rest = CurlGeometry.Calculate(h, h, 1, h);
            if (!rest.IsFlat) throw new InvalidOperationException("A resting page is not flat.");
            foreach (double corner in new[] { 0.0, h })
            {
                for (int i = 0; i <= 40; i++)
                for (int j = 0; j <= 36; j++)
                {
                    double uTarget = 1.0 - i * 0.05, vTarget = -0.32 + j * 1.92 / 36;
                    var p = CurlGeometry.Calculate(h, corner, uTarget, vTarget);
                    if (!p.IsFlat && p.Fold + eps < Math.Max(0.0, p.Ny * h))
                        throw new InvalidOperationException("Fold entered the protected spine region.");
                    for (int k = 0; k <= 20; k++)
                    {
                        double v = k * h / 20;
                        var a = CurlGeometry.Deform(0, v, p);
                        if (a.U != 0 || a.V != v || a.Lift != 0) throw new InvalidOperationException("A spine vertex moved.");
                        spineSamples++;
                    }
                    for (int k = 1; k <= 5; k++)
                    {
                        var a = CurlGeometry.Deform(k / 5.0, h * k / 5.0, p);
                        if (double.IsNaN(a.U) || double.IsNaN(a.V) || double.IsNaN(a.Lift) || double.IsInfinity(a.U) || double.IsInfinity(a.V) || double.IsInfinity(a.Lift) || a.Lift < -eps)
                            throw new InvalidOperationException("Invalid deformed vertex.");
                        finiteSamples++;
                    }
                }
            }
            var lifted = CurlGeometry.Deform(1, h, CurlGeometry.Calculate(h, h, 0.5, h - 0.3));
            if (lifted.Lift <= 0.05) throw new InvalidOperationException("Corner deformation did not lift the paper.");
            return "PASS: " + spineSamples + " fixed-spine samples, " + finiteSamples + " finite/nonnegative-lift samples, flat rest and corner-lift checks.\nThis checks geometry only; use Play mode for visual, input and animation tests.";
        }
    }
}
