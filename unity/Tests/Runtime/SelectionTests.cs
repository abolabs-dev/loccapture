using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace LocCapture.Tests
{
    public class SelectionTests : CaptureTestBase
    {
        [UnityTest]
        public IEnumerator InactiveDisabledOrNoCanvas_Excluded()
        {
            Canvas canvas = CreateOverlayCanvas("LcSelectCanvas");
            CreateText(canvas.transform, "LcVisible", "Visible", new Vector2(10f, 10f), new Vector2(200f, 40f));
            Text inactive = CreateText(canvas.transform, "LcInactiveObject", "Inactive", new Vector2(10f, 60f), new Vector2(200f, 40f));
            Text disabled = CreateText(canvas.transform, "LcDisabledComponent", "Disabled", new Vector2(10f, 110f), new Vector2(200f, 40f));
            inactive.gameObject.SetActive(false);
            disabled.enabled = false;

            Canvas offCanvas = CreateOverlayCanvas("LcDisabledCanvas");
            CreateText(offCanvas.transform, "LcOnDisabledCanvas", "No canvas", new Vector2(10f, 10f), new Vector2(200f, 40f));
            offCanvas.enabled = false;
            yield return Settle();

            yield return CaptureSuccess();

            NodeByPathEnd("/LcSelectCanvas[0]/LcVisible[0]");
            foreach (string path in NodePaths())
            {
                StringAssert.DoesNotContain("LcInactiveObject", path);
                StringAssert.DoesNotContain("LcDisabledComponent", path);
                StringAssert.DoesNotContain("LcOnDisabledCanvas", path);
            }
        }
    }
}
