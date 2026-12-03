#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using LocCapture.Core;
using UnityEngine;
using UnityEngine.UI;

namespace LocCapture.Capture
{
    /// <summary><c>UnityEngine.UI.Text</c> and its subclasses.</summary>
    internal sealed class LegacyTextSource : ITextSource
    {
        public const string RegistrationName = "unity-ui-text";

        public void Find(List<TextComponent> results)
        {
            Text[] found = Object.FindObjectsByType<Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (Text text in found)
            {
                if (text != null) results.Add(new LegacyTextComponent(text));
            }
        }
    }

    internal sealed class LegacyTextComponent : TextComponent
    {
        private readonly Text _text;

        public LegacyTextComponent(Text text) : base(text)
        {
            _text = text;
        }

        public override string Text => _text.text ?? "";

        public override TextStyleInfo ReadStyle()
        {
            Text t = _text;
            bool bestFit = t.resizeTextForBestFit;

            double fontSize = t.fontSize;
            if (bestFit)
            {
                int used = t.cachedTextGenerator.fontSizeUsedForBestFit;
                float pixelsPerUnit = t.pixelsPerUnit;
                if (used > 0 && pixelsPerUnit > 0f) fontSize = used / (double)pixelsPerUnit;
            }

            var style = new CaptureStyle
            {
                Font = new CaptureFont { Name = t.font != null ? t.font.name : "", AssetPath = null, Guid = null },
                FontSize = fontSize,
                AutoSize = bestFit ? new CaptureAutoSize { Min = t.resizeTextMinSize, Max = t.resizeTextMaxSize } : null,
                FontStyle = StyleMapping.FontStyleLegacy(t.fontStyle),
                Align = StyleMapping.AlignLegacy(t.alignment),
                Wrap = StyleMapping.WrapLegacy(t.horizontalOverflow),
                LineSpacing = StyleMapping.LineSpacingLegacy(t.lineSpacing),
                CharacterSpacing = StyleMapping.CharacterSpacingLegacy(),
                Color = StyleMapping.ColorToHexRgba(t.color),
                RichText = t.supportRichText,
            };

            JsonValue native = JsonValue.NewObject()
                .Add("horizontalOverflow", t.horizontalOverflow.ToString())
                .Add("verticalOverflow", t.verticalOverflow.ToString())
                .Add("resizeTextForBestFit", bestFit)
                .Add("alignByGeometry", t.alignByGeometry);

            return new TextStyleInfo
            {
                Style = style,
                Overflow = StyleMapping.OverflowLegacy(bestFit, t.verticalOverflow, t.horizontalOverflow),
                Native = native,
            };
        }

        public override void GetRenderers(List<CanvasRenderer> renderers)
        {
            renderers.Add(_text.canvasRenderer);
        }
    }
}
#endif
