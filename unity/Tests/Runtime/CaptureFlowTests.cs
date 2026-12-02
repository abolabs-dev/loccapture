using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using LocCapture.Capture;
using LocCapture.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace LocCapture.Tests
{
    public class CaptureFlowTests : CaptureTestBase
    {
        private Text CreateLabel(Canvas canvas, string name, float y)
        {
            return CreateText(canvas.transform, name, "Flow text " + name, new Vector2(10f, y), new Vector2(200f, 40f));
        }

        [UnityTest]
        public IEnumerator Success_FinalDirectoryOnly()
        {
            Canvas canvas = CreateOverlayCanvas("LcFlowCanvas");
            CreateLabel(canvas, "LcLabel", 10f);
            yield return Settle();

            yield return CaptureSuccess();

            string[] entries = Directory.GetFileSystemEntries(OutputRoot);
            Assert.AreEqual(1, entries.Length, "one entry in the output root");
            string directory = entries[0];
            Assert.IsTrue(Directory.Exists(directory));
            Assert.AreEqual(Path.GetFullPath(directory), LastResult.Directory);
            StringAssert.DoesNotStartWith(CaptureOutput.TempPrefix, Path.GetFileName(directory));
            CollectionAssert.AreEquivalent(
                new[] { "capture.json", "screen_full.png", "screen_notext.png" },
                FileNames(directory));

            JsonValue images = Member(Doc, "images");
            AssertImage(directory, Member(images, "full"), "screen_full.png");
            AssertImage(directory, Member(images, "noText"), "screen_notext.png");
            Assert.AreEqual(JsonValueKind.Null, Member(Doc, "locale").Kind, "locale");
            NodeByPathEnd("/LcFlowCanvas[0]/LcLabel[0]");
        }

        [UnityTest]
        public IEnumerator DirectoryNameCollision_Suffix()
        {
            Canvas canvas = CreateOverlayCanvas("LcFlowCanvas");
            CreateLabel(canvas, "LcLabel", 10f);
            yield return Settle();

            for (int attempt = 1; ; attempt++)
            {
                // Start early in a second so that both captures normally fall into the same second.
                for (int frame = 0; DateTime.UtcNow.Millisecond > 300 && frame < 2000; frame++) yield return null;

                yield return CaptureSuccess();
                string first = Path.GetFileName(LastResult.Directory);
                yield return CaptureSuccess();
                string second = Path.GetFileName(LastResult.Directory);

                if (first.Substring(0, 16) == second.Substring(0, 16))
                {
                    Assert.AreEqual(first + "_2", second);
                    StringAssert.EndsWith("_2", second);
                    yield break;
                }
                Assert.Less(attempt, 5, "the two captures never fell into the same second");
                foreach (string directory in Directory.GetDirectories(OutputRoot)) Directory.Delete(directory, true);
            }
        }

        [UnityTest]
        public IEnumerator HideFailure_NoTextNull_StateRestored()
        {
            Canvas canvas = CreateOverlayCanvas("LcFlowCanvas");
            Text good = CreateLabel(canvas, "LcGood", 10f);
            Text bad = CreateLabel(canvas, "LcBad", 60f);
            yield return Settle();
            good.canvasRenderer.SetAlpha(0.8f);
            bad.canvasRenderer.SetAlpha(0.6f);
            Time.timeScale = 0.5f;

            int hiddenNodes = 0;
            LocCaptureSeams.HideNode = (component, renderers, hidden) =>
            {
                hiddenNodes++;
                bool ok = LocCaptureSeams.DefaultHideNode(component, renderers, hidden);
                return component.gameObject.name == "LcBad" ? false : ok;
            };

            yield return CaptureSuccess();

            Assert.AreEqual(2, hiddenNodes, "both nodes went through the hide step");
            Assert.AreEqual(JsonValueKind.Null, Member(Member(Doc, "images"), "noText").Kind, "images.noText");
            Assert.IsFalse(File.Exists(Path.Combine(LastResult.Directory, "screen_notext.png")));
            Assert.AreEqual(1, GrabCount, "only the image with text was taken");
            AssertStateRestored(0.5f, Alpha(good, 0.8f), Alpha(bad, 0.6f));
        }

        [UnityTest]
        public IEnumerator AlphaRestoredDuringWait_NoTextNull()
        {
            Canvas canvas = CreateOverlayCanvas("LcFlowCanvas");
            Text text = CreateLabel(canvas, "LcLabel", 10f);
            var reset = text.gameObject.AddComponent<LcFixtureAlphaReset>();
            yield return Settle();
            reset.resetAlpha = true;
            Time.timeScale = 0.5f;

            var hideResults = new List<bool>();
            LocCaptureSeams.HideNode = (component, renderers, hidden) =>
            {
                bool ok = LocCaptureSeams.DefaultHideNode(component, renderers, hidden);
                hideResults.Add(ok);
                return ok;
            };

            yield return CaptureSuccess();

            CollectionAssert.AreEqual(new[] { true }, hideResults, "hiding itself succeeded");
            Assert.AreEqual(JsonValueKind.Null, Member(Member(Doc, "images"), "noText").Kind, "images.noText");
            Assert.IsFalse(File.Exists(Path.Combine(LastResult.Directory, "screen_notext.png")));
            Assert.AreEqual(1, GrabCount, "only the image with text was taken");
            AssertStateRestored(0.5f, Alpha(text, 1f));
        }

        [UnityTest]
        public IEnumerator GrabFailure_StateRestored_NoDirectory([Values(1, 2)] int failingGrab)
        {
            Canvas canvas = CreateOverlayCanvas("LcFlowCanvas");
            Text first = CreateLabel(canvas, "LcFirst", 10f);
            Text second = CreateLabel(canvas, "LcSecond", 60f);
            yield return Settle();
            first.canvasRenderer.SetAlpha(0.8f);
            second.canvasRenderer.SetAlpha(0.6f);
            Time.timeScale = 0.5f;
            FailGrabAt = failingGrab;

            ExpectCaptureFailedLog();
            yield return Capture();

            Assert.IsFalse(LastResult.Succeeded);
            Assert.AreEqual(failingGrab, GrabCount, "the failing screenshot was reached");
            AssertStateRestored(0.5f, Alpha(first, 0.8f), Alpha(second, 0.6f));
            AssertNoNewDirectory();
        }

        [UnityTest]
        public IEnumerator WriteFailure_StateRestored_NoDirectory()
        {
            Canvas canvas = CreateOverlayCanvas("LcFlowCanvas");
            Text text = CreateLabel(canvas, "LcLabel", 10f);
            yield return Settle();
            text.canvasRenderer.SetAlpha(0.8f);
            Time.timeScale = 0.5f;
            FailWriteAt = 2;

            ExpectCaptureFailedLog();
            yield return Capture();

            Assert.IsFalse(LastResult.Succeeded);
            Assert.AreEqual(2, WriteCount, "the second file write was reached");
            AssertStateRestored(0.5f, Alpha(text, 0.8f));
            AssertNoNewDirectory();
        }

        [UnityTest]
        public IEnumerator SessionSequence()
        {
            Canvas canvas = CreateOverlayCanvas("LcFlowCanvas");
            CreateLabel(canvas, "LcLabel", 10f);
            yield return Settle();
            int baseline = LocCaptureSession.LastSequence;

            yield return CaptureSuccess();
            JsonValue firstSession = Member(Doc, "session");
            yield return CaptureSuccess();
            JsonValue secondSession = Member(Doc, "session");

            string id = Member(firstSession, "id").StringValue;
            StringAssert.IsMatch("^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$", id);
            Assert.AreEqual(id, Member(secondSession, "id").StringValue);
            Assert.AreEqual(baseline + 1, Number(Member(firstSession, "sequence")));
            Assert.AreEqual(baseline + 2, Number(Member(secondSession, "sequence")));
        }

        [UnityTest]
        public IEnumerator LegacyOnly_NoTmpActivity()
        {
            Canvas canvas = CreateOverlayCanvas("LcFlowCanvas");
            CreateLabel(canvas, "LcFirst", 10f);
            CreateLabel(canvas, "LcSecond", 60f);
            yield return Settle();

            var messages = new List<string>();
            Application.LogCallback handler = (condition, stackTrace, type) => messages.Add(type + ": " + condition);
            Application.logMessageReceived += handler;
            try
            {
                yield return CaptureSuccess();
            }
            finally
            {
                Application.logMessageReceived -= handler;
            }

            Assert.AreEqual(2, Nodes.Items.Count, "both legacy texts captured");
            foreach (JsonValue node in Nodes.Items)
            {
                Assert.AreEqual("UnityEngine.UI.Text", Member(node, "component").StringValue);
            }
            var tmp = new Regex("TMP|TextMesh|Text Mesh");
            foreach (string message in messages)
            {
                Assert.IsFalse(tmp.IsMatch(message), "TMP related log: " + message);
            }
        }

        // ------------------------------------------------------------------

        private static List<string> FileNames(string directory)
        {
            var names = new List<string>();
            foreach (string entry in Directory.GetFileSystemEntries(directory)) names.Add(Path.GetFileName(entry));
            return names;
        }

        private static void AssertImage(string directory, JsonValue image, string fileName)
        {
            Assert.AreEqual(fileName, Member(image, "file").StringValue);
            Vector2Int size = PngSize(Path.Combine(directory, fileName));
            Assert.AreEqual(size.x, Number(Member(image, "width")), fileName + " width");
            Assert.AreEqual(size.y, Number(Member(image, "height")), fileName + " height");
        }
    }
}
