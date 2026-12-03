#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Globalization;
using System.IO;

namespace LocCapture.Capture
{
    /// <summary>Writes a capture directory (rule I): temporary directory first, renamed when complete.</summary>
    internal static class CaptureOutput
    {
        public const string FullImageFile = "screen_full.png";
        public const string NoTextImageFile = "screen_notext.png";
        public const string JsonFile = "capture.json";
        public const string TempPrefix = ".tmp-";

        /// <summary>Directory name without collision suffix: <c>yyyyMMdd'T'HHmmss'Z'_&lt;scene&gt;</c>.</summary>
        public static string BaseName(DateTime capturedAtUtc, string sceneName)
        {
            return capturedAtUtc.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture) + "_" + SanitizeFileName(sceneName ?? "");
        }

        public static string SanitizeFileName(string name)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            char[] chars = name.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                if (Array.IndexOf(invalid, chars[i]) >= 0) chars[i] = '_';
            }
            return new string(chars);
        }

        /// <summary>Writes the files and returns the full path of the final directory.</summary>
        public static string Write(string root, string baseName, byte[] json, CapturedImage full, CapturedImage noText)
        {
            Directory.CreateDirectory(root);
            string temp = Path.Combine(root, TempPrefix + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            try
            {
                Action<string, byte[]> write = LocCaptureSeams.WriteFile;
                write(Path.Combine(temp, FullImageFile), full.Png);
                if (noText != null) write(Path.Combine(temp, NoTextImageFile), noText.Png);
                write(Path.Combine(temp, JsonFile), json);

                string final = Path.Combine(root, baseName);
                for (int suffix = 2; Directory.Exists(final) || File.Exists(final); suffix++)
                {
                    final = Path.Combine(root, baseName + "_" + suffix.ToString(CultureInfo.InvariantCulture));
                }
                Directory.Move(temp, final);
                return Path.GetFullPath(final);
            }
            catch
            {
                try
                {
                    if (Directory.Exists(temp)) Directory.Delete(temp, true);
                }
                catch (Exception)
                {
                    // The original error is reported; a leftover temporary directory starts with ".tmp-".
                }
                throw;
            }
        }
    }
}
#endif
