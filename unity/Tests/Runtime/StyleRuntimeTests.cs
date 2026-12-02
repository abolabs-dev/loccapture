using System.Collections;
using LocCapture.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace LocCapture.Tests
{
    public class StyleRuntimeTests : CaptureTestBase
    {
        [UnityTest]
        public IEnumerator LegacyBestFit_FontSizeInLocalUnits()
        {
            Canvas canvas = CreateOverlayCanvas("LcBestFitCanvas", 2f);
            Text text = CreateText(canvas.transform, "LcBestFit",
                "This sentence is far too long to fit into the small box at the largest size, so best fit has to shrink it.",
                new Vector2(10f, 10f), new Vector2(160f, 40f));
            text.fontSize = 40;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = 40;
            yield return Settle();
            Assert.AreEqual(2f, canvas.scaleFactor, 1e-4f, "test setup: Canvas Scaler applied");

            yield return CaptureSuccess();

            JsonValue node = NodeByPathEnd("/LcBestFitCanvas[0]/LcBestFit[0]");
            JsonValue style = Member(node, "style");
            JsonValue autoSize = Member(style, "autoSize");
            Assert.AreEqual(10.0, Number(Member(autoSize, "min")));
            Assert.AreEqual(40.0, Number(Member(autoSize, "max")));
            double fontSize = Number(Member(style, "fontSize"));
            Assert.GreaterOrEqual(fontSize, 10.0, "fontSize");
            Assert.Less(fontSize, 40.0, "fontSize");
            Assert.AreEqual("shrink", Member(node, "overflow").StringValue);
        }
    }
}
