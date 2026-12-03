#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using LocCapture.Core;
using UnityEngine;

namespace LocCapture.Capture
{
    /// <summary>
    /// The key adapters of the configuration file (rule E), resolved to component types and fields.
    /// </summary>
    internal sealed class ConfigKeyAdapters
    {
        private sealed class Entry
        {
            public KeyAdapterConfig Config;
            public Type ComponentType;
            public string ComponentFullName;
            public FieldInfo KeyField;
            public FieldInfo TableField;
            public FieldInfo FallbackKeyField;
        }

        private static readonly Type[] AllowedFieldTypes =
        {
            typeof(string),
            typeof(sbyte), typeof(byte), typeof(short), typeof(ushort),
            typeof(int), typeof(uint), typeof(long), typeof(ulong),
        };

        private readonly List<Entry> _entries;

        private ConfigKeyAdapters(List<Entry> entries, string filePath)
        {
            _entries = entries;
            FilePath = filePath;
        }

        /// <summary>The configuration file that was read.</summary>
        public string FilePath { get; }

        /// <summary>
        /// Reads the first configuration file that exists. Returns null when none exists.
        /// Any problem throws <see cref="LocCaptureConfigException"/>.
        /// </summary>
        public static ConfigKeyAdapters Load(IReadOnlyList<string> searchPaths)
        {
            if (searchPaths == null) return null;
            string path = null;
            foreach (string candidate in searchPaths)
            {
                if (!string.IsNullOrEmpty(candidate) && File.Exists(candidate))
                {
                    path = candidate;
                    break;
                }
            }
            if (path == null) return null;

            string text;
            try
            {
                text = File.ReadAllText(path, new UTF8Encoding(false, true));
            }
            catch (Exception e)
            {
                throw new LocCaptureConfigException("Cannot read the configuration file '" + path + "': " + e.Message, e);
            }

            try
            {
                LocCaptureConfig config = LocCaptureConfigParser.Parse(text);
                Dictionary<string, Type> candidates = ComponentTypes();
                IReadOnlyList<string> resolved = ConfigTypeResolver.ResolveAll(config, candidates.Keys);

                var entries = new List<Entry>(config.KeyAdapters.Count);
                for (int i = 0; i < config.KeyAdapters.Count; i++)
                {
                    KeyAdapterConfig adapter = config.KeyAdapters[i];
                    Type type = candidates[resolved[i]];
                    string where = "keyAdapters[" + i + "] (" + type.FullName + ")";
                    entries.Add(new Entry
                    {
                        Config = adapter,
                        ComponentType = type,
                        ComponentFullName = type.FullName,
                        KeyField = FindField(type, adapter.KeyField, where, "keyField"),
                        TableField = adapter.TableField == null ? null : FindField(type, adapter.TableField, where, "tableField"),
                        FallbackKeyField = adapter.FallbackKeyField == null ? null : FindField(type, adapter.FallbackKeyField, where, "fallbackKeyField"),
                    });
                }
                return new ConfigKeyAdapters(entries, path);
            }
            catch (LocCaptureConfigException e)
            {
                throw new LocCaptureConfigException("Configuration file '" + path + "': " + e.Message, e);
            }
        }

        /// <summary>
        /// Applies the configured adapters to one text component (rules E-1, E-2, E-6).
        /// </summary>
        /// <param name="textComponent">The text component.</param>
        /// <param name="key">In: the key found by earlier adapters, or null. Out: the final key.</param>
        /// <returns>The configuration record for <c>native</c>, or null.</returns>
        public JsonValue Apply(Component textComponent, ref CaptureKey key)
        {
            JsonValue firstRecord = null;
            foreach (Entry entry in _entries)
            {
                Component component = textComponent.GetComponent(entry.ComponentType);
                if (component == null) continue;

                ConfigKeyResult result = ConfigKeyResolver.Resolve(
                    entry.Config,
                    entry.ComponentFullName,
                    ReadField(entry.KeyField, component),
                    entry.TableField == null ? null : ReadField(entry.TableField, component),
                    entry.FallbackKeyField == null ? null : ReadField(entry.FallbackKeyField, component));

                if (firstRecord == null) firstRecord = result.Native;
                if (key != null) break; // key already given by an earlier adapter: only the first record is needed
                if (result.Key != null)
                {
                    key = result.Key;
                    return result.Native;
                }
            }
            return firstRecord;
        }

        private static string ReadField(FieldInfo field, Component component)
        {
            object value = field.GetValue(component);
            if (value == null) return null;
            if (value is string s) return s;
            return ((IFormattable)value).ToString(null, CultureInfo.InvariantCulture);
        }

        private static FieldInfo FindField(Type type, string name, string where, string setting)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            for (Type t = type; t != null; t = t.BaseType)
            {
                FieldInfo field = t.GetField(name, flags);
                if (field == null) continue;
                if (Array.IndexOf(AllowedFieldTypes, field.FieldType) < 0)
                    throw new LocCaptureConfigException(
                        where + ": " + setting + " \"" + name + "\" has type " + field.FieldType.FullName +
                        "; only string and integer fields are supported.");
                return field;
            }
            throw new LocCaptureConfigException(where + ": " + setting + " \"" + name + "\" is not an instance field of the type or its base types.");
        }

        /// <summary>Full name to type, for every non-abstract Component type in the loaded assemblies (first one wins).</summary>
        private static Dictionary<string, Type> ComponentTypes()
        {
            var result = new Dictionary<string, Type>(StringComparer.Ordinal);
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException e)
                {
                    types = e.Types;
                }
                if (types == null) continue;
                foreach (Type type in types)
                {
                    if (type == null || type.IsAbstract || !typeof(Component).IsAssignableFrom(type)) continue;
                    string fullName = type.FullName;
                    if (fullName == null || result.ContainsKey(fullName)) continue;
                    result.Add(fullName, type);
                }
            }
            return result;
        }
    }
}
#endif
