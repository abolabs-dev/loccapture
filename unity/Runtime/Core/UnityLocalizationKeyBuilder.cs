#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Globalization;

namespace LocCapture.Core
{
    /// <summary>
    /// Builds a key with source "unity-localization" (spec §8.3) from plain values.
    /// The Localization package types themselves are read in the optional Localization assembly.
    /// </summary>
    internal static class UnityLocalizationKeyBuilder
    {
        public const string Source = "unity-localization";

        /// <param name="tableName">String table collection name, or null.</param>
        /// <param name="tableGuid">Collection GUID as stored (with or without "GUID:" prefix and dashes), or null.</param>
        /// <param name="entryName">Entry key name, or null.</param>
        /// <param name="keyId">Key ID; 0 means unknown.</param>
        /// <param name="referencedById">True when the reference uses the Key ID, false when it uses the key name.</param>
        /// <returns>The key, or null when table or entry cannot be determined.</returns>
        public static CaptureKey Build(string tableName, string tableGuid, string entryName, long keyId, bool referencedById)
        {
            string tableId = NormalizeTableId(tableGuid);
            string table = string.IsNullOrEmpty(tableName) ? null : tableName;
            if (table == null && tableId == null) return null;

            bool keyIdKnown = keyId != 0;
            string keyIdText = keyIdKnown ? keyId.ToString(CultureInfo.InvariantCulture) : null;

            string entry;
            if (!string.IsNullOrEmpty(entryName)) entry = entryName;
            else if (keyIdKnown) entry = keyIdText;
            else return null;

            string raw;
            if (referencedById)
            {
                if (!keyIdKnown) return null;
                raw = "id:" + keyIdText;
            }
            else
            {
                if (string.IsNullOrEmpty(entryName)) return null;
                raw = entryName;
            }

            return new CaptureKey
            {
                Source = Source,
                Table = table,
                TableId = tableId,
                Entry = entry,
                EntryId = keyIdText,
                Raw = raw,
            };
        }

        /// <summary>
        /// Removes a leading "GUID:", removes '-', lower-cases. Returns null unless the result is
        /// 32 hex digits and not all zero.
        /// </summary>
        public static string NormalizeTableId(string guid)
        {
            if (string.IsNullOrEmpty(guid)) return null;
            string s = guid;
            if (s.StartsWith("GUID:", System.StringComparison.Ordinal)) s = s.Substring(5);
            s = s.Replace("-", "").ToLowerInvariant();
            if (s.Length != 32) return null;
            bool allZero = true;
            foreach (char c in s)
            {
                bool hex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f');
                if (!hex) return null;
                if (c != '0') allZero = false;
            }
            return allZero ? null : s;
        }
    }
}
#endif
