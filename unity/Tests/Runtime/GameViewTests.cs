using System.Collections;
using System.IO;
using LocCapture.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace LocCapture.Tests
{
    /// <summary>Real screenshots; these need a Game view and are ignored in batch mode.</summary>
    [Category("GameView")]
    public class GameViewTests : CaptureTestBase
    {
        private Canvas _canvas;
        private Image _panel;
        private Text _text;

        private IEnumerator BuildScreen()
        {
            UseRealScreenshots();
            _canvas = CreateOverlayCanvas("LcGameViewCanvas");

            var panelObject = new GameObject("LcPanel", typeof(RectTransform));
            panelObject.transform.SetParent(_canvas.transform, false);
            var panelRect = (RectTransform)panelObject.transform;
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.zero;
            panelRect.pivot = Vector2.zero;
            panelRect.anchoredPosition = new Vector2(10f, 10f);
            panelRect.sizeDelta = new Vector2(400f, 150f);
            _panel = panelObject.AddComponent<Image>();
            _panel.color = new Color(0.1f, 0.2f, 0.5f, 1f);

            _text = CreateText(_canvas.transform, "LcLabel", "WWW", new Vector2(20f, 30f), new Vector2(180f, 110f));
            _text.fontSize = 60;
            _text.fontStyle = FontStyle.Bold;
            _text.color = Color.white;
            _text.alignment = TextAnchor.MiddleLeft;
            _text.horizontalOverflow = HorizontalWrapMode.Overflow;
            yield return Settle();
        }

        [UnityTest]
        public IEnumerator RealCapture_TwoImagesSameSize()
        {
            if (Application.isBatchMode) Assert.Ignore("needs Game view");
            yield return BuildScreen();

            yield return CaptureSuccess();

            JsonValue images = Member(Doc, "images");
            JsonValue full = Member(images, "full");
            JsonValue noText = Member(images, "noText");
            Assert.AreEqual(JsonValueKind.Object, noText.Kind, "images.noText");
            Vector2Int fullSize = PngSize(Path.Combine(LastResult.Directory, "screen_full.png"));
            Vector2Int noTextSize = PngSize(Path.Combine(LastResult.Directory, "screen_notext.png"));
            Assert.AreEqual(fullSize, noTextSize, "both images have the same size");
            Assert.AreEqual(fullSize.x, Number(Member(full, "width")));
            Assert.AreEqual(fullSize.y, Number(Member(full, "height")));
            Assert.AreEqual(noTextSize.x, Number(Member(noText, "width")));
            Assert.AreEqual(noTextSize.y, Number(Member(noText, "height")));
        }

        [UnityTest]
        public IEnumerator RealCapture_TextDiffers_BackgroundSame()
        {
            if (Application.isBatchMode) Assert.Ignore("needs Game view");
            yield return BuildScreen();

            yield return CaptureSuccess();

            Texture2D full = Load(Path.Combine(LastResult.Directory, "screen_full.png"));
            Texture2D noText = Load(Path.Combine(LastResult.Directory, "screen_notext.png"));
            try
            {
                JsonValue rect = Member(NodeByPathEnd("/LcGameViewCanvas[0]/LcLabel[0]"), "rect");
                RectInt textArea = new RectInt(
                    (int)Number(Member(rect, "x")), (int)Number(Member(rect, "y")),
                    (int)Number(Member(rect, "w")), (int)Number(Member(rect, "h")));

                // Panel area right of the text: layout x 250..400, y 20..150 (screen, origin bottom-left).
                double sx = full.width / (double)Screen.width;
                double sy = full.height / (double)Screen.height;
                RectInt backgroundArea = new RectInt(
                    (int)(250 * sx), (int)(full.height - 150 * sy),
                    (int)(150 * sx), (int)(130 * sy));

                Assert.Greater(MeanDifference(full, noText, textArea), 0.05, "text area differs");
                Assert.Less(MeanDifference(full, noText, backgroundArea), 0.01, "background area is the same");
            }
            finally
            {
                Object.Destroy(full);
                Object.Destroy(noText);
            }
        }

        [UnityTest]
        public IEnumerator RealCapture_StateRestored()
        {
            if (Application.isBatchMode) Assert.Ignore("needs Game view");
            yield return BuildScreen();
            _text.canvasRenderer.SetAlpha(0.8f);
            Time.timeScale = 0.5f;

            yield return CaptureSuccess();

            AssertStateRestored(0.5f, Alpha(_text, 0.8f), Alpha(_panel, 1f));
        }

        private static Texture2D Load(string file)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(file)), "PNG loads: " + file);
            return texture;
        }

        /// <summary>Mean absolute RGB difference (0..1) inside an area given in image pixels, origin top-left.</summary>
        private static double MeanDifference(Texture2D a, Texture2D b, RectInt area)
        {
            int xMin = Mathf.Clamp(area.xMin, 0, a.width);
            int xMax = Mathf.Clamp(area.xMax, 0, a.width);
            int yMin = Mathf.Clamp(area.yMin, 0, a.height);
            int yMax = Mathf.Clamp(area.yMax, 0, a.height);
            Assert.Greater(xMax - xMin, 0, "area width");
            Assert.Greater(yMax - yMin, 0, "area height");

            double sum = 0;
            int count = 0;
            for (int y = yMin; y < yMax; y++)
            {
                int textureY = a.height - 1 - y;
                for (int x = xMin; x < xMax; x++)
                {
                    Color ca = a.GetPixel(x, textureY);
                    Color cb = b.GetPixel(x, textureY);
                    sum += Mathf.Abs(ca.r - cb.r) + Mathf.Abs(ca.g - cb.g) + Mathf.Abs(ca.b - cb.b);
                    count += 3;
                }
            }
            return sum / count;
        }
    }
}
