#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;

namespace LocCapture.Core
{
    /// <summary>One entry of <c>keyAdapters</c>. Optional fields are null when not configured.</summary>
    internal sealed class KeyAdapterConfig
    {
        public string Component { get; }
        public string KeyField { get; }
        public string TableField { get; }
        public string Table { get; }
        public string FallbackKeyField { get; }

        public KeyAdapterConfig(string component, string keyField, string tableField, string table, string fallbackKeyField)
        {
            Component = component;
            KeyField = keyField;
            TableField = tableField;
            Table = table;
            FallbackKeyField = fallbackKeyField;
        }
    }

    /// <summary>Parsed key adapter configuration. Adapter order is priority order.</summary>
    internal sealed class LocCaptureConfig
    {
        public int ConfigVersion { get; }
        public IReadOnlyList<KeyAdapterConfig> KeyAdapters { get; }

        public LocCaptureConfig(int configVersion, IReadOnlyList<KeyAdapterConfig> keyAdapters)
        {
            ConfigVersion = configVersion;
            KeyAdapters = keyAdapters;
        }
    }

    /// <summary>Parses the configuration file text. Any problem throws <see cref="LocCaptureConfigException"/>.</summary>
    internal static class LocCaptureConfigParser
    {
        private static readonly string[] AdapterKeys = { "component", "keyField", "tableField", "table", "fallbackKeyField" };

        public static LocCaptureConfig Parse(string text)
        {
            JsonValue root = ConfigJsonReader.Parse(text); // E1, E9

            // E2
            if (root.Kind != JsonValueKind.Object)
                throw Fail("the top level must be a JSON object, got " + Describe(root) + ".");
            foreach (var member in root.Members)
            {
                if (member.Key != "configVersion" && member.Key != "keyAdapters")
                    throw Fail("unknown top-level key \"" + member.Key + "\". Allowed keys: \"configVersion\", \"keyAdapters\".");
            }

            // E3
            if (!root.TryGetMember("configVersion", out JsonValue version))
                throw Fail("\"configVersion\" is missing.");
            if (version.Kind != JsonValueKind.Integer || version.LongValue != 1)
                throw Fail("\"configVersion\" must be the integer 1, got " + Describe(version) + ".");

            // E4
            if (!root.TryGetMember("keyAdapters", out JsonValue adapters))
                throw Fail("\"keyAdapters\" is missing.");
            if (adapters.Kind != JsonValueKind.Array)
                throw Fail("\"keyAdapters\" must be an array, got " + Describe(adapters) + ".");

            var list = new List<KeyAdapterConfig>(adapters.Items.Count);
            for (int i = 0; i < adapters.Items.Count; i++)
            {
                list.Add(ParseAdapter(adapters.Items[i], i));
            }
            return new LocCaptureConfig(1, list.AsReadOnly());
        }

        private static KeyAdapterConfig ParseAdapter(JsonValue entry, int index)
        {
            string where = "keyAdapters[" + index + "]";

            // E5
            if (entry.Kind != JsonValueKind.Object)
                throw Fail(where + " must be a JSON object, got " + Describe(entry) + ".");
            foreach (var member in entry.Members)
            {
                if (System.Array.IndexOf(AdapterKeys, member.Key) < 0)
                    throw Fail(where + " has unknown key \"" + member.Key + "\". Allowed keys: \"component\", \"keyField\", \"tableField\", \"table\", \"fallbackKeyField\".");
            }

            // E6
            string component = RequiredString(entry, "component", where);
            string keyField = RequiredString(entry, "keyField", where);

            // E7
            string tableField = OptionalString(entry, "tableField", where);
            string table = OptionalString(entry, "table", where);
            string fallbackKeyField = OptionalString(entry, "fallbackKeyField", where);

            // E8
            if (tableField != null && table != null)
                throw Fail(where + " sets both \"tableField\" and \"table\"; set at most one of them.");

            return new KeyAdapterConfig(component, keyField, tableField, table, fallbackKeyField);
        }

        private static string RequiredString(JsonValue entry, string key, string where)
        {
            if (!entry.TryGetMember(key, out JsonValue value))
                throw Fail(where + ": \"" + key + "\" is missing.");
            if (value.Kind != JsonValueKind.String)
                throw Fail(where + ": \"" + key + "\" must be a string, got " + Describe(value) + ".");
            if (value.StringValue.Length == 0)
                throw Fail(where + ": \"" + key + "\" must not be an empty string.");
            return value.StringValue;
        }

        private static string OptionalString(JsonValue entry, string key, string where)
        {
            if (!entry.TryGetMember(key, out JsonValue value)) return null;
            if (value.Kind == JsonValueKind.Null) return null;
            if (value.Kind != JsonValueKind.String)
                throw Fail(where + ": \"" + key + "\" must be a string or null, got " + Describe(value) + ".");
            if (value.StringValue.Length == 0)
                throw Fail(where + ": \"" + key + "\" must not be an empty string (use null or leave it out).");
            return value.StringValue;
        }

        private static string Describe(JsonValue value)
        {
            switch (value.Kind)
            {
                case JsonValueKind.Null: return "null";
                case JsonValueKind.Bool: return value.BoolValue ? "true" : "false";
                case JsonValueKind.String: return "a string";
                case JsonValueKind.Integer: return "the integer " + value.LongValue.ToString(System.Globalization.CultureInfo.InvariantCulture);
                case JsonValueKind.Double: return "the number " + value.DoubleValue.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
                case JsonValueKind.Array: return "an array";
                case JsonValueKind.Object: return "an object";
                default: return value.Kind.ToString();
            }
        }

        private static LocCaptureConfigException Fail(string reason)
        {
            return new LocCaptureConfigException("Invalid configuration: " + reason);
        }
    }
}
#endif
