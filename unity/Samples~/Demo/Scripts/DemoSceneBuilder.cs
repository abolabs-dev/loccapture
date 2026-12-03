using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace LocCapture.Samples.Demo
{
    /// <summary>
    /// Builds the demo scene in Awake: two cameras, a Screen Space Overlay canvas, a Screen Space Camera canvas and a
    /// rotated World Space canvas with legacy <see cref="Text"/> examples. It also prepares the demo key configuration
    /// file in <c>persistentDataPath/LocCapture/</c>. The scene file holds only the object this component sits on.
    /// </summary>
    /// <remarks>
    /// Layout is in reference units (1280 x 720, origin top-left). Regions do not overlap:
    /// key components x 16-306, overflow x 322-622, effects and list x 638-938, backgrounds and masks x 954-1264
    /// (all y 48-298); misc texts x 638-938 y 310-406; world canvas inside x 0-600 y 310-720;
    /// camera canvas (its camera's viewport) x 960-1280 y 540-720. Regions used only by the Full scene:
    /// TextMeshPro x 638-938 y 416-612; Unity Localization x 954-1264 y 310-406.
    /// One text is placed off screen on purpose (x 1400).
    /// </remarks>
    public class DemoSceneBuilder : MonoBehaviour
    {
        public const string ConfigDirectoryName = "LocCapture";
        public const string ConfigFileName = "loccapture.config.json";

        /// <summary>The demo key configuration, LF line endings, one trailing line feed.</summary>
        public static readonly string DemoConfigJson = string.Join("\n", new[]
        {
            "{",
            "  \"configVersion\": 1,",
            "  \"keyAdapters\": [",
            "    { \"component\": \"LocCapture.Samples.Demo.DemoLocalize\", \"keyField\": \"key\", \"tableField\": \"tableName\", \"fallbackKeyField\": \"sourceKey\" },",
            "    { \"component\": \"LocCapture.Samples.Demo.DemoFixedTableKey\", \"keyField\": \"textId\", \"table\": \"Common\" },",
            "    { \"component\": \"LocCapture.Samples.Demo.DemoPlainKey\", \"keyField\": \"id\" }",
            "  ]",
            "}",
        }) + "\n";

        protected static readonly Color PanelColor = new Color(0.16f, 0.18f, 0.24f, 0.92f);
        protected static readonly Color BoxColor = new Color(0.30f, 0.34f, 0.44f, 1f);
        protected static readonly Color TextColor = new Color(0.95f, 0.95f, 0.95f, 1f);

        private readonly List<Texture2D> _textures = new List<Texture2D>();

        /// <summary>Font used by every legacy Text in the demo.</summary>
        protected Font LegacyFont { get; private set; }

        /// <summary>Perspective camera tagged MainCamera; it draws the World Space canvas.</summary>
        protected Camera MainCamera { get; private set; }

        /// <summary>Orthographic camera of the Screen Space Camera canvas.</summary>
        protected Camera UiCamera { get; private set; }

        /// <summary>Root of the Screen Space Overlay canvas.</summary>
        protected RectTransform Overlay { get; private set; }

        /// <summary>Root of the World Space canvas (400 x 200 units).</summary>
        protected RectTransform WorldCanvas { get; private set; }

        /// <summary>Title shown at the top left.</summary>
        protected virtual string SceneTitle => "LocCapture Demo - Legacy Text";

        protected virtual void Awake()
        {
            PrepareConfig();
            LegacyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildCameras();
            BuildOverlay();
            BuildCameraCanvas();
            BuildWorldCanvas();
            BuildExtras();
        }

        protected virtual void OnDestroy()
        {
            foreach (Texture2D texture in _textures)
            {
                if (texture != null) Destroy(texture);
            }
            _textures.Clear();
        }

        /// <summary>Adds the parts of a derived demo. Called at the end of Awake.</summary>
        protected virtual void BuildExtras()
        {
        }

        // ---------------------------------------------------------------- configuration

        /// <summary>Full path of the configuration file the demo prepares.</summary>
        public static string ConfigPath()
        {
            return Path.Combine(Application.persistentDataPath, ConfigDirectoryName, ConfigFileName);
        }

        /// <summary>
        /// Writes the demo configuration when the file does not exist; uses an identical existing file; never
        /// overwrites a different one. Identical means equal after removing a leading BOM and turning CRLF into LF.
        /// </summary>
        private static void PrepareConfig()
        {
            string path = ConfigPath();
            try
            {
                if (!File.Exists(path))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    File.WriteAllBytes(path, new UTF8Encoding(false).GetBytes(DemoConfigJson));
                    Debug.Log("[LocCapture Demo] Wrote the demo key configuration: " + path);
                    return;
                }

                string existing = NormalizeConfigText(File.ReadAllBytes(path));
                if (string.Equals(existing, DemoConfigJson, StringComparison.Ordinal))
                {
                    Debug.Log("[LocCapture Demo] Using the existing demo key configuration: " + path);
                }
                else
                {
                    Debug.LogWarning("[LocCapture Demo] The configuration file " + path +
                                     " differs from the demo configuration and was left unchanged. " +
                                     "The keys captured for the demo nodes LcD1-LcD6 may differ from the expected keys.");
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("[LocCapture Demo] Could not prepare the configuration file " + path + ": " + e.Message);
            }
        }

        /// <summary>Decodes UTF-8, removes a leading BOM and turns CRLF into LF.</summary>
        public static string NormalizeConfigText(byte[] bytes)
        {
            string text = new UTF8Encoding(false).GetString(bytes);
            if (text.Length > 0 && text[0] == '\uFEFF') text = text.Substring(1);
            return text.Replace("\r\n", "\n");
        }

        // ---------------------------------------------------------------- cameras and canvases

        private void BuildCameras()
        {
            var mainObject = new GameObject("LcDemoMainCamera");
            mainObject.transform.SetParent(transform, false);
            mainObject.tag = "MainCamera";
            mainObject.transform.position = new Vector3(0f, 0f, -10f);
            MainCamera = mainObject.AddComponent<Camera>();
            MainCamera.orthographic = false;
            MainCamera.fieldOfView = 60f;
            MainCamera.nearClipPlane = 0.3f;
            MainCamera.farClipPlane = 100f;
            MainCamera.clearFlags = CameraClearFlags.SolidColor;
            MainCamera.backgroundColor = new Color(0.07f, 0.08f, 0.11f, 1f);
            MainCamera.depth = 0f;
            mainObject.AddComponent<AudioListener>();

            // Kept far from the world canvas so that neither camera sees the other's content.
            // It renders after the main camera into the bottom-right quarter of the screen only.
            var uiObject = new GameObject("LcDemoUICamera");
            uiObject.transform.SetParent(transform, false);
            uiObject.transform.position = new Vector3(100f, 0f, -10f);
            UiCamera = uiObject.AddComponent<Camera>();
            UiCamera.orthographic = true;
            UiCamera.orthographicSize = 5f;
            UiCamera.nearClipPlane = 0.3f;
            UiCamera.farClipPlane = 20f;
            UiCamera.clearFlags = CameraClearFlags.SolidColor;
            UiCamera.backgroundColor = new Color(0.10f, 0.24f, 0.26f, 1f);
            UiCamera.depth = 1f;
            UiCamera.rect = new Rect(0.75f, 0f, 0.25f, 0.25f);
        }

        private void BuildOverlay()
        {
            var canvasObject = new GameObject("LcDemoOverlay", typeof(RectTransform));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            Overlay = (RectTransform)canvasObject.transform;

            Text title = CreateText(Overlay, "LcDemoTitle", 16f, 10f, 600f, 30f, SceneTitle, 20);
            title.fontStyle = FontStyle.Bold;

            BuildKeyNodes();
            BuildOverflow();
            BuildEffectsAndList();
            BuildBackgroundsAndMasks();
            BuildMisc();
        }

        private void BuildCameraCanvas()
        {
            var canvasObject = new GameObject("LcDemoCameraCanvas", typeof(RectTransform));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = UiCamera;
            canvas.planeDistance = 5f;
            var root = (RectTransform)canvasObject.transform;

            RectTransform panel = Stretch(root, "LcCameraPanel", 12f);
            AddImage(panel.gameObject, new Color(0.18f, 0.40f, 0.42f, 1f));
            RectTransform label = Stretch(panel, "LcCameraText", 8f);
            Text text = AddText(label.gameObject, "Screen Space Camera canvas", 18);
            text.alignment = TextAnchor.MiddleCenter;
        }

        private void BuildWorldCanvas()
        {
            var canvasObject = new GameObject("LcDemoWorld", typeof(RectTransform));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = MainCamera;
            WorldCanvas = (RectTransform)canvasObject.transform;
            WorldCanvas.sizeDelta = new Vector2(400f, 200f);
            // Lower-left part of the main camera's view, clearly rotated.
            WorldCanvas.position = new Vector3(-5.44f, -2.48f, 0f);
            WorldCanvas.rotation = Quaternion.Euler(15f, -25f, 5f);
            WorldCanvas.localScale = new Vector3(0.016f, 0.016f, 0.016f);

            RectTransform panel = Stretch(WorldCanvas, "LcWorldPanel", 0f);
            AddImage(panel.gameObject, new Color(0.35f, 0.22f, 0.45f, 1f));
            CreateText(WorldCanvas, "LcWorldText", 20f, 20f, 360f, 60f, "World Space canvas text", 28);
        }

        // ---------------------------------------------------------------- overlay content

        private void BuildKeyNodes()
        {
            RectTransform panel = CreatePanel(Overlay, "LcKeys", 16f, 48f, 290f, 250f);

            Text d1 = CreateKeyText(panel, "LcD1", 0, "[demo.start]");
            DemoLocalize l1 = d1.gameObject.AddComponent<DemoLocalize>();
            l1.key = "demo.start";

            Text d2 = CreateKeyText(panel, "LcD2", 1, "Options");
            DemoLocalize l2 = d2.gameObject.AddComponent<DemoLocalize>();
            l2.key = "";
            l2.storeSourceKey = false;

            Text d3 = CreateKeyText(panel, "LcD3", 2, "Quit");
            DemoLocalize l3 = d3.gameObject.AddComponent<DemoLocalize>();
            l3.key = "";
            l3.storeSourceKey = true;

            Text d4 = CreateKeyText(panel, "LcD4", 3, "[demo.shop]");
            DemoLocalize l4 = d4.gameObject.AddComponent<DemoLocalize>();
            l4.key = "demo.shop";
            l4.tableName = "UI";

            Text d5 = CreateKeyText(panel, "LcD5", 4, "[demo.help]");
            d5.gameObject.AddComponent<DemoFixedTableKey>().textId = "demo.help";

            Text d6 = CreateKeyText(panel, "LcD6", 5, "[demo.about]");
            d6.gameObject.AddComponent<DemoPlainKey>().id = "demo.about";
        }

        private Text CreateKeyText(RectTransform panel, string name, int row, string sourceText)
        {
            Text text = CreateText(panel, name, 10f, 8f + row * 40f, 270f, 32f, sourceText, 20);
            text.alignment = TextAnchor.MiddleLeft;
            return text;
        }

        private void BuildOverflow()
        {
            RectTransform panel = CreatePanel(Overlay, "LcOverflow", 322f, 48f, 300f, 250f);

            // verticalOverflow Truncate: lines that do not fit are not drawn (clip).
            CreateImage(panel, "LcClipBox", 10f, 8f, 280f, 44f, BoxColor);
            Text clip = CreateText(panel, "LcClip", 10f, 8f, 280f, 44f,
                "Truncate: this long sentence wraps onto more lines than the box can hold, so the last lines are cut off.", 16);
            clip.horizontalOverflow = HorizontalWrapMode.Wrap;
            clip.verticalOverflow = VerticalWrapMode.Truncate;

            // verticalOverflow Overflow: the text keeps drawing below the box (visible).
            CreateImage(panel, "LcOverflowBox", 10f, 64f, 280f, 44f, BoxColor);
            Text visible = CreateText(panel, "LcOverflowVisible", 10f, 64f, 280f, 44f,
                "Overflow: this long sentence wraps onto more lines than the box can hold and keeps drawing below the box.", 16);
            visible.horizontalOverflow = HorizontalWrapMode.Wrap;
            visible.verticalOverflow = VerticalWrapMode.Overflow;

            // Best fit: the font size shrinks until the text fits (shrink).
            CreateImage(panel, "LcBestFitBox", 10f, 170f, 280f, 44f, BoxColor);
            Text shrink = CreateText(panel, "LcBestFit", 10f, 170f, 280f, 44f,
                "Best fit: this long sentence is drawn smaller until the whole text fits inside the box.", 24);
            shrink.horizontalOverflow = HorizontalWrapMode.Wrap;
            shrink.verticalOverflow = VerticalWrapMode.Truncate;
            shrink.resizeTextForBestFit = true;
            shrink.resizeTextMinSize = 8;
            shrink.resizeTextMaxSize = 24;
        }

        private void BuildEffectsAndList()
        {
            RectTransform panel = CreatePanel(Overlay, "LcEffects", 638f, 48f, 300f, 250f);

            Text outlined = CreateText(panel, "LcOutline", 10f, 8f, 280f, 32f, "Text with an Outline effect", 20);
            Outline outline = outlined.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.85f, 0.25f, 0.15f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);

            Text shadowed = CreateText(panel, "LcShadow", 10f, 46f, 280f, 32f, "Text with a Shadow effect", 20);
            Shadow shadow = shadowed.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
            shadow.effectDistance = new Vector2(3f, -3f);

            Text rich = CreateText(panel, "LcRichText", 10f, 84f, 280f, 32f,
                "<b>Bold</b> and <color=#FFCC33>colored</color> rich text", 20);
            rich.supportRichText = true;

            RectTransform list = Place(panel, "LcList", 10f, 124f, 280f, 116f);
            string[] labels = { "List item: first", "List item: second", "List item: third" };
            for (int i = 0; i < labels.Length; i++)
            {
                RectTransform item = CreateImage(list, "Item", 0f, i * 38f, 280f, 34f, BoxColor).rectTransform;
                Text label = CreateText(item, "Label", 8f, 0f, 264f, 34f, labels[i], 18);
                label.alignment = TextAnchor.MiddleLeft;
            }
        }

        private void BuildBackgroundsAndMasks()
        {
            RectTransform panel = CreatePanel(Overlay, "LcBackgrounds", 954f, 48f, 310f, 250f);

            RawImage gradient = CreateRawImage(panel, "LcGradient", 10f, 8f, 290f, 52f, CreateGradientTexture());
            Text onGradient = CreateText(gradient.rectTransform, "LcGradientLabel", 8f, 0f, 274f, 52f, "Text on a gradient background", 20);
            onGradient.alignment = TextAnchor.MiddleLeft;

            RawImage checker = CreateRawImage(panel, "LcChecker", 10f, 68f, 290f, 52f, CreateCheckerTexture());
            checker.uvRect = new Rect(0f, 0f, 290f / 16f, 52f / 16f);
            Text onChecker = CreateText(checker.rectTransform, "LcCheckerLabel", 8f, 0f, 274f, 52f, "Text on a checkerboard background", 20);
            onChecker.alignment = TextAnchor.MiddleLeft;
            onChecker.color = new Color(0.05f, 0.05f, 0.35f, 1f);

            // The text box is moved down by half its height, so the Mask cuts off its lower half.
            Image maskImage = CreateImage(panel, "LcMask", 10f, 132f, 290f, 44f, BoxColor);
            maskImage.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            Text masked = CreateText(maskImage.rectTransform, "LcMaskedText", 8f, 22f, 274f, 44f, "Half of this line is cut by a Mask", 24);
            masked.alignment = TextAnchor.MiddleLeft;

            Image rectMaskImage = CreateImage(panel, "LcRectMask", 10f, 190f, 290f, 44f, BoxColor);
            rectMaskImage.gameObject.AddComponent<RectMask2D>();
            Text rectMasked = CreateText(rectMaskImage.rectTransform, "LcRectMaskedText", 8f, 22f, 274f, 44f, "Half of this line is cut by a RectMask2D", 24);
            rectMasked.alignment = TextAnchor.MiddleLeft;
        }

        private void BuildMisc()
        {
            RectTransform panel = CreatePanel(Overlay, "LcMisc", 638f, 310f, 300f, 96f);
            // No key component: a plain text such as a version number.
            CreateText(panel, "LcVersion", 10f, 8f, 280f, 28f, "Demo build v0.1.0", 16);
            CreateText(panel, "LcChinese", 10f, 44f, 280f, 40f, "演示：这是一段简体中文文本", 20);

            // Outside the screen on purpose (right of the 1280-unit-wide reference area).
            CreateText(Overlay, "LcOffscreen", 1400f, 120f, 260f, 32f, "This text is outside the screen", 18);
        }

        // ---------------------------------------------------------------- helpers

        /// <summary>A child RectTransform with its top-left corner at (x, y) below the parent's top-left corner.</summary>
        protected static RectTransform Place(RectTransform parent, string name, float x, float y, float width, float height)
        {
            var child = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        /// <summary>A child RectTransform that fills the parent, inset by <paramref name="margin"/> on every side.</summary>
        protected static RectTransform Stretch(RectTransform parent, string name, float margin)
        {
            var child = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(margin, margin);
            rect.offsetMax = new Vector2(-margin, -margin);
            return rect;
        }

        protected Text AddText(GameObject target, string value, int fontSize)
        {
            Text text = target.AddComponent<Text>();
            text.font = LegacyFont;
            text.fontSize = fontSize;
            text.color = TextColor;
            text.alignment = TextAnchor.UpperLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.supportRichText = true;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }

        protected Text CreateText(RectTransform parent, string name, float x, float y, float width, float height, string value, int fontSize)
        {
            return AddText(Place(parent, name, x, y, width, height).gameObject, value, fontSize);
        }

        protected static Image AddImage(GameObject target, Color color)
        {
            Image image = target.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        protected static Image CreateImage(RectTransform parent, string name, float x, float y, float width, float height, Color color)
        {
            return AddImage(Place(parent, name, x, y, width, height).gameObject, color);
        }

        protected static RectTransform CreatePanel(RectTransform parent, string name, float x, float y, float width, float height)
        {
            return CreateImage(parent, name, x, y, width, height, PanelColor).rectTransform;
        }

        protected static RawImage CreateRawImage(RectTransform parent, string name, float x, float y, float width, float height, Texture texture)
        {
            RawImage image = Place(parent, name, x, y, width, height).gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        private Texture2D CreateGradientTexture()
        {
            const int width = 256;
            var texture = new Texture2D(width, 1, TextureFormat.RGBA32, false)
            {
                name = "LcDemoGradient",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var from = new Color32(30, 80, 190, 255);
            var to = new Color32(210, 70, 130, 255);
            var pixels = new Color32[width];
            for (int x = 0; x < width; x++)
            {
                pixels[x] = Color32.Lerp(from, to, x / (float)(width - 1));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false);
            _textures.Add(texture);
            return texture;
        }

        private Texture2D CreateCheckerTexture()
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                name = "LcDemoChecker",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Point,
            };
            var light = new Color32(235, 235, 235, 255);
            var dark = new Color32(150, 160, 175, 255);
            texture.SetPixels32(new[] { light, dark, dark, light });
            texture.Apply(false);
            _textures.Add(texture);
            return texture;
        }
    }
}
