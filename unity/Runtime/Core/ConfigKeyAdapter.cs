#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Text;

namespace LocCapture.Core
{
    /// <summary>Resolves configured component names to candidate type full names.</summary>
    internal static class ConfigTypeResolver
    {
        /// <summary>
        /// A name containing '.' or '+' must equal a candidate full name exactly.
        /// Otherwise it is compared with each candidate's short name (the part after the last '.' or '+').
        /// No match or more than one match throws <see cref="LocCaptureConfigException"/>.
        /// </summary>
        public static string Resolve(string component, IEnumerable<string> candidateFullNames)
        {
            if (string.IsNullOrEmpty(component))
                throw new LocCaptureConfigException("Cannot resolve an empty component name.");
            if (candidateFullNames == null)
                throw new LocCaptureConfigException("The list of candidate component types is null.");

            bool isFullName = component.IndexOf('.') >= 0 || component.IndexOf('+') >= 0;
            var matches = new List<string>();
            var seen = new HashSet<string>(System.StringComparer.Ordinal);
            foreach (string candidate in candidateFullNames)
            {
                if (string.IsNullOrEmpty(candidate) || !seen.Add(candidate)) continue;
                string compareTo = isFullName ? candidate : ShortName(candidate);
                if (string.Equals(compareTo, component, System.StringComparison.Ordinal)) matches.Add(candidate);
            }

            if (matches.Count == 0)
                throw new LocCaptureConfigException(
                    "Component type \"" + component + "\" was not found (" + (isFullName ? "full name" : "short name") + " match).");
            if (matches.Count > 1)
                throw new LocCaptureConfigException(
                    "Component name \"" + component + "\" is ambiguous; it matches: " + string.Join(", ", matches) + ". Use the full type name.");
            return matches[0];
        }

        /// <summary>
        /// Resolves every adapter in order. Two adapters that resolve to the same type throw
        /// <see cref="LocCaptureConfigException"/>.
        /// </summary>
        public static IReadOnlyList<string> ResolveAll(LocCaptureConfig config, IEnumerable<string> candidateFullNames)
        {
            if (config == null) throw new LocCaptureConfigException("Configuration is null.");
            var candidates = new List<string>(candidateFullNames ?? throw new LocCaptureConfigException("The list of candidate component types is null."));
            var result = new List<string>(config.KeyAdapters.Count);
            var firstIndex = new Dictionary<string, int>(System.StringComparer.Ordinal);
            for (int i = 0; i < config.KeyAdapters.Count; i++)
            {
                string type = Resolve(config.KeyAdapters[i].Component, candidates);
                if (firstIndex.TryGetValue(type, out int earlier))
                    throw new LocCaptureConfigException(
                        "keyAdapters[" + earlier + "] (\"" + config.KeyAdapters[earlier].Component + "\") and keyAdapters[" + i +
                        "] (\"" + config.KeyAdapters[i].Component + "\") both resolve to type " + type + ".");
                firstIndex.Add(type, i);
                result.Add(type);
            }
            return result.AsReadOnly();
        }

        public static string ShortName(string fullName)
        {
            int cut = System.Math.Max(fullName.LastIndexOf('.'), fullName.LastIndexOf('+'));
            return cut < 0 ? fullName : fullName.Substring(cut + 1);
        }
    }

    /// <summary>Result of <see cref="ConfigKeyResolver.Resolve"/>.</summary>
    internal sealed class ConfigKeyResult
    {
        /// <summary>The key, or null when no key was found.</summary>
        public CaptureKey Key { get; }

        /// <summary>Ordered records for the node's <c>native</c> object (a JSON object).</summary>
        public JsonValue Native { get; }

        public ConfigKeyResult(CaptureKey key, JsonValue native)
        {
            Key = key;
            Native = native;
        }
    }

    /// <summary>
    /// Key decision for a configured adapter (source "config").
    /// Never receives or uses the text that the text component shows.
    /// </summary>
    internal static class ConfigKeyResolver
    {
        /// <param name="adapter">The configuration entry.</param>
        /// <param name="componentFullName">Full name of the resolved key component type.</param>
        /// <param name="keyFieldValue">Value read from <see cref="KeyAdapterConfig.KeyField"/>.</param>
        /// <param name="tableFieldValue">Value read from <see cref="KeyAdapterConfig.TableField"/>; null when not configured.</param>
        /// <param name="fallbackKeyFieldValue">Value read from <see cref="KeyAdapterConfig.FallbackKeyField"/>; null when not configured.</param>
        public static ConfigKeyResult Resolve(
            KeyAdapterConfig adapter,
            string componentFullName,
            string keyFieldValue,
            string tableFieldValue,
            string fallbackKeyFieldValue)
        {
            if (adapter == null) throw new LocCaptureConfigException("Key adapter configuration is null.");

            string table;
            if (adapter.TableField != null) table = string.IsNullOrEmpty(tableFieldValue) ? null : tableFieldValue;
            else if (adapter.Table != null) table = adapter.Table;
            else table = null;

            bool keyEmpty = string.IsNullOrEmpty(keyFieldValue);
            bool fallbackEmpty = string.IsNullOrEmpty(fallbackKeyFieldValue);

            CaptureKey key = null;
            if (!keyEmpty)
            {
                key = new CaptureKey { Source = "config", Table = table, Entry = keyFieldValue, Raw = keyFieldValue };
            }
            else if (adapter.FallbackKeyField != null && !fallbackEmpty)
            {
                key = new CaptureKey { Source = "config", Table = table, Entry = fallbackKeyFieldValue, Raw = fallbackKeyFieldValue };
            }

            JsonValue native = JsonValue.NewObject()
                .Add("keyComponent", componentFullName)
                .Add("keyField", adapter.KeyField)
                .Add("keyFieldEmpty", keyEmpty);
            if (adapter.TableField != null)
            {
                native.Add("tableField", adapter.TableField);
                native.Add("tableFieldEmpty", string.IsNullOrEmpty(tableFieldValue));
            }
            if (adapter.FallbackKeyField != null)
            {
                native.Add("fallbackKeyField", adapter.FallbackKeyField);
                native.Add("fallbackKeyFieldEmpty", fallbackEmpty);
            }

            return new ConfigKeyResult(key, native);
        }
    }
}
#endif
