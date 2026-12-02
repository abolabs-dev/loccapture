using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LocCapture.Samples.Demo.Editor
{
    /// <summary>
    /// Opens the demo scenes of this project's imported sample and checks that each has exactly one root object
    /// <c>LocCaptureDemo</c> with no missing scripts and the expected scene builder. The Full scene is checked only
    /// when the Full demo assembly is compiled.
    /// </summary>
    public static class DemoSceneCheck
    {
        public const string RootName = "LocCaptureDemo";
        public const string LegacySceneName = "LocCaptureDemo_Legacy";
        public const string FullSceneName = "LocCaptureDemo_Full";
        public const string FullAssemblyName = "LocCapture.Samples.Demo.Full";
        public const string FullBuilderTypeName = "LocCapture.Samples.Demo.Full.FullDemoSceneBuilder";

        /// <summary>
        /// Batch mode entry point (-executeMethod). Logs "LocCapture demo scenes OK: n" when every check passes;
        /// otherwise logs each problem as an error and exits the editor with code 1.
        /// </summary>
        public static void Run()
        {
            var errors = new List<string>();
            int checkedScenes = CheckScenes(errors);
            if (errors.Count == 0)
            {
                Debug.Log("LocCapture demo scenes OK: " + checkedScenes);
                return;
            }
            foreach (string error in errors)
            {
                Debug.LogError("LocCapture demo scene check failed: " + error);
            }
            EditorApplication.Exit(1);
        }

        /// <summary>
        /// Menu entry: same checks, but it keeps the editor open and restores the scenes that were open before.
        /// </summary>
        [MenuItem("Tools/LocCapture Demo/Check Demo Scenes")]
        private static void RunFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("LocCapture demo scene check: leave Play Mode first.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            SceneSetup[] before = EditorSceneManager.GetSceneManagerSetup();
            var errors = new List<string>();
            int checkedScenes;
            try
            {
                checkedScenes = CheckScenes(errors);
            }
            finally
            {
                if (before.Length > 0 && Array.TrueForAll(before, s => !string.IsNullOrEmpty(s.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(before);
            }

            if (errors.Count == 0)
            {
                Debug.Log("LocCapture demo scenes OK: " + checkedScenes);
                return;
            }
            foreach (string error in errors)
            {
                Debug.LogError("LocCapture demo scene check failed: " + error);
            }
        }

        /// <summary>Runs the checks, adds a message per problem to <paramref name="errors"/> and returns the number of scenes checked.</summary>
        public static int CheckScenes(List<string> errors)
        {
            int checkedScenes = 0;

            CheckScene(LegacySceneName, typeof(DemoSceneBuilder), errors);
            checkedScenes++;

            Assembly fullAssembly = FindAssembly(FullAssemblyName);
            if (fullAssembly != null)
            {
                Type fullType = fullAssembly.GetType(FullBuilderTypeName, false);
                if (fullType == null)
                    errors.Add("assembly " + FullAssemblyName + " is compiled but has no type " + FullBuilderTypeName + ".");
                else
                    CheckScene(FullSceneName, fullType, errors);
                checkedScenes++;
            }

            return checkedScenes;
        }

        private static void CheckScene(string sceneName, Type expectedBuilder, List<string> errors)
        {
            string path = FindScenePath(sceneName, errors);
            if (path == null) return;

            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                errors.Add(path + ": the scene could not be opened.");
                return;
            }

            GameObject[] roots = scene.GetRootGameObjects();
            if (roots.Length != 1)
            {
                errors.Add(path + ": expected 1 root object, found " + roots.Length + ".");
                return;
            }

            GameObject root = roots[0];
            if (root.name != RootName)
            {
                errors.Add(path + ": the root object is '" + root.name + "', expected '" + RootName + "'.");
                return;
            }

            int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root);
            Component[] components = root.GetComponents<Component>();
            foreach (Component component in components)
            {
                if (component == null) missing = Math.Max(missing, 1);
            }
            if (missing > 0)
            {
                errors.Add(path + ": the root object has " + missing + " missing script(s).");
                return;
            }

            DemoSceneBuilder[] builders = root.GetComponents<DemoSceneBuilder>();
            if (builders.Length != 1)
            {
                errors.Add(path + ": expected 1 scene builder on the root object, found " + builders.Length + ".");
                return;
            }
            if (builders[0].GetType() != expectedBuilder)
            {
                errors.Add(path + ": the scene builder is " + builders[0].GetType().FullName + ", expected " + expectedBuilder.FullName + ".");
            }
        }

        /// <summary>The one scene named <paramref name="sceneName"/> inside a <c>Demo/Scenes</c> folder under Assets.</summary>
        private static string FindScenePath(string sceneName, List<string> errors)
        {
            var matches = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets(sceneName + " t:SceneAsset", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid).Replace('\\', '/');
                if (Path.GetFileNameWithoutExtension(path) == sceneName && path.Contains("/Demo/Scenes/"))
                    matches.Add(path);
            }
            if (matches.Count == 1) return matches[0];
            errors.Add(matches.Count == 0
                ? "scene " + sceneName + " was not found under Assets (import the LocCapture Demo sample first)."
                : "scene " + sceneName + " was found more than once: " + string.Join(", ", matches) + ".");
            return null;
        }

        private static Assembly FindAssembly(string name)
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.GetName().Name == name) return assembly;
            }
            return null;
        }
    }
}
