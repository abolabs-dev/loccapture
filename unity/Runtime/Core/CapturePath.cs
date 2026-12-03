#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace LocCapture.Core
{
    /// <summary>Paths and node ids (spec §11).</summary>
    internal static class CapturePath
    {
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false, true);

        /// <summary>Escapes a scene or object name: <c>\</c> first, then <c>/</c>, <c>[</c>, <c>]</c>.</summary>
        public static string Escape(string name)
        {
            if (name == null) throw new LocCaptureException("Cannot escape a null name.");
            return name
                .Replace("\\", "\\\\")
                .Replace("/", "\\/")
                .Replace("[", "\\[")
                .Replace("]", "\\]");
        }

        /// <summary>
        /// Number of names before <paramref name="position"/> that are exactly equal (ordinal, case-sensitive)
        /// to the name at <paramref name="position"/>.
        /// </summary>
        public static int SameNameIndex(IReadOnlyList<string> orderedNames, int position)
        {
            if (orderedNames == null) throw new LocCaptureException("The list of names is null.");
            if (position < 0 || position >= orderedNames.Count)
                throw new LocCaptureException("Position " + position + " is outside the list of " + orderedNames.Count + " names.");
            string name = orderedNames[position];
            int index = 0;
            for (int i = 0; i < position; i++)
            {
                if (string.Equals(orderedNames[i], name, System.StringComparison.Ordinal)) index++;
            }
            return index;
        }

        /// <summary>One path segment: escaped name + "[" + index + "]".</summary>
        public static string Segment(string name, int index)
        {
            if (index < 0) throw new LocCaptureException("Segment index must not be negative: " + index + ".");
            return Escape(name) + "[" + index.ToString(System.Globalization.CultureInfo.InvariantCulture) + "]";
        }

        /// <summary>
        /// Segment for the name at <paramref name="position"/> of an ordered list of sibling names
        /// (scenes in load order, or sibling objects in hierarchy order).
        /// </summary>
        public static string Segment(IReadOnlyList<string> orderedNames, int position)
        {
            int index = SameNameIndex(orderedNames, position);
            return Segment(orderedNames[position], index);
        }

        /// <summary>Joins segments with "/".</summary>
        public static string Join(IEnumerable<string> segments)
        {
            if (segments == null) throw new LocCaptureException("The list of segments is null.");
            return string.Join("/", segments);
        }

        /// <summary>First 16 lower-case hex characters of SHA-256 of the UTF-8 bytes (no BOM) of the path.</summary>
        public static string ComputeId(string path)
        {
            if (path == null) throw new LocCaptureException("Cannot compute the id of a null path.");
            byte[] bytes;
            try
            {
                bytes = Utf8NoBom.GetBytes(path);
            }
            catch (EncoderFallbackException e)
            {
                throw new LocCaptureException("Path contains text that cannot be encoded as UTF-8: '" + path + "'.", e);
            }
            byte[] hash;
            using (SHA256 sha = SHA256.Create())
            {
                hash = sha.ComputeHash(bytes);
            }
            var sb = new StringBuilder(16);
            for (int i = 0; i < 8; i++)
            {
                sb.Append(hash[i].ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        /// <summary>
        /// Throws <see cref="LocCaptureDuplicateIdException"/> if two entries share an id.
        /// Entries with a null id are not compared.
        /// </summary>
        public static void EnsureUniqueIds(IEnumerable<KeyValuePair<string, string>> idAndPath)
        {
            if (idAndPath == null) throw new LocCaptureException("The list of node ids is null.");
            var seen = new Dictionary<string, string>(System.StringComparer.Ordinal);
            foreach (var pair in idAndPath)
            {
                if (pair.Key == null) continue;
                if (seen.TryGetValue(pair.Key, out string firstPath))
                    throw new LocCaptureDuplicateIdException(pair.Key, firstPath, pair.Value);
                seen.Add(pair.Key, pair.Value);
            }
        }
    }
}
#endif
