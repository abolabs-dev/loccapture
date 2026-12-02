using UnityEngine;
using UnityEngine.UI;

namespace LocCapture.Tests
{
    /// <summary>Test fixture: when switched on, writes the Text renderer's alpha back to 1 in every LateUpdate.</summary>
    public class LcFixtureAlphaReset : MonoBehaviour
    {
        public bool resetAlpha;

        private void LateUpdate()
        {
            if (!resetAlpha) return;
            Text text = GetComponent<Text>();
            if (text != null) text.canvasRenderer.SetAlpha(1f);
        }
    }
}
