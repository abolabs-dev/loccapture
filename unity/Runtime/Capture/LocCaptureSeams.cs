#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LocCapture.Capture
{
    /// <summary>A screenshot encoded as PNG.</summary>
    internal sealed class CapturedImage
    {
        public CapturedImage(byte[] png, int width, int height)
        {
            Png = png;
            Width = width;
            Height = height;
        }

        public byte[] Png { get; }
        public int Width { get; }
        public int Height { get; }
    }

    /// <summary>A canvas renderer that was hidden, with the alpha to write back.</summary>
    internal sealed class HiddenRenderer
    {
        public HiddenRenderer(CanvasRenderer renderer, float originalAlpha)
        {
            Renderer = renderer;
            OriginalAlpha = originalAlpha;
        }

        public CanvasRenderer Renderer { get; }
        public float OriginalAlpha { get; }
    }

    /// <summary>
    /// Hides the text of one node. Every renderer whose alpha was changed must be added to
    /// <paramref name="hidden"/> so that it is restored. Returns false when the node could not be hidden.
    /// </summary>
    internal delegate bool HideNodeOperation(Component textComponent, IReadOnlyList<CanvasRenderer> renderers, List<HiddenRenderer> hidden);

    /// <summary>
    /// Points that tests may replace. <see cref="Reset"/> restores the production behavior.
    /// </summary>
    internal static class LocCaptureSeams
    {
        public const string ConfigFileName = "loccapture.config.json";

        /// <summary>Takes a screenshot of the current frame.</summary>
        public static Func<CapturedImage> GrabScreenshot { get; set; }

        /// <summary>Returns the yield instruction that waits for the end of the frame.</summary>
        public static Func<object> WaitForEndOfFrame { get; set; }

        /// <summary>Root directory that capture directories are written into.</summary>
        public static Func<string> OutputRoot { get; set; }

        /// <summary>Configuration file locations, in search order.</summary>
        public static Func<IReadOnlyList<string>> ConfigSearchPaths { get; set; }

        /// <summary>Writes one file.</summary>
        public static Action<string, byte[]> WriteFile { get; set; }

        /// <summary>Hides the text of one node.</summary>
        public static HideNodeOperation HideNode { get; set; }

        private static readonly WaitForEndOfFrame EndOfFrame = new WaitForEndOfFrame();

        static LocCaptureSeams()
        {
            Reset();
        }

        public static void Reset()
        {
            GrabScreenshot = DefaultGrabScreenshot;
            WaitForEndOfFrame = () => EndOfFrame;
            OutputRoot = DefaultOutputRoot;
            ConfigSearchPaths = DefaultConfigSearchPaths;
            WriteFile = File.WriteAllBytes;
            HideNode = DefaultHideNode;
        }

        public static CapturedImage DefaultGrabScreenshot()
        {
            Texture2D texture = ScreenCapture.CaptureScreenshotAsTexture();
            if (texture == null) throw new InvalidOperationException("ScreenCapture.CaptureScreenshotAsTexture returned no texture.");
            try
            {
                byte[] png = texture.EncodeToPNG();
                if (png == null || png.Length == 0) throw new InvalidOperationException("The screenshot could not be encoded as PNG.");
                return new CapturedImage(png, texture.width, texture.height);
            }
            finally
            {
                UnityEngine.Object.Destroy(texture);
            }
        }

        public static string DefaultOutputRoot()
        {
            return Path.Combine(Application.persistentDataPath, "LocCapture");
        }

        public static IReadOnlyList<string> DefaultConfigSearchPaths()
        {
            return new[]
            {
                Path.Combine(Application.persistentDataPath, "LocCapture", ConfigFileName),
                Path.Combine(Application.streamingAssetsPath, "LocCapture", ConfigFileName),
            };
        }

        /// <summary>Records each renderer's alpha, sets it to 0 and checks that it reads back as 0.</summary>
        public static bool DefaultHideNode(Component textComponent, IReadOnlyList<CanvasRenderer> renderers, List<HiddenRenderer> hidden)
        {
            bool ok = renderers.Count > 0;
            foreach (CanvasRenderer renderer in renderers)
            {
                if (renderer == null)
                {
                    ok = false;
                    continue;
                }
                float alpha = renderer.GetAlpha();
                hidden.Add(new HiddenRenderer(renderer, alpha));
                renderer.SetAlpha(0f);
                if (renderer.GetAlpha() != 0f) ok = false;
            }
            return ok;
        }
    }
}
#endif
