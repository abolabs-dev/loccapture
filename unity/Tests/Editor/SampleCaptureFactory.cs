using System;
using System.Collections.Generic;
using LocCapture.Core;

namespace LocCapture.Tests
{
    /// <summary>Builds capture models for the serializer tests.</summary>
    internal static class SampleCaptureFactory
    {
        private const string UiShopGuid = "c4f1a2b3d4e5f60718293a4b5c6d7e8f";

        /// <summary>A hand-written capture document that uses every field. It is not stored as a file in spec/examples.</summary>
        public static CaptureDocument BuildSpecSample()
        {
            return new CaptureDocument
            {
                SpecVersion = "0.1",
                Tool = new CaptureNameVersion { Name = "LocCapture", Version = "0.1.0" },
                Engine = new CaptureNameVersion { Name = "unity", Version = "2022.3.21f1" },
                App = new CaptureApp { Name = "Sample Game", Version = "0.9.3", Platform = "WindowsPlayer", RunMode = "player" },
                CapturedAt = new DateTime(2026, 12, 1, 7, 30, 12, DateTimeKind.Utc),
                Label = "JSON validation sample (no image files)",
                Session = new CaptureSession { Id = "3f6c1d2e-8a4b-4c7d-9e21-5b0f7a9c1d42", Sequence = 3 },
                Scenes = new CaptureScenes
                {
                    Active = "Shop[0]",
                    Loaded = new List<CaptureLoadedScene>
                    {
                        new CaptureLoadedScene { Segment = "Shop[0]", Name = "Shop", Path = "Assets/Scenes/Shop.unity" },
                    },
                },
                Locale = new CaptureLocale { Code = "en", Source = "unity-localization" },
                Screen = new CaptureScreen
                {
                    Width = 2560,
                    Height = 1440,
                    Dpi = 96,
                    SafeArea = new CaptureRect { X = 0, Y = 0, W = 2560, H = 1440 },
                },
                Images = new CaptureImages
                {
                    Full = new CaptureImage { File = "screen_full.png", Width = 2560, Height = 1440 },
                    NoText = new CaptureImage { File = "screen_notext.png", Width = 2560, Height = 1440 },
                },
                Nodes = new List<CaptureNode>
                {
                    // 1. Title
                    TmpNode(
                        "Shop[0]/Canvas[0]/Header[0]/Title[0]", "Shop",
                        UlKey("UI_Shop", UiShopGuid, "shop.title", "1048576001", "shop.title"),
                        new CaptureRect { X = 1013.33, Y = 53.33, W = 533.33, H = 106.67 },
                        new List<CapturePoint>
                        {
                            new CapturePoint(1013.33, 53.33),
                            new CapturePoint(1546.67, 53.33),
                            new CapturePoint(1546.67, 160.0),
                            new CapturePoint(1013.33, 160.0),
                        },
                        "visible", "NotoSans-Bold SDF", 48, null, new List<string> { "bold" },
                        "center", "middle", false, 0, "#FFFFFFFF",
                        "Overflow", false, "NoWrap"),

                    // 2. Coins
                    TmpNode(
                        "Shop[0]/Canvas[0]/Header[0]/Coins[0]", "12,500",
                        null,
                        new CaptureRect { X = 2133.33, Y = 53.33, W = 373.33, H = 80 },
                        null,
                        "visible", "NotoSans-Regular SDF", 36, null, new List<string>(),
                        "right", "middle", false, 0, "#FFD54FFF",
                        "Overflow", false, "NoWrap"),

                    // 3. Description
                    TmpNode(
                        "Shop[0]/Canvas[0]/ItemList[0]/Item(Clone)[0]/Description[0]",
                        "A blade forged in dragon fire. Deals heavy damage to armored enemies and grants <b>+20% critical rate</b> while your health is below half. Cannot be sold or traded.",
                        UlKey("UI_Shop", UiShopGuid, "item.sword.desc", "1048576017", "item.sword.desc"),
                        new CaptureRect { X = 400, Y = 400, W = 1466.67, H = 160 },
                        null,
                        "ellipsis", "NotoSans-Regular SDF", 28, null, new List<string>(),
                        "left", "top", true, 4, "#E0E0E0FF",
                        "Ellipsis", false, "Normal"),

                    // 4. Buy label, first item
                    LegacyBuyLabel("Shop[0]/Canvas[0]/ItemList[0]/Item(Clone)[0]/BuyButton[0]/Label[0]", 400),

                    // 5. Buy label, second item
                    LegacyBuyLabel("Shop[0]/Canvas[0]/ItemList[0]/Item(Clone)[1]/BuyButton[0]/Label[0]", 640),

                    // 6. Banner
                    TmpNode(
                        "Shop[0]/Canvas[0]/Banner[0]/Text[0]",
                        "Limited-time sale: every legendary weapon is 50% off until the end of the winter festival!",
                        UlKey("UI_Shop", UiShopGuid, "shop.banner.sale", "1048576030", "shop.banner.sale"),
                        new CaptureRect { X = 480, Y = 1200, W = 1600, H = 133.33 },
                        null,
                        "shrink", "NotoSans-Bold SDF", 24, new CaptureAutoSize { Min = 18, Max = 36 }, new List<string> { "bold" },
                        "center", "middle", true, 0, "#FFFFFFFF",
                        "Truncate", true, "Normal"),

                    // 7. Hint
                    TmpNode(
                        "Shop[0]/Canvas[0]/Footer[0]/Hint[0]", "Prices include tax.",
                        UlKey(null, "3b1e6f0c9d2a4e7f8a5b6c7d8e9f0a1b", "1048576044", "1048576044", "id:1048576044"),
                        new CaptureRect { X = 480, Y = 1360, W = 1600, H = 53.33 },
                        null,
                        "clip", "NotoSans-Regular SDF", 22, null, new List<string> { "italic" },
                        "center", "middle", false, 0, "#B0B0B0FF",
                        "Masking", false, "NoWrap"),
                },
                Extensions = JsonValue.NewObject()
                    .Add("com.example.samplegame", JsonValue.NewObject()
                        .Add("buildChannel", "nightly")
                        .Add("systemLanguage", "Japanese")),
            };
        }

        private static CaptureKey UlKey(string table, string tableId, string entry, string entryId, string raw)
        {
            return new CaptureKey { Source = "unity-localization", Table = table, TableId = tableId, Entry = entry, EntryId = entryId, Raw = raw };
        }

        private static CaptureCanvas ShopCanvas()
        {
            return new CaptureCanvas { Path = "Shop[0]/Canvas[0]", RenderMode = "screenSpaceOverlay", SortingLayer = "Default", SortingOrder = 0 };
        }

        private static CaptureNode TmpNode(
            string path, string text, CaptureKey key, CaptureRect rect, List<CapturePoint> corners,
            string overflow, string fontName, double fontSize, CaptureAutoSize autoSize, List<string> fontStyle,
            string alignH, string alignV, bool wrap, double lineSpacing, string color,
            string nativeOverflowMode, bool nativeAutoSizing, string nativeWrappingMode)
        {
            return new CaptureNode
            {
                Id = CapturePath.ComputeId(path),
                Path = path,
                Component = "TMPro.TextMeshProUGUI",
                Text = text,
                Key = key,
                Rect = rect,
                Corners = corners,
                PxPerUnit = 1.3333,
                Overflow = overflow,
                Style = new CaptureStyle
                {
                    Font = new CaptureFont { Name = fontName, AssetPath = null, Guid = null },
                    FontSize = fontSize,
                    AutoSize = autoSize,
                    FontStyle = fontStyle,
                    Align = new CaptureAlign { Horizontal = alignH, Vertical = alignV },
                    Wrap = wrap,
                    LineSpacing = new CaptureSpacing { Value = lineSpacing, Unit = "em100" },
                    CharacterSpacing = new CaptureSpacing { Value = 0, Unit = "em100" },
                    Color = color,
                    RichText = true,
                },
                Canvas = ShopCanvas(),
                Native = JsonValue.NewObject()
                    .Add("overflowMode", nativeOverflowMode)
                    .Add("enableAutoSizing", nativeAutoSizing)
                    .Add("textWrappingMode", nativeWrappingMode)
                    .Add("margin", JsonValue.NewArray().Add(0f).Add(0f).Add(0f).Add(0f)),
            };
        }

        private static CaptureNode LegacyBuyLabel(string path, double y)
        {
            return new CaptureNode
            {
                Id = CapturePath.ComputeId(path),
                Path = path,
                Component = "UnityEngine.UI.Text",
                Text = "Buy",
                Key = new CaptureKey { Source = "config", Table = null, Entry = "BTN_BUY", Raw = "BTN_BUY" },
                Rect = new CaptureRect { X = 2000, Y = y, W = 266.67, H = 80 },
                PxPerUnit = 1.3333,
                Overflow = "clip",
                Style = new CaptureStyle
                {
                    Font = new CaptureFont { Name = "LegacyRuntime", AssetPath = null, Guid = null },
                    FontSize = 32,
                    AutoSize = null,
                    FontStyle = new List<string>(),
                    Align = new CaptureAlign { Horizontal = "center", Vertical = "middle" },
                    Wrap = true,
                    LineSpacing = new CaptureSpacing { Value = 1, Unit = "multiplier" },
                    CharacterSpacing = null,
                    Color = "#FFFFFFFF",
                    RichText = false,
                },
                Canvas = ShopCanvas(),
                Native = JsonValue.NewObject()
                    .Add("horizontalOverflow", "Wrap")
                    .Add("verticalOverflow", "Truncate")
                    .Add("resizeTextForBestFit", false)
                    .Add("alignByGeometry", false)
                    .Add("keyComponent", "Game.UI.LocText")
                    .Add("keyField", "textId"),
            };
        }

        /// <summary>A small valid capture with one node, for focused serializer tests.</summary>
        public static CaptureDocument BuildMinimal()
        {
            const string path = "Shop[0]/Canvas[0]/Header[0]/Title[0]";
            return new CaptureDocument
            {
                SpecVersion = "0.1",
                Tool = new CaptureNameVersion { Name = "LocCapture", Version = "0.1.0" },
                Engine = new CaptureNameVersion { Name = "unity", Version = "6000.3.29f1" },
                App = new CaptureApp { Name = "Test", Version = "1.0", Platform = "WindowsEditor", RunMode = "editor" },
                CapturedAt = new DateTime(2026, 12, 1, 7, 30, 12, DateTimeKind.Utc),
                Scenes = new CaptureScenes
                {
                    Active = "Shop[0]",
                    Loaded = new List<CaptureLoadedScene> { new CaptureLoadedScene { Segment = "Shop[0]", Name = "Shop", Path = null } },
                },
                Locale = new CaptureLocale { Code = "en", Source = "config" },
                Screen = new CaptureScreen { Width = 1920, Height = 1080, Dpi = null },
                Images = new CaptureImages
                {
                    Full = new CaptureImage { File = "screen_full.png", Width = 1920, Height = 1080 },
                    NoText = new CaptureImage { File = "screen_notext.png", Width = 1920, Height = 1080 },
                },
                Nodes = new List<CaptureNode> { MinimalNode(path) },
            };
        }

        public static CaptureNode MinimalNode(string path)
        {
            return new CaptureNode
            {
                Id = CapturePath.ComputeId(path),
                Path = path,
                Component = "UnityEngine.UI.Text",
                Text = "Hello",
                Key = null,
                Rect = new CaptureRect { X = 10, Y = 20, W = 100, H = 30 },
                PxPerUnit = 1,
                Overflow = "visible",
                Style = new CaptureStyle
                {
                    Font = new CaptureFont { Name = "LegacyRuntime" },
                    FontSize = 14,
                    FontStyle = new List<string>(),
                    Align = new CaptureAlign { Horizontal = "left", Vertical = "top" },
                    Wrap = true,
                    LineSpacing = new CaptureSpacing { Value = 1, Unit = "multiplier" },
                    Color = "#FFFFFFFF",
                    RichText = true,
                },
            };
        }
    }
}
