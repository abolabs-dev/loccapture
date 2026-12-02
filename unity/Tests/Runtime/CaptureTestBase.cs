using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using LocCapture.Capture;
using LocCapture.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace LocCapture.Tests
{
    /// <summary>
    /// Shared setup for the Play Mode capture tests: every capture goes to a temporary root,
    /// configuration files are looked up in temporary folders, screenshots are fake and frames are
    /// waited with <c>yield return null</c>, unless a test sets the seams otherwise.
    /// </summary>
    public abstract class CaptureTestBase
    {
        private static readonly Dictionary<long, byte[]> PngCache = new Dictionary<long, byte[]>();

        protected string TempRoot;
        protected string OutputRoot;
        protected string ConfigPath1;
        protected string ConfigPath2;

        /// <summary>Fake screenshot size = screen size × this value.</summary>
        protected int ImageScale = 1;
        /// <summary>1-based number of the screenshot that throws; 0 = none.</summary>
        protected int FailGrabAt;
        /// <summary>1-based number of the written file that throws; 0 = none.</summary>
        protected int FailWriteAt;

        protected int GrabCount;
        protected int WriteCount;

        private readonly List<GameObject> _created = new List<GameObject>();
        private readonly List<Action> _cleanup = new List<Action>();
        private readonly List<Scene> _loadedScenes = new List<Scene>();

        internal LocCaptureController Controller;
        internal CaptureResult LastResult;
        internal JsonValue Doc;

        [SetUp]
        public void BaseSetUp()
        {
            TempRoot = Path.Combine(Path.GetTempPath(), "loccapture-tests", Guid.NewGuid().ToString("N"));
            OutputRoot = Path.Combine(TempRoot, "out");
            ConfigPath1 = Path.Combine(TempRoot, "persistent", "LocCapture", LocCaptureSeams.ConfigFileName);
            ConfigPath2 = Path.Combine(TempRoot, "streaming", "LocCapture", LocCaptureSeams.ConfigFileName);
            Directory.CreateDirectory(OutputRoot);

            ImageScale = 1;
            FailGrabAt = 0;
            FailWriteAt = 0;
            GrabCount = 0;
            WriteCount = 0;
            LastResult = null;
            Doc = null;

            LocCaptureSeams.Reset();
            LocCaptureSeams.OutputRoot = () => OutputRoot;
            LocCaptureSeams.ConfigSearchPaths = () => new[] { ConfigPath1, ConfigPath2 };
            LocCaptureSeams.GrabScreenshot = FakeGrab;
            LocCaptureSeams.WaitForEndOfFrame = () => null;
            LocCaptureSeams.WriteFile = FakeWrite;

            Controller = LocCaptureController.EnsureInstance();
            Time.timeScale = 1f;
        }

        [UnityTearDown]
        public IEnumerator BaseTearDown()
        {
            foreach (GameObject go in _created)
            {
                if (go != null) UnityEngine.Object.Destroy(go);
            }
            _created.Clear();

            foreach (Scene scene in _loadedScenes)
            {
                if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            }
            _loadedScenes.Clear();

            for (int i = _cleanup.Count - 1; i >= 0; i--) _cleanup[i]();
            _cleanup.Clear();

            yield return null;

            LocCaptureSeams.Reset();
            Time.timeScale = 1f;
            try
            {
                if (Directory.Exists(TempRoot)) Directory.Delete(TempRoot, true);
            }
            catch (IOException)
            {
                // A locked file in the temporary folder does not change the test result.
            }
        }

        // ------------------------------------------------------------------
        // Seams
        // ------------------------------------------------------------------

        private CapturedImage FakeGrab()
        {
            GrabCount++;
            if (GrabCount == FailGrabAt) throw new InvalidOperationException("test: screenshot " + GrabCount + " fails");
            int width = Screen.width * ImageScale;
            int height = Screen.height * ImageScale;
            return new CapturedImage(Png(width, height), width, height);
        }

        private void FakeWrite(string path, byte[] bytes)
        {
            WriteCount++;
            if (WriteCount == FailWriteAt) throw new IOException("test: write " + WriteCount + " fails");
            File.WriteAllBytes(path, bytes);
        }

        private static byte[] Png(int width, int height)
        {
            long key = ((long)width << 32) | (uint)height;
            if (!PngCache.TryGetValue(key, out byte[] png))
            {
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                try
                {
                    png = texture.EncodeToPNG();
                }
                finally
                {
                    UnityEngine.Object.Destroy(texture);
                }
                PngCache.Add(key, png);
            }
            return png;
        }

        /// <summary>Production screenshots and end-of-frame waits (Game view tests).</summary>
        protected static void UseRealScreenshots()
        {
            LocCaptureSeams.GrabScreenshot = LocCaptureSeams.DefaultGrabScreenshot;
            LocCaptureSeams.WaitForEndOfFrame = () => new WaitForEndOfFrame();
        }

        // ------------------------------------------------------------------
        // Scene building
        // ------------------------------------------------------------------

        protected static Font BuiltinFont => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        protected GameObject Track(GameObject go)
        {
            _created.Add(go);
            return go;
        }

        protected void OnCleanup(Action action)
        {
            _cleanup.Add(action);
        }

        protected void TrackScene(Scene scene)
        {
            _loadedScenes.Add(scene);
        }

        /// <summary>A Screen Space Overlay canvas; a Canvas Scaler (constant pixel size) is added when the scale is not 1.</summary>
        protected Canvas CreateOverlayCanvas(string name, float scaleFactor = 1f)
        {
            var go = Track(new GameObject(name, typeof(RectTransform)));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            if (!Mathf.Approximately(scaleFactor, 1f))
            {
                var scaler = go.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                scaler.scaleFactor = scaleFactor;
            }
            return canvas;
        }

        /// <summary>A Text anchored at the parent's bottom-left corner, pivot bottom-left.</summary>
        protected static Text CreateText(Transform parent, string name, string content, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            var text = go.AddComponent<Text>();
            text.font = BuiltinFont;
            text.fontSize = 24;
            text.text = content;
            return text;
        }

        /// <summary>Lets layout and Canvas Scaler run.</summary>
        protected static IEnumerator Settle()
        {
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
        }

        // ------------------------------------------------------------------
        // Capturing
        // ------------------------------------------------------------------

        /// <summary>Runs one capture through the LocCapture object; the result is in <see cref="LastResult"/>.</summary>
        protected IEnumerator Capture()
        {
            LastResult = null;
            Doc = null;
            CaptureResult result = null;
            Assert.IsTrue(Controller.TryStartCapture(r => result = r), "a capture could be started");
            for (int frame = 0; result == null; frame++)
            {
                if (frame > 600) Assert.Fail("The capture did not finish within 600 frames.");
                yield return null;
            }
            LastResult = result;
        }

        /// <summary>Runs one capture that must succeed and reads its capture.json into <see cref="Doc"/>.</summary>
        protected IEnumerator CaptureSuccess()
        {
            yield return Capture();
            Assert.IsTrue(LastResult.Succeeded, "capture failed: " + LastResult.Error);
            Doc = ReadJson(LastResult.Directory);
        }

        protected static void ExpectCaptureFailedLog()
        {
            LogAssert.Expect(LogType.Error, new Regex("^LocCapture: capture failed: "));
        }

        internal static JsonValue ReadJson(string directory)
        {
            string text = File.ReadAllText(Path.Combine(directory, CaptureOutput.JsonFile), new UTF8Encoding(false, true));
            return ConfigJsonReader.Parse(text);
        }

        protected void WriteConfig(string path, string json)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, json, new UTF8Encoding(false));
        }

        protected void DeleteConfigs()
        {
            if (File.Exists(ConfigPath1)) File.Delete(ConfigPath1);
            if (File.Exists(ConfigPath2)) File.Delete(ConfigPath2);
        }

        protected void AssertNoNewDirectory()
        {
            CollectionAssert.IsEmpty(Directory.GetFileSystemEntries(OutputRoot), "entries in the output root");
        }

        protected void AssertStateRestored(float timeScale, params KeyValuePair<CanvasRenderer, float>[] alphas)
        {
            Assert.AreEqual(timeScale, Time.timeScale, 1e-6f, "timeScale");
            foreach (var pair in alphas)
            {
                Assert.AreEqual(pair.Value, pair.Key.GetAlpha(), 1e-6f, "alpha of " + pair.Key.gameObject.name);
            }
            Assert.IsFalse(Controller.IsCapturing, "capturing flag");
            Assert.IsTrue(Controller.ButtonVisible, "button visible");
        }

        protected static KeyValuePair<CanvasRenderer, float> Alpha(Graphic graphic, float alpha)
        {
            return new KeyValuePair<CanvasRenderer, float>(graphic.canvasRenderer, alpha);
        }

        // ------------------------------------------------------------------
        // JSON helpers
        // ------------------------------------------------------------------

        internal static JsonValue Member(JsonValue obj, string key)
        {
            Assert.AreEqual(JsonValueKind.Object, obj.Kind, "expected an object for '" + key + "'");
            Assert.IsTrue(obj.TryGetMember(key, out JsonValue value), "missing member '" + key + "'");
            return value;
        }

        internal static double Number(JsonValue value)
        {
            switch (value.Kind)
            {
                case JsonValueKind.Integer: return value.LongValue;
                case JsonValueKind.Double: return value.DoubleValue;
                default: Assert.Fail("expected a number, got " + value.Kind); return 0;
            }
        }

        internal static string StringOrNull(JsonValue value)
        {
            if (value.Kind == JsonValueKind.Null) return null;
            return value.StringValue;
        }

        internal JsonValue Nodes => Member(Doc, "nodes");

        /// <summary>The single node whose path ends with <paramref name="pathEnd"/>.</summary>
        internal JsonValue NodeByPathEnd(string pathEnd)
        {
            JsonValue found = null;
            foreach (JsonValue node in Nodes.Items)
            {
                if (Member(node, "path").StringValue.EndsWith(pathEnd, StringComparison.Ordinal))
                {
                    Assert.IsNull(found, "more than one node ends with " + pathEnd);
                    found = node;
                }
            }
            Assert.IsNotNull(found, "no node ends with " + pathEnd);
            return found;
        }

        internal List<string> NodePaths()
        {
            var paths = new List<string>();
            foreach (JsonValue node in Nodes.Items) paths.Add(Member(node, "path").StringValue);
            return paths;
        }

        internal static void AssertRect(JsonValue node, double x, double y, double w, double h, double tolerance = 1.0)
        {
            JsonValue rect = Member(node, "rect");
            Assert.AreEqual(x, Number(Member(rect, "x")), tolerance, "rect.x");
            Assert.AreEqual(y, Number(Member(rect, "y")), tolerance, "rect.y");
            Assert.AreEqual(w, Number(Member(rect, "w")), tolerance, "rect.w");
            Assert.AreEqual(h, Number(Member(rect, "h")), tolerance, "rect.h");
        }

        /// <summary>Width and height from a PNG header.</summary>
        internal static Vector2Int PngSize(string file)
        {
            byte[] bytes = File.ReadAllBytes(file);
            Assert.GreaterOrEqual(bytes.Length, 24, "PNG too short");
            int width = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
            int height = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
            return new Vector2Int(width, height);
        }
    }
}
