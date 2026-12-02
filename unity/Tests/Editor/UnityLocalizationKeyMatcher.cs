using LocCapture.Core;

namespace LocCapture.Tests
{
    /// <summary>
    /// Reference implementation of spec §8.3 "Matching two Unity Localization keys", for tests only.
    /// Step 1 confirms the table, step 2 the entry; if either cannot be confirmed the keys do not match.
    /// </summary>
    internal static class UnityLocalizationKeyMatcher
    {
        public static bool Matches(CaptureKey a, CaptureKey b)
        {
            if (a == null || b == null) return false;
            return SameTable(a, b) && SameEntry(a, b);
        }

        private static bool SameTable(CaptureKey a, CaptureKey b)
        {
            if (a.TableId != null && b.TableId != null) return a.TableId == b.TableId;
            if (a.Table != null && b.Table != null) return a.Table == b.Table;
            return false;
        }

        private static bool SameEntry(CaptureKey a, CaptureKey b)
        {
            if (a.EntryId != null && b.EntryId != null) return a.EntryId == b.EntryId;
            if (IsResolvedName(a) && IsResolvedName(b)) return a.Entry == b.Entry;
            return false;
        }

        /// <summary>Unresolved Key ID: raw is "id:&lt;n&gt;" and entry equals entryId.</summary>
        public static bool IsUnresolvedKeyId(CaptureKey k)
        {
            return k.Raw != null
                && k.Raw.StartsWith("id:", System.StringComparison.Ordinal)
                && k.EntryId != null
                && k.Entry == k.EntryId;
        }

        private static bool IsResolvedName(CaptureKey k)
        {
            return k.Entry != null && !IsUnresolvedKeyId(k);
        }
    }
}
