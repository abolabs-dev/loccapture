#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LocCapture.Core
{
    /// <summary>
    /// Writes capture.json (spec §4 - §13): fixed field order, two-space indent, LF, UTF-8 without BOM.
    /// All checks run before any output is produced; on any error an exception is thrown and nothing is returned.
    /// </summary>
    internal static class CaptureJsonWriter
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false, true);

        /// <summary>Serializes to UTF-8 bytes without BOM.</summary>
        public static byte[] Serialize(CaptureDocument document)
        {
            string text = SerializeToString(document);
            try
            {
                return Utf8NoBom.GetBytes(text);
            }
            catch (EncoderFallbackException e)
            {
                throw new LocCaptureException("capture.json contains text that cannot be encoded as UTF-8 (for example a lone surrogate).", e);
            }
        }

        /// <summary>Serializes to a string (LF line endings, final LF).</summary>
        public static string SerializeToString(CaptureDocument document)
        {
            if (document == null) throw new LocCaptureException("Capture document is null.");
            Validate(document);
            JsonValue tree = Build(document);
            var sb = new StringBuilder(16 * 1024);
            WriteValue(sb, tree, 0, "$");
            sb.Append('\n');
            return sb.ToString();
        }

        // ------------------------------------------------------------------
        // Checks that run before output (B-6, §12)
        // ------------------------------------------------------------------

        private static void Validate(CaptureDocument document)
        {
            if (document.Nodes != null)
            {
                var pairs = new List<KeyValuePair<string, string>>(document.Nodes.Count);
                foreach (CaptureNode node in document.Nodes)
                {
                    if (node == null) continue;
                    pairs.Add(new KeyValuePair<string, string>(node.Id, node.Path));
                }
                CapturePath.EnsureUniqueIds(pairs);
            }

            CaptureImages images = document.Images;
            if (images != null && images.NoText != null)
            {
                if (images.Full == null)
                    throw new LocCaptureException("images.noText is set but images.full is null.");
                if (images.NoText.Width != images.Full.Width || images.NoText.Height != images.Full.Height)
                    throw new LocCaptureException(
                        "images.noText size " + images.NoText.Width + "x" + images.NoText.Height +
                        " differs from images.full size " + images.Full.Width + "x" + images.Full.Height + ".");
            }

            if (document.CapturedAt.Kind != DateTimeKind.Utc)
                throw new LocCaptureException("capturedAt must be a UTC DateTime (Kind = Utc), got Kind = " + document.CapturedAt.Kind + ".");
        }

        // ------------------------------------------------------------------
        // Model -> ordered tree
        // ------------------------------------------------------------------

        private static JsonValue Build(CaptureDocument d)
        {
            JsonValue root = JsonValue.NewObject();
            root.Add("specVersion", d.SpecVersion);
            root.Add("tool", NameVersion(d.Tool));
            root.Add("engine", NameVersion(d.Engine));
            root.Add("app", App(d.App));
            root.Add("capturedAt", FormatCapturedAt(d.CapturedAt));
            if (d.Label != null) root.Add("label", d.Label);
            if (d.Session != null) root.Add("session", Session(d.Session));
            root.Add("scenes", Scenes(d.Scenes));
            root.Add("locale", Locale(d.Locale));
            root.Add("screen", Screen(d.Screen));
            root.Add("images", Images(d.Images));
            root.Add("nodes", Nodes(d.Nodes));
            if (d.Extensions != null) root.Add("extensions", CheckObject(d.Extensions, "extensions"));
            return root;
        }

        private static JsonValue NameVersion(CaptureNameVersion v)
        {
            if (v == null) return JsonValue.Null;
            return JsonValue.NewObject()
                .Add("name", v.Name)
                .Add("version", v.Version);
        }

        private static JsonValue App(CaptureApp a)
        {
            if (a == null) return JsonValue.Null;
            return JsonValue.NewObject()
                .Add("name", a.Name)
                .Add("version", a.Version)
                .Add("platform", a.Platform)
                .Add("runMode", a.RunMode);
        }

        private static JsonValue Session(CaptureSession s)
        {
            return JsonValue.NewObject()
                .Add("id", s.Id)
                .Add("sequence", Int(s.Sequence));
        }

        private static JsonValue Scenes(CaptureScenes s)
        {
            if (s == null) return JsonValue.Null;
            JsonValue loaded;
            if (s.Loaded == null)
            {
                loaded = JsonValue.Null;
            }
            else
            {
                loaded = JsonValue.NewArray();
                foreach (CaptureLoadedScene scene in s.Loaded)
                {
                    if (scene == null) { loaded.Add(JsonValue.Null); continue; }
                    loaded.Add(JsonValue.NewObject()
                        .Add("segment", scene.Segment)
                        .Add("name", scene.Name)
                        .Add("path", scene.Path));
                }
            }
            return JsonValue.NewObject()
                .Add("active", s.Active)
                .Add("loaded", loaded);
        }

        private static JsonValue Locale(CaptureLocale l)
        {
            if (l == null) return JsonValue.Null;
            return JsonValue.NewObject()
                .Add("code", l.Code)
                .Add("source", l.Source);
        }

        private static JsonValue Screen(CaptureScreen s)
        {
            if (s == null) return JsonValue.Null;
            JsonValue o = JsonValue.NewObject()
                .Add("width", Int(s.Width))
                .Add("height", Int(s.Height))
                .Add("dpi", s.Dpi.HasValue ? Dec(s.Dpi.Value, "screen.dpi") : JsonValue.Null);
            if (s.SafeArea != null) o.Add("safeArea", Rect(s.SafeArea, "screen.safeArea"));
            return o;
        }

        private static JsonValue Images(CaptureImages i)
        {
            if (i == null) return JsonValue.Null;
            return JsonValue.NewObject()
                .Add("full", Image(i.Full))
                .Add("noText", Image(i.NoText));
        }

        private static JsonValue Image(CaptureImage i)
        {
            if (i == null) return JsonValue.Null;
            return JsonValue.NewObject()
                .Add("file", i.File)
                .Add("width", Int(i.Width))
                .Add("height", Int(i.Height));
        }

        private static JsonValue Nodes(List<CaptureNode> nodes)
        {
            if (nodes == null) return JsonValue.Null;
            JsonValue array = JsonValue.NewArray();
            for (int i = 0; i < nodes.Count; i++)
            {
                array.Add(Node(nodes[i], "nodes[" + i + "]"));
            }
            return array;
        }

        private static JsonValue Node(CaptureNode n, string where)
        {
            if (n == null) return JsonValue.Null;
            JsonValue o = JsonValue.NewObject()
                .Add("id", n.Id)
                .Add("path", n.Path)
                .Add("component", n.Component)
                .Add("text", n.Text)
                .Add("key", Key(n.Key))
                .Add("rect", n.Rect == null ? JsonValue.Null : Rect(n.Rect, where + ".rect"));
            if (n.Corners != null) o.Add("corners", Corners(n.Corners, where + ".corners"));
            o.Add("pxPerUnit", Dec(n.PxPerUnit, where + ".pxPerUnit"));
            o.Add("overflow", n.Overflow);
            o.Add("style", Style(n.Style, where + ".style"));
            if (n.Canvas != null) o.Add("canvas", Canvas(n.Canvas));
            if (n.Native != null) o.Add("native", CheckObject(n.Native, where + ".native"));
            if (n.Extensions != null) o.Add("extensions", CheckObject(n.Extensions, where + ".extensions"));
            return o;
        }

        private static JsonValue Key(CaptureKey k)
        {
            if (k == null) return JsonValue.Null;
            JsonValue o = JsonValue.NewObject()
                .Add("source", k.Source)
                .Add("table", k.Table);
            if (k.TableId != null) o.Add("tableId", k.TableId);
            o.Add("entry", k.Entry);
            if (k.EntryId != null) o.Add("entryId", k.EntryId);
            o.Add("raw", k.Raw);
            return o;
        }

        private static JsonValue Rect(CaptureRect r, string where)
        {
            return JsonValue.NewObject()
                .Add("x", Coord(r.X, where + ".x"))
                .Add("y", Coord(r.Y, where + ".y"))
                .Add("w", Coord(r.W, where + ".w"))
                .Add("h", Coord(r.H, where + ".h"));
        }

        private static JsonValue Corners(List<CapturePoint> corners, string where)
        {
            JsonValue array = JsonValue.NewArray();
            for (int i = 0; i < corners.Count; i++)
            {
                CapturePoint p = corners[i];
                if (p == null) { array.Add(JsonValue.Null); continue; }
                array.Add(JsonValue.NewArray()
                    .Add(Coord(p.X, where + "[" + i + "][0]"))
                    .Add(Coord(p.Y, where + "[" + i + "][1]")));
            }
            return array;
        }

        private static JsonValue Style(CaptureStyle s, string where)
        {
            if (s == null) return JsonValue.Null;

            JsonValue font = s.Font == null
                ? JsonValue.Null
                : JsonValue.NewObject()
                    .Add("name", s.Font.Name)
                    .Add("assetPath", s.Font.AssetPath)
                    .Add("guid", s.Font.Guid);

            JsonValue autoSize = s.AutoSize == null
                ? JsonValue.Null
                : JsonValue.NewObject()
                    .Add("min", Dec(s.AutoSize.Min, where + ".autoSize.min"))
                    .Add("max", Dec(s.AutoSize.Max, where + ".autoSize.max"));

            JsonValue fontStyle;
            if (s.FontStyle == null)
            {
                fontStyle = JsonValue.Null;
            }
            else
            {
                fontStyle = JsonValue.NewArray();
                foreach (string f in s.FontStyle) fontStyle.Add(f);
            }

            JsonValue align = s.Align == null
                ? JsonValue.Null
                : JsonValue.NewObject()
                    .Add("horizontal", s.Align.Horizontal)
                    .Add("vertical", s.Align.Vertical);

            return JsonValue.NewObject()
                .Add("font", font)
                .Add("fontSize", Dec(s.FontSize, where + ".fontSize"))
                .Add("autoSize", autoSize)
                .Add("fontStyle", fontStyle)
                .Add("align", align)
                .Add("wrap", s.Wrap)
                .Add("lineSpacing", Spacing(s.LineSpacing, where + ".lineSpacing"))
                .Add("characterSpacing", Spacing(s.CharacterSpacing, where + ".characterSpacing"))
                .Add("color", s.Color)
                .Add("richText", s.RichText);
        }

        private static JsonValue Spacing(CaptureSpacing s, string where)
        {
            if (s == null) return JsonValue.Null;
            return JsonValue.NewObject()
                .Add("value", Dec(s.Value, where + ".value"))
                .Add("unit", s.Unit);
        }

        private static JsonValue Canvas(CaptureCanvas c)
        {
            JsonValue o = JsonValue.NewObject()
                .Add("path", c.Path)
                .Add("renderMode", c.RenderMode);
            if (c.SortingLayer != null) o.Add("sortingLayer", c.SortingLayer);
            if (c.SortingOrder.HasValue) o.Add("sortingOrder", Int(c.SortingOrder.Value));
            return o;
        }

        private static JsonValue CheckObject(JsonValue value, string where)
        {
            if (value.Kind != JsonValueKind.Object)
                throw new LocCaptureException(where + " must be a JSON object, got " + value.Kind + ".");
            return value;
        }

        private static JsonValue Int(long v) => JsonValue.FromPreformattedNumber(FormatInteger(v));
        private static JsonValue Coord(double v, string where) => JsonValue.FromPreformattedNumber(FormatRounded(v, 2, where));
        private static JsonValue Dec(double v, string where) => JsonValue.FromPreformattedNumber(FormatRounded(v, 4, where));

        // ------------------------------------------------------------------
        // Number, date and string formatting
        // ------------------------------------------------------------------

        /// <summary>Integer field.</summary>
        public static string FormatInteger(long value)
        {
            return value.ToString(Inv);
        }

        /// <summary>Coordinate (rect, corners, safeArea): 2 decimals, midpoint away from zero.</summary>
        public static string FormatCoordinate(double value)
        {
            return FormatRounded(value, 2, "coordinate");
        }

        /// <summary>Other fractional fields (pxPerUnit, fontSize, autoSize, spacing values, dpi): 4 decimals.</summary>
        public static string FormatDecimal(double value)
        {
            return FormatRounded(value, 4, "number");
        }

        private static string FormatRounded(double value, int decimals, string where)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                throw new LocCaptureException(where + " is " + value.ToString(Inv) + "; NaN and Infinity are not allowed.");

            // Values this large have no fractional digits to round; System.Decimal could also overflow.
            if (Math.Abs(value) >= 1e15)
                return value.ToString("R", Inv);

            // decimal keeps the rounding exact in base 10 (no binary midpoint surprises).
            decimal d = decimal.Round((decimal)value, decimals, MidpointRounding.AwayFromZero);
            if (d == 0m) return "0";
            return d.ToString(decimals == 2 ? "0.##" : "0.####", Inv);
        }

        /// <summary>UTC, whole seconds: yyyy-MM-ddTHH:mm:ssZ.</summary>
        public static string FormatCapturedAt(DateTime value)
        {
            if (value.Kind != DateTimeKind.Utc)
                throw new LocCaptureException("capturedAt must be a UTC DateTime (Kind = Utc), got Kind = " + value.Kind + ".");
            return value.ToString("yyyy'-'MM'-'dd'T'HH':'mm':'ss'Z'", Inv);
        }

        /// <summary>A JSON string literal including the quotes.</summary>
        public static string QuoteString(string value)
        {
            if (value == null) throw new LocCaptureException("Cannot quote a null string.");
            var sb = new StringBuilder(value.Length + 2);
            AppendQuoted(sb, value);
            return sb.ToString();
        }

        /// <summary>Formats any value (scalars as one token, containers indented from level 0).</summary>
        public static string FormatValue(JsonValue value)
        {
            var sb = new StringBuilder();
            WriteValue(sb, value ?? JsonValue.Null, 0, "value");
            return sb.ToString();
        }

        private static void AppendQuoted(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                        {
                            sb.Append("\\u");
                            sb.Append(((int)c).ToString("x4", Inv));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            sb.Append('"');
        }

        // ------------------------------------------------------------------
        // Tree -> text
        // ------------------------------------------------------------------

        private static void WriteValue(StringBuilder sb, JsonValue v, int indent, string where)
        {
            switch (v.Kind)
            {
                case JsonValueKind.Null:
                    sb.Append("null");
                    break;
                case JsonValueKind.Bool:
                    sb.Append(v.BoolValue ? "true" : "false");
                    break;
                case JsonValueKind.String:
                    AppendQuoted(sb, v.StringValue);
                    break;
                case JsonValueKind.Integer:
                    sb.Append(v.LongValue.ToString(Inv));
                    break;
                case JsonValueKind.Float:
                {
                    float f = v.FloatValue;
                    if (float.IsNaN(f) || float.IsInfinity(f))
                        throw new LocCaptureException(where + " is " + f.ToString(Inv) + "; NaN and Infinity are not allowed.");
                    sb.Append(f.ToString("R", Inv));
                    break;
                }
                case JsonValueKind.Double:
                {
                    double d = v.DoubleValue;
                    if (double.IsNaN(d) || double.IsInfinity(d))
                        throw new LocCaptureException(where + " is " + d.ToString(Inv) + "; NaN and Infinity are not allowed.");
                    sb.Append(d.ToString("R", Inv));
                    break;
                }
                case JsonValueKind.PreformattedNumber:
                    sb.Append(v.PreformattedToken);
                    break;
                case JsonValueKind.Array:
                {
                    IReadOnlyList<JsonValue> items = v.Items;
                    if (items.Count == 0) { sb.Append("[]"); break; }
                    sb.Append("[\n");
                    for (int i = 0; i < items.Count; i++)
                    {
                        Indent(sb, indent + 1);
                        WriteValue(sb, items[i], indent + 1, where + "[" + i + "]");
                        if (i < items.Count - 1) sb.Append(',');
                        sb.Append('\n');
                    }
                    Indent(sb, indent);
                    sb.Append(']');
                    break;
                }
                case JsonValueKind.Object:
                {
                    IReadOnlyList<KeyValuePair<string, JsonValue>> members = v.Members;
                    if (members.Count == 0) { sb.Append("{}"); break; }
                    sb.Append("{\n");
                    for (int i = 0; i < members.Count; i++)
                    {
                        Indent(sb, indent + 1);
                        AppendQuoted(sb, members[i].Key);
                        sb.Append(": ");
                        WriteValue(sb, members[i].Value, indent + 1, where + "." + members[i].Key);
                        if (i < members.Count - 1) sb.Append(',');
                        sb.Append('\n');
                    }
                    Indent(sb, indent);
                    sb.Append('}');
                    break;
                }
                default:
                    throw new LocCaptureException("Unknown JSON value kind " + v.Kind + " at " + where + ".");
            }
        }

        private static void Indent(StringBuilder sb, int level)
        {
            sb.Append(' ', level * 2);
        }
    }
}
#endif
