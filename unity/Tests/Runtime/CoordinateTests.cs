using System.Collections;
using System.Collections.Generic;
using LocCapture.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace LocCapture.Tests
{
    public class CoordinateTests : CaptureTestBase
    {
        [UnityTest]
        public IEnumerator Overlay_RectMatchesLayout()
        {
            Canvas canvas = CreateOverlayCanvas("LcOverlayCanvas", 1.5f);
            CreateText(canvas.transform, "LcLabel", "Overlay text", new Vector2(40f, 30f), new Vector2(200f, 50f));
            yield return Settle();
            Assert.AreEqual(1.5f, canvas.scaleFactor, 1e-4f, "test setup: Canvas Scaler applied");

            yield return CaptureSuccess();

            JsonValue node = NodeByPathEnd("/LcOverlayCanvas[0]/LcLabel[0]");
            int h = Screen.height;
            // Layout in screen pixels: x 60..360, y 45..120 (origin bottom-left).
            AssertRect(node, 60, h - 120, 300, 75);
            Assert.IsFalse(node.ContainsKey("corners"), "axis-aligned box has no corners");
        }

        [UnityTest]
        public IEnumerator ScreenSpaceCamera_RectMatchesProjection()
        {
            var cameraObject = Track(new GameObject("LcOrthoCamera"));
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;

            var canvasObject = Track(new GameObject("LcCameraCanvas", typeof(RectTransform)));
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 5f;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 2f;
            CreateText(canvas.transform, "LcLabel", "Camera text", new Vector2(40f, 30f), new Vector2(200f, 50f));
            yield return Settle();

            yield return CaptureSuccess();

            JsonValue node = NodeByPathEnd("/LcCameraCanvas[0]/LcLabel[0]");
            int h = Screen.height;
            // The canvas covers the camera view, 2 screen pixels per canvas unit: x 80..480, y 60..160 (origin bottom-left).
            AssertRect(node, 80, h - 160, 400, 100);
            Assert.IsFalse(node.ContainsKey("corners"));
        }

        [UnityTest]
        public IEnumerator WorldSpace_RotatedPerspective_CornersWritten()
        {
            var cameraObject = Track(new GameObject("LcPerspectiveCamera"));
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = false;
            camera.fieldOfView = 60f;

            var canvasObject = Track(new GameObject("LcWorldCanvas", typeof(RectTransform)));
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camera;
            var canvasRect = (RectTransform)canvasObject.transform;
            canvasRect.sizeDelta = new Vector2(400f, 200f);
            canvasRect.position = Vector3.zero;
            canvasRect.rotation = Quaternion.Euler(20f, 35f, 10f);
            canvasRect.localScale = new Vector3(0.01f, 0.01f, 0.01f);
            Text text = CreateText(canvas.transform, "LcLabel", "World text", new Vector2(50f, 50f), new Vector2(300f, 100f));
            yield return Settle();

            var world = new Vector3[4];
            text.rectTransform.GetWorldCorners(world);
            int h = Screen.height;
            var expected = new Vector2[4];
            int[] order = { 1, 2, 3, 0 }; // top-left, top-right, bottom-right, bottom-left
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = camera.WorldToScreenPoint(world[order[i]]);
                expected[i] = new Vector2(p.x, h - p.y);
            }

            yield return CaptureSuccess();

            JsonValue node = NodeByPathEnd("/LcWorldCanvas[0]/LcLabel[0]");
            Assert.IsTrue(node.ContainsKey("corners"), "rotated box has corners");
            JsonValue corners = Member(node, "corners");
            Assert.AreEqual(4, corners.Items.Count);
            double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
            for (int i = 0; i < 4; i++)
            {
                double x = Number(corners.Items[i].Items[0]);
                double y = Number(corners.Items[i].Items[1]);
                Assert.AreEqual(expected[i].x, x, 1.0, "corner " + i + " x");
                Assert.AreEqual(expected[i].y, y, 1.0, "corner " + i + " y");
                minX = System.Math.Min(minX, x);
                minY = System.Math.Min(minY, y);
                maxX = System.Math.Max(maxX, x);
                maxY = System.Math.Max(maxY, y);
            }
            AssertRect(node, minX, minY, maxX - minX, maxY - minY, 0.02);
        }

        [UnityTest]
        public IEnumerator PxPerUnit_NonUniformScale()
        {
            Canvas canvas = CreateOverlayCanvas("LcScaleCanvas", 1.5f);
            Text text = CreateText(canvas.transform, "LcLabel", "Scaled text", new Vector2(40f, 30f), new Vector2(200f, 50f));
            text.rectTransform.localScale = new Vector3(2f, 0.5f, 1f);
            yield return Settle();

            yield return CaptureSuccess();

            JsonValue node = NodeByPathEnd("/LcScaleCanvas[0]/LcLabel[0]");
            Assert.AreEqual(0.75, Number(Member(node, "pxPerUnit")), 0.01);
        }

        [UnityTest]
        public IEnumerator ImageLargerThanScreen_CoordinatesScaled()
        {
            Canvas canvas = CreateOverlayCanvas("LcImageCanvas", 1.5f);
            Text text = CreateText(canvas.transform, "LcLabel", "Image scale text", new Vector2(40f, 30f), new Vector2(200f, 50f));
            text.rectTransform.localScale = new Vector3(1f, 0.8f, 1f);
            yield return Settle();

            ImageScale = 1;
            yield return CaptureSuccess();
            JsonValue single = NodeByPathEnd("/LcImageCanvas[0]/LcLabel[0]");
            JsonValue singleImage = Member(Member(Doc, "images"), "full");

            ImageScale = 2;
            yield return CaptureSuccess();
            JsonValue doubled = NodeByPathEnd("/LcImageCanvas[0]/LcLabel[0]");
            JsonValue doubledImage = Member(Member(Doc, "images"), "full");

            Assert.AreEqual(2 * Number(Member(singleImage, "width")), Number(Member(doubledImage, "width")));
            Assert.AreEqual(2 * Number(Member(singleImage, "height")), Number(Member(doubledImage, "height")));
            foreach (string field in new[] { "x", "y", "w", "h" })
            {
                double a = Number(Member(Member(single, "rect"), field));
                double b = Number(Member(Member(doubled, "rect"), field));
                Assert.AreEqual(2 * a, b, 1.0, "rect." + field);
            }
            Assert.AreEqual(2 * Number(Member(single, "pxPerUnit")), Number(Member(doubled, "pxPerUnit")), 1.0, "pxPerUnit");
        }

        [UnityTest]
        public IEnumerator WorldSpaceNoCamera_CaptureFails_NoDirectory()
        {
            foreach (Camera camera in Camera.allCameras)
            {
                if (!camera.CompareTag("MainCamera")) continue;
                Camera retagged = camera;
                retagged.tag = "Untagged";
                OnCleanup(() => { if (retagged != null) retagged.tag = "MainCamera"; });
            }
            Assert.IsNull(Camera.main, "test setup: no camera tagged MainCamera");

            var canvasObject = Track(new GameObject("LcNoCameraCanvas", typeof(RectTransform)));
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvasObject.transform).sizeDelta = new Vector2(400f, 200f);
            Text text = CreateText(canvas.transform, "LcLabel", "No camera", new Vector2(10f, 10f), new Vector2(200f, 50f));
            Canvas overlay = CreateOverlayCanvas("LcOtherCanvas");
            Text other = CreateText(overlay.transform, "LcOther", "Other", new Vector2(10f, 10f), new Vector2(200f, 50f));
            yield return Settle();
            text.canvasRenderer.SetAlpha(0.8f);
            other.canvasRenderer.SetAlpha(0.6f);
            Time.timeScale = 0.5f;

            ExpectCaptureFailedLog();
            yield return Capture();

            Assert.IsFalse(LastResult.Succeeded);
            StringAssert.Contains("LcNoCameraCanvas[0]/LcLabel[0]", LastResult.Error);
            AssertStateRestored(0.5f, Alpha(text, 0.8f), Alpha(other, 0.6f));
            AssertNoNewDirectory();
        }
    }
}
