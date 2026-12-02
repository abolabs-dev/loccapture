using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LocCapture.Samples.Demo
{
    /// <summary>
    /// A stand-in for a game's own text service: a fixed table from key to display text.
    /// Every display text differs from its key, so a captured text never equals the key that produced it.
    /// </summary>
    public static class DemoTextService
    {
        private static readonly Dictionary<string, string> Texts = new Dictionary<string, string>
        {
            { "demo.start", "Start Game" },
            { "Options", "Settings" },
            { "Quit", "Exit" },
            { "demo.shop", "Shop" },
            { "demo.help", "Help" },
            { "demo.about", "About" },
        };

        /// <summary>Looks up the display text of <paramref name="key"/>.</summary>
        public static bool TryGetText(string key, out string text)
        {
            if (key != null && Texts.TryGetValue(key, out text)) return true;
            text = null;
            return false;
        }

        /// <summary>Writes the display text of <paramref name="key"/> to <paramref name="target"/>; logs a warning when the key is unknown.</summary>
        public static void Apply(Text target, string key, Object context)
        {
            if (target == null)
            {
                Debug.LogWarning("[LocCapture Demo] No Text component next to the demo key component.", context);
                return;
            }
            if (TryGetText(key, out string text))
            {
                target.text = text;
                return;
            }
            Debug.LogWarning("[LocCapture Demo] The demo text service has no text for key '" + key + "'.", context);
        }
    }
}
