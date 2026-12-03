#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using LocCapture.Core;
using TMPro;
using UnityEngine;

namespace LocCapture.Capture
{
    /// <summary>
    /// <c>TMPro.TextMeshProUGUI</c> and its subclasses. Reads only the components themselves:
    /// no TMP_Settings access, no TMP objects or assets are created. With no TMP component in the
    /// scenes, the single search is the only thing done.
    /// </summary>
    internal sealed class TmpTextSource : ITextSource
    {
        public const string RegistrationName = "textmeshpro-ugui";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            LocCaptureRegistry.RegisterTextSource(RegistrationName, new TmpTextSource());
        }

        public void Find(List<TextComponent> results)
        {
            TextMeshProUGUI[] found = UnityEngine.Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            if (found.Length == 0) return;
            foreach (TextMeshProUGUI text in found)
            {
                if (text != null) results.Add(new TmpTextComponent(text));
            }
        }
    }

    internal sealed class TmpTextComponent : TextComponent
    {
        private static readonly FontStyles[] StyleFlags = (FontStyles[])Enum.GetValues(typeof(FontStyles));

        private readonly TextMeshProUGUI _text;

        public TmpTextComponent(TextMeshProUGUI text) : base(text)
        {
            _text = text;
        }

        public override string Text => _text.text ?? "";

        public override TextStyleInfo ReadStyle()
        {
            TextMeshProUGUI t = _text;
            bool autoSizing = t.enableAutoSizing;
            string wrappingMode = t.textWrappingMode.ToString();
            string overflowMode = t.overflowMode.ToString();

            var flagNames = new List<string>();
            FontStyles fontStyle = t.fontStyle;
            foreach (FontStyles flag in StyleFlags)
            {
                if (flag == FontStyles.Normal) continue;
                if ((fontStyle & flag) == flag) flagNames.Add(flag.ToString());
            }

            var style = new CaptureStyle
            {
                Font = new CaptureFont { Name = t.font != null ? t.font.name : "", AssetPath = null, Guid = null },
                FontSize = t.fontSize,
                AutoSize = autoSizing ? new CaptureAutoSize { Min = t.fontSizeMin, Max = t.fontSizeMax } : null,
                FontStyle = StyleMapping.FontStyleTmp(flagNames),
                Align = StyleMapping.AlignTmp(t.horizontalAlignment.ToString(), t.verticalAlignment.ToString()),
                Wrap = StyleMapping.WrapTmp(wrappingMode),
                LineSpacing = StyleMapping.LineSpacingTmp(t.lineSpacing),
                CharacterSpacing = StyleMapping.CharacterSpacingTmp(t.characterSpacing),
                Color = StyleMapping.ColorToHexRgba(t.color),
                RichText = t.richText,
            };

            Vector4 margin = t.margin;
            JsonValue native = JsonValue.NewObject()
                .Add("overflowMode", overflowMode)
                .Add("enableAutoSizing", autoSizing)
                .Add("textWrappingMode", wrappingMode)
                .Add("margin", JsonValue.NewArray().Add(margin.x).Add(margin.y).Add(margin.z).Add(margin.w));

            return new TextStyleInfo
            {
                Style = style,
                Overflow = StyleMapping.OverflowTmp(autoSizing, overflowMode),
                Native = native,
            };
        }

        public override void GetRenderers(List<CanvasRenderer> renderers)
        {
            renderers.Add(_text.canvasRenderer);
            foreach (TMP_SubMeshUI subMesh in _text.GetComponentsInChildren<TMP_SubMeshUI>(true))
            {
                renderers.Add(subMesh != null ? subMesh.canvasRenderer : null);
            }
        }
    }
}
#endif
