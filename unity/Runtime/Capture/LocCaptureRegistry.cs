#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using LocCapture.Core;
using UnityEngine;
using UnityEngine.UI;

namespace LocCapture.Capture
{
    /// <summary>Finds one kind of text component (for example legacy Text or TextMeshProUGUI).</summary>
    internal interface ITextSource
    {
        /// <summary>Adds one entry per component found in the loaded scenes (inactive objects excluded).</summary>
        void Find(List<TextComponent> results);
    }

    /// <summary>One text component found by an <see cref="ITextSource"/>.</summary>
    internal abstract class TextComponent
    {
        protected TextComponent(Graphic graphic)
        {
            Graphic = graphic;
        }

        /// <summary>The component itself. Both legacy Text and TextMeshProUGUI are uGUI graphics.</summary>
        public Graphic Graphic { get; }

        /// <summary>The text as stored in the component.</summary>
        public abstract string Text { get; }

        /// <summary>Normalized style, overflow and the component's own <c>native</c> settings.</summary>
        public abstract TextStyleInfo ReadStyle();

        /// <summary>The canvas renderers that draw this text (entries may be null).</summary>
        public abstract void GetRenderers(List<CanvasRenderer> renderers);
    }

    /// <summary>Result of <see cref="TextComponent.ReadStyle"/>.</summary>
    internal sealed class TextStyleInfo
    {
        public CaptureStyle Style { get; set; }
        public string Overflow { get; set; }
        /// <summary>A JSON object with the component's own settings, in output order.</summary>
        public JsonValue Native { get; set; }
    }

    /// <summary>A key adapter that is not configured by the configuration file (for example Unity Localization).</summary>
    internal interface IKeyAdapter
    {
        /// <summary>The key for the text component, or null when this adapter does not apply.</summary>
        CaptureKey GetKey(Component textComponent);
    }

    /// <summary>An input that starts a capture (for example the Input System F12 key).</summary>
    internal interface ICaptureTrigger
    {
        bool WasTriggeredThisFrame();
    }

    /// <summary>
    /// Registration point for the optional assemblies. Entries are kept in registration order;
    /// registering a name again replaces the earlier entry in place.
    /// </summary>
    internal static class LocCaptureRegistry
    {
        private static readonly List<KeyValuePair<string, ITextSource>> TextSourceEntries = new List<KeyValuePair<string, ITextSource>>
        {
            new KeyValuePair<string, ITextSource>(LegacyTextSource.RegistrationName, new LegacyTextSource()),
        };

        private static readonly List<KeyValuePair<string, IKeyAdapter>> KeyAdapterEntries = new List<KeyValuePair<string, IKeyAdapter>>();
        private static readonly List<KeyValuePair<string, ICaptureTrigger>> TriggerEntries = new List<KeyValuePair<string, ICaptureTrigger>>();

        public static void RegisterTextSource(string name, ITextSource source) => Register(TextSourceEntries, name, source);
        public static void RegisterKeyAdapter(string name, IKeyAdapter adapter) => Register(KeyAdapterEntries, name, adapter);
        public static void RegisterTrigger(string name, ICaptureTrigger trigger) => Register(TriggerEntries, name, trigger);

        public static List<ITextSource> TextSources() => Values(TextSourceEntries);
        public static List<IKeyAdapter> KeyAdapters() => Values(KeyAdapterEntries);
        public static List<ICaptureTrigger> Triggers() => Values(TriggerEntries);

        private static void Register<T>(List<KeyValuePair<string, T>> entries, string name, T value) where T : class
        {
            if (string.IsNullOrEmpty(name)) throw new LocCaptureException("A registration name must not be empty.");
            if (value == null) throw new LocCaptureException("Registration '" + name + "' has no value.");
            for (int i = 0; i < entries.Count; i++)
            {
                if (string.Equals(entries[i].Key, name, System.StringComparison.Ordinal))
                {
                    entries[i] = new KeyValuePair<string, T>(name, value);
                    return;
                }
            }
            entries.Add(new KeyValuePair<string, T>(name, value));
        }

        private static List<T> Values<T>(List<KeyValuePair<string, T>> entries)
        {
            var result = new List<T>(entries.Count);
            foreach (var entry in entries) result.Add(entry.Value);
            return result;
        }
    }
}
#endif
