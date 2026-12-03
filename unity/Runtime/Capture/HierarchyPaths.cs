#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using LocCapture.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LocCapture.Capture
{
    /// <summary>
    /// Builds node paths (spec §11.1) and hierarchy order for one capture.
    /// Scenes come from <c>SceneManager.GetSceneAt</c>; objects in the DontDestroyOnLoad scene use the segment <c>DontDestroyOnLoad[0]</c>.
    /// </summary>
    internal sealed class HierarchyPaths
    {
        public const string DontDestroyOnLoadName = "DontDestroyOnLoad";

        private readonly List<Scene> _scenes = new List<Scene>();
        private readonly List<string> _sceneSegments = new List<string>();
        private readonly Scene _dontDestroyOnLoadScene;
        private readonly string _dontDestroyOnLoadSegment;
        private readonly Dictionary<Scene, GameObject[]> _rootsByScene = new Dictionary<Scene, GameObject[]>();
        private readonly Dictionary<Scene, List<string>> _rootNamesByScene = new Dictionary<Scene, List<string>>();
        private readonly Dictionary<Transform, List<string>> _childNamesByParent = new Dictionary<Transform, List<string>>();

        /// <param name="dontDestroyOnLoadScene">The scene of the LocCapture object (the DontDestroyOnLoad scene).</param>
        public HierarchyPaths(Scene dontDestroyOnLoadScene)
        {
            _dontDestroyOnLoadScene = dontDestroyOnLoadScene;
            _dontDestroyOnLoadSegment = CapturePath.Segment(DontDestroyOnLoadName, 0);

            int count = SceneManager.sceneCount;
            var names = new List<string>(count);
            for (int i = 0; i < count; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                _scenes.Add(scene);
                names.Add(scene.name ?? "");
            }
            for (int i = 0; i < count; i++)
            {
                _sceneSegments.Add(CapturePath.Segment(names, i));
            }
        }

        public string DontDestroyOnLoadSegment => _dontDestroyOnLoadSegment;

        /// <summary>Loaded scenes in <c>GetSceneAt</c> order.</summary>
        public IReadOnlyList<Scene> Scenes => _scenes;

        public string SceneSegment(int index) => _sceneSegments[index];

        /// <summary>Segment of a scene listed by <c>GetSceneAt</c>, or null.</summary>
        public string SegmentOf(Scene scene)
        {
            int index = _scenes.IndexOf(scene);
            return index < 0 ? null : _sceneSegments[index];
        }

        public bool IsInDontDestroyOnLoad(GameObject gameObject)
        {
            return _dontDestroyOnLoadScene.IsValid() && gameObject.scene == _dontDestroyOnLoadScene;
        }

        /// <summary>
        /// Path of <paramref name="gameObject"/>. <paramref name="order"/> receives the hierarchy order key:
        /// scene order, then root order, then child order at each level.
        /// </summary>
        public string PathOf(GameObject gameObject, List<int> order)
        {
            Scene scene = gameObject.scene;
            string sceneSegment;
            int sceneOrder;
            if (IsInDontDestroyOnLoad(gameObject))
            {
                sceneSegment = _dontDestroyOnLoadSegment;
                sceneOrder = _scenes.Count;
            }
            else
            {
                sceneOrder = _scenes.IndexOf(scene);
                if (sceneOrder < 0)
                    throw new LocCaptureException("Object '" + gameObject.name + "' is not in a loaded scene (scene '" + scene.name + "').");
                sceneSegment = _sceneSegments[sceneOrder];
            }

            var chain = new List<Transform>();
            for (Transform t = gameObject.transform; t != null; t = t.parent) chain.Add(t);
            chain.Reverse();

            var segments = new List<string>(chain.Count + 1) { sceneSegment };
            order?.Clear();
            order?.Add(sceneOrder);

            Transform root = chain[0];
            GameObject[] roots = RootsOf(scene);
            int rootPosition = System.Array.IndexOf(roots, root.gameObject);
            if (rootPosition < 0)
                throw new LocCaptureException("Object '" + root.name + "' is not a root object of scene '" + scene.name + "'.");
            segments.Add(CapturePath.Segment(RootNamesOf(scene), rootPosition));
            order?.Add(rootPosition);

            for (int level = 1; level < chain.Count; level++)
            {
                Transform parent = chain[level - 1];
                Transform child = chain[level];
                List<string> names = ChildNamesOf(parent);
                int position = -1;
                for (int i = 0; i < parent.childCount; i++)
                {
                    if (parent.GetChild(i) == child)
                    {
                        position = i;
                        break;
                    }
                }
                if (position < 0)
                    throw new LocCaptureException("Object '" + child.name + "' was not found among the children of '" + parent.name + "'.");
                segments.Add(CapturePath.Segment(names, position));
                order?.Add(position);
            }

            return CapturePath.Join(segments);
        }

        private GameObject[] RootsOf(Scene scene)
        {
            Scene key = scene;
            if (!_rootsByScene.TryGetValue(key, out GameObject[] roots))
            {
                roots = scene.GetRootGameObjects();
                _rootsByScene.Add(key, roots);
            }
            return roots;
        }

        private List<string> RootNamesOf(Scene scene)
        {
            Scene key = scene;
            if (!_rootNamesByScene.TryGetValue(key, out List<string> names))
            {
                GameObject[] roots = RootsOf(scene);
                names = new List<string>(roots.Length);
                foreach (GameObject root in roots) names.Add(root.name);
                _rootNamesByScene.Add(key, names);
            }
            return names;
        }

        private List<string> ChildNamesOf(Transform parent)
        {
            Transform key = parent;
            if (!_childNamesByParent.TryGetValue(key, out List<string> names))
            {
                names = new List<string>(parent.childCount);
                for (int i = 0; i < parent.childCount; i++) names.Add(parent.GetChild(i).name);
                _childNamesByParent.Add(key, names);
            }
            return names;
        }

        /// <summary>Lexicographic comparison of hierarchy order keys; a prefix comes first (pre-order).</summary>
        public static int CompareOrder(List<int> a, List<int> b)
        {
            int n = System.Math.Min(a.Count, b.Count);
            for (int i = 0; i < n; i++)
            {
                int c = a[i].CompareTo(b[i]);
                if (c != 0) return c;
            }
            return a.Count.CompareTo(b.Count);
        }
    }
}
#endif
