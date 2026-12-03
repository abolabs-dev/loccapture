#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;

namespace LocCapture.Core
{
    /// <summary>
    /// Maps component settings to normalized fields (spec §9, §10, Appendix A).
    /// Legacy <c>UnityEngine.UI.Text</c> settings come in as Unity enums.
    /// TextMeshPro settings come in as enum names (strings), because TMP types live in an optional assembly.
    /// </summary>
    internal static class StyleMapping
    {
        // ---- Overflow (§9, A.1, A.2) ----

        /// <summary>A.1. <paramref name="horizontalOverflow"/> does not change the result.</summary>
        public static string OverflowLegacy(bool resizeTextForBestFit, VerticalWrapMode verticalOverflow, HorizontalWrapMode horizontalOverflow)
        {
            CheckDefined(horizontalOverflow);
            string vertical;
            switch (verticalOverflow)
            {
                case VerticalWrapMode.Truncate: vertical = "clip"; break;
                case VerticalWrapMode.Overflow: vertical = "visible"; break;
                default: throw Unknown("verticalOverflow", verticalOverflow.ToString());
            }
            return resizeTextForBestFit ? "shrink" : vertical;
        }

        /// <summary>A.2. <paramref name="overflowModeName"/> is a <c>TMPro.TextOverflowModes</c> name.</summary>
        public static string OverflowTmp(bool enableAutoSizing, string overflowModeName)
        {
            string mode;
            switch (overflowModeName)
            {
                case "Overflow": mode = "visible"; break;
                case "Ellipsis": mode = "ellipsis"; break;
                case "Masking": mode = "clip"; break;
                case "Truncate": mode = "clip"; break;
                case "ScrollRect": mode = "visible"; break;
                case "Page": mode = "clip"; break;
                case "Linked": mode = "clip"; break;
                default: throw Unknown("overflowMode", overflowModeName);
            }
            return enableAutoSizing ? "shrink" : mode;
        }

        // ---- Alignment (§10, A.3) ----

        public static CaptureAlign AlignLegacy(TextAnchor anchor)
        {
            switch (anchor)
            {
                case TextAnchor.UpperLeft: return Align("left", "top");
                case TextAnchor.UpperCenter: return Align("center", "top");
                case TextAnchor.UpperRight: return Align("right", "top");
                case TextAnchor.MiddleLeft: return Align("left", "middle");
                case TextAnchor.MiddleCenter: return Align("center", "middle");
                case TextAnchor.MiddleRight: return Align("right", "middle");
                case TextAnchor.LowerLeft: return Align("left", "bottom");
                case TextAnchor.LowerCenter: return Align("center", "bottom");
                case TextAnchor.LowerRight: return Align("right", "bottom");
                default: throw Unknown("alignment", anchor.ToString());
            }
        }

        /// <summary><paramref name="name"/> is a <c>TMPro.HorizontalAlignmentOptions</c> name.</summary>
        public static string AlignHorizontalTmp(string name)
        {
            switch (name)
            {
                case "Left": return "left";
                case "Center": return "center";
                case "Right": return "right";
                case "Justified": return "justified";
                case "Flush": return "flush";
                case "Geometry": return "geometry";
                default: throw Unknown("horizontalAlignment", name);
            }
        }

        /// <summary><paramref name="name"/> is a <c>TMPro.VerticalAlignmentOptions</c> name.</summary>
        public static string AlignVerticalTmp(string name)
        {
            switch (name)
            {
                case "Top": return "top";
                case "Middle": return "middle";
                case "Bottom": return "bottom";
                case "Baseline": return "baseline";
                case "Geometry": return "midline";
                case "Capline": return "capline";
                default: throw Unknown("verticalAlignment", name);
            }
        }

        public static CaptureAlign AlignTmp(string horizontalName, string verticalName)
        {
            return Align(AlignHorizontalTmp(horizontalName), AlignVerticalTmp(verticalName));
        }

        // ---- Font style (§10, A.5) ----

        private static readonly string[] FontStyleOrder =
            { "bold", "italic", "underline", "strikethrough", "upperCase", "lowerCase", "smallCaps" };

        public static List<string> FontStyleLegacy(FontStyle style)
        {
            switch (style)
            {
                case FontStyle.Normal: return new List<string>();
                case FontStyle.Bold: return new List<string> { "bold" };
                case FontStyle.Italic: return new List<string> { "italic" };
                case FontStyle.BoldAndItalic: return new List<string> { "bold", "italic" };
                default: throw Unknown("fontStyle", style.ToString());
            }
        }

        /// <summary>
        /// <paramref name="flagNames"/> are <c>TMPro.FontStyles</c> flag names.
        /// Output has no duplicates and follows the fixed order of §10.
        /// </summary>
        public static List<string> FontStyleTmp(IEnumerable<string> flagNames)
        {
            if (flagNames == null) throw new LocCaptureArgumentException("The list of font style flag names is null.", "flagNames");
            var present = new HashSet<string>(System.StringComparer.Ordinal);
            foreach (string flag in flagNames)
            {
                switch (flag)
                {
                    case "Bold": present.Add("bold"); break;
                    case "Italic": present.Add("italic"); break;
                    case "Underline": present.Add("underline"); break;
                    case "Strikethrough": present.Add("strikethrough"); break;
                    case "UpperCase": present.Add("upperCase"); break;
                    case "LowerCase": present.Add("lowerCase"); break;
                    case "SmallCaps": present.Add("smallCaps"); break;
                    case "Normal":
                    case "Highlight":
                    case "Superscript":
                    case "Subscript":
                        break;
                    default: throw Unknown("fontStyle", flag);
                }
            }
            var result = new List<string>();
            foreach (string name in FontStyleOrder)
            {
                if (present.Contains(name)) result.Add(name);
            }
            return result;
        }

        // ---- Wrapping (§10, A.4) ----

        public static bool WrapLegacy(HorizontalWrapMode horizontalOverflow)
        {
            switch (horizontalOverflow)
            {
                case HorizontalWrapMode.Wrap: return true;
                case HorizontalWrapMode.Overflow: return false;
                default: throw Unknown("horizontalOverflow", horizontalOverflow.ToString());
            }
        }

        /// <summary><paramref name="textWrappingModeName"/> is a <c>TMPro.TextWrappingModes</c> name.</summary>
        public static bool WrapTmp(string textWrappingModeName)
        {
            switch (textWrappingModeName)
            {
                case "Normal": return true;
                case "PreserveWhitespace": return true;
                case "NoWrap": return false;
                case "PreserveWhitespaceNoWrap": return false;
                default: throw Unknown("textWrappingMode", textWrappingModeName);
            }
        }

        /// <summary>Older TextMeshPro versions: <c>enableWordWrapping</c>.</summary>
        public static bool WrapTmp(bool enableWordWrapping)
        {
            return enableWordWrapping;
        }

        // ---- Color (§10) ----

        public static string ColorToHexRgba(float r, float g, float b, float a)
        {
            var sb = new System.Text.StringBuilder(9);
            sb.Append('#');
            AppendChannel(sb, r, "r");
            AppendChannel(sb, g, "g");
            AppendChannel(sb, b, "b");
            AppendChannel(sb, a, "a");
            return sb.ToString();
        }

        public static string ColorToHexRgba(Color color)
        {
            return ColorToHexRgba(color.r, color.g, color.b, color.a);
        }

        private static void AppendChannel(System.Text.StringBuilder sb, float v, string channel)
        {
            if (float.IsNaN(v)) throw new LocCaptureException("Color channel '" + channel + "' is NaN.");
            byte value = (byte)Mathf.Round(Mathf.Clamp01(v) * 255f);
            sb.Append(value.ToString("X2", System.Globalization.CultureInfo.InvariantCulture));
        }

        // ---- Line and character spacing (§10) ----

        public static CaptureSpacing LineSpacingLegacy(float lineSpacing)
        {
            return new CaptureSpacing { Value = lineSpacing, Unit = "multiplier" };
        }

        /// <summary><c>UnityEngine.UI.Text</c> has no character spacing.</summary>
        public static CaptureSpacing CharacterSpacingLegacy()
        {
            return null;
        }

        public static CaptureSpacing LineSpacingTmp(float lineSpacing)
        {
            return new CaptureSpacing { Value = lineSpacing, Unit = "em100" };
        }

        public static CaptureSpacing CharacterSpacingTmp(float characterSpacing)
        {
            return new CaptureSpacing { Value = characterSpacing, Unit = "em100" };
        }

        // ---- helpers ----

        private static CaptureAlign Align(string horizontal, string vertical)
        {
            return new CaptureAlign { Horizontal = horizontal, Vertical = vertical };
        }

        private static void CheckDefined(HorizontalWrapMode mode)
        {
            if (mode != HorizontalWrapMode.Wrap && mode != HorizontalWrapMode.Overflow)
                throw Unknown("horizontalOverflow", mode.ToString());
        }

        private static LocCaptureArgumentException Unknown(string setting, string name)
        {
            string shown = name == null ? "null" : "'" + name + "'";
            return new LocCaptureArgumentException("Unknown value " + shown + " for " + setting + ".", setting);
        }
    }
}
#endif
