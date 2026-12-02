using System.Collections;
using System.Collections.Generic;
using LocCapture.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace LocCapture.Tests
{
    public class PathTests : CaptureTestBase
    {
        private const string TwinScenePath = "Packages/com.abolabs.loccapture/Tests/Runtime/Scenes/LcTwin.unity";

        [UnityTest]
        public IEnumerator SameSceneTwice_Indices0And1()
        {
#if UNITY_EDITOR
            var parameters = new LoadSceneParameters(LoadSceneMode.Additive);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(TwinScenePath, parameters);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(TwinScenePath, parameters);

            var twins = new List<Scene>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.name == "LcTwin") twins.Add(scene);
            }
            foreach (Scene scene in twins) TrackScene(scene);
            Assert.AreEqual(2, twins.Count, "test setup: two copies of LcTwin are loaded");

            foreach (Scene scene in twins)
            {
                Canvas canvas = CreateOverlayCanvas("LcTwinCanvas");
                CreateText(canvas.transform, "LcTwinLabel", "Twin text", new Vector2(10f, 10f), new Vector2(200f, 40f));
                SceneManager.MoveGameObjectToScene(canvas.gameObject, scene);
            }
            yield return Settle();

            yield return CaptureSuccess();

            var paths = new List<string>();
            foreach (string path in NodePaths())
            {
                if (path.EndsWith("/LcTwinCanvas[0]/LcTwinLabel[0]", System.StringComparison.Ordinal)) paths.Add(path);
            }
            CollectionAssert.AreEquivalent(
                new[] { "LcTwin[0]/LcTwinCanvas[0]/LcTwinLabel[0]", "LcTwin[1]/LcTwinCanvas[0]/LcTwinLabel[0]" },
                paths);

            var loaded = new Dictionary<string, JsonValue>();
            foreach (JsonValue entry in Member(Member(Doc, "scenes"), "loaded").Items)
            {
                loaded[Member(entry, "segment").StringValue] = entry;
            }
            foreach (string segment in new[] { "LcTwin[0]", "LcTwin[1]" })
            {
                Assert.IsTrue(loaded.ContainsKey(segment), "scenes.loaded has " + segment);
                Assert.AreEqual("LcTwin", Member(loaded[segment], "name").StringValue);
                Assert.AreEqual(TwinScenePath, StringOrNull(Member(loaded[segment], "path")));
            }
#else
            Assert.Ignore("Loading the test scene by path needs the editor.");
            yield break;
#endif
        }

        [UnityTest]
        public IEnumerator DontDestroyOnLoad_Segment()
        {
            Canvas canvas = CreateOverlayCanvas("LcDdolCanvas");
            CreateText(canvas.transform, "LcDdolLabel", "Kept text", new Vector2(10f, 10f), new Vector2(200f, 40f));
            Object.DontDestroyOnLoad(canvas.gameObject);
            yield return Settle();

            yield return CaptureSuccess();

            JsonValue node = NodeByPathEnd("/LcDdolCanvas[0]/LcDdolLabel[0]");
            Assert.AreEqual("DontDestroyOnLoad[0]/LcDdolCanvas[0]/LcDdolLabel[0]", Member(node, "path").StringValue);

            bool listed = false;
            foreach (JsonValue entry in Member(Member(Doc, "scenes"), "loaded").Items)
            {
                if (Member(entry, "segment").StringValue != "DontDestroyOnLoad[0]") continue;
                listed = true;
                Assert.AreEqual("DontDestroyOnLoad", Member(entry, "name").StringValue);
                Assert.AreEqual(JsonValueKind.Null, Member(entry, "path").Kind);
            }
            Assert.IsTrue(listed, "scenes.loaded lists DontDestroyOnLoad[0]");
        }

        [UnityTest]
        public IEnumerator SameNamedSiblings_Indices()
        {
            Canvas canvas = CreateOverlayCanvas("LcSiblingCanvas");
            CreateText(canvas.transform, "Label", "First", new Vector2(10f, 10f), new Vector2(200f, 40f));
            CreateText(canvas.transform, "Label", "Second", new Vector2(10f, 60f), new Vector2(200f, 40f));
            yield return Settle();

            yield return CaptureSuccess();

            JsonValue first = NodeByPathEnd("/LcSiblingCanvas[0]/Label[0]");
            JsonValue second = NodeByPathEnd("/LcSiblingCanvas[0]/Label[1]");
            Assert.AreEqual("First", Member(first, "text").StringValue);
            Assert.AreEqual("Second", Member(second, "text").StringValue);
            Assert.AreEqual(CapturePath.ComputeId(Member(second, "path").StringValue), Member(second, "id").StringValue);
        }
    }
}
