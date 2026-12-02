using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace LocCapture.Samples.Demo.Full
{
    /// <summary>
    /// Builds everything <see cref="DemoSceneBuilder"/> builds, plus TextMeshPro texts and two legacy texts driven by
    /// Unity Localization (<see cref="LocalizeStringEvent"/>). Needs the TMP Essential Resources and the demo
    /// localization setup (menu Tools/LocCapture Demo/Set Up Localization).
    /// </summary>
    public class FullDemoSceneBuilder : DemoSceneBuilder
    {
        public const string TableName = "LcDemoStrings";
        public const string TitleEntry = "demo.loc.title";
        public const long SubtitleKeyId = 1000002L;

        protected override string SceneTitle => "LocCapture Demo - Full (TextMeshPro, Unity Localization)";

        protected override void BuildExtras()
        {
            BuildTmp();
            BuildLocalization();
        }

        private void BuildTmp()
        {
            RectTransform panel = CreatePanel(Overlay, "LcTmp", 638f, 416f, 300f, 196f);

            CreateTmp(panel, "LcTmpPlain", 10f, 8f, 280f, 36f, "TextMeshPro: plain text", 20f);

            TextMeshProUGUI ellipsis = CreateTmp(panel, "LcTmpEllipsis", 10f, 52f, 280f, 36f,
                "TextMeshPro ellipsis: this long sentence does not fit in the box, so it ends with an ellipsis.", 20f);
            ellipsis.overflowMode = TextOverflowModes.Ellipsis;

            TextMeshProUGUI outlined = CreateTmp(panel, "LcTmpOutline", 10f, 96f, 280f, 36f, "TextMeshPro with an outline", 22f);
            outlined.outlineWidth = 0.25f;
            outlined.outlineColor = new Color32(200, 40, 30, 255);

            CreateTmp(panel, "LcTmpRichText", 10f, 140f, 280f, 36f,
                "<b>Bold</b> and <color=#FFCC33>colored</color> TMP rich text", 20f);

            CreateTmp(WorldCanvas, "LcWorldTmp", 20f, 110f, 360f, 60f, "TextMeshPro on the world canvas", 26f);
        }

        private void BuildLocalization()
        {
            RectTransform panel = CreatePanel(Overlay, "LcUnityLocalization", 954f, 310f, 310f, 96f);

            // Table by name, entry by key name.
            CreateLocalizedText(panel, "LcLocByName", 10f, 8f, 290f, 36f,
                new LocalizedString(TableName, TitleEntry));
            // Table by name, entry by Key ID (1000002 is demo.loc.subtitle).
            CreateLocalizedText(panel, "LcLocById", 10f, 52f, 290f, 36f,
                new LocalizedString(TableName, SubtitleKeyId));
        }

        private TextMeshProUGUI CreateTmp(RectTransform parent, string name, float x, float y, float width, float height, string value, float fontSize)
        {
            TextMeshProUGUI tmp = Place(parent, name, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = fontSize;
            tmp.color = TextColor;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.richText = true;
            tmp.raycastTarget = false;
            tmp.text = value;
            return tmp;
        }

        private Text CreateLocalizedText(RectTransform parent, string name, float x, float y, float width, float height, LocalizedString reference)
        {
            GameObject target = Place(parent, name, x, y, width, height).gameObject;
            // Inactive until the reference and the listener are set, so the first update goes to the listener.
            target.SetActive(false);
            Text text = AddText(target, "(loading)", 20);
            text.alignment = TextAnchor.MiddleLeft;
            LocalizeStringEvent localize = target.AddComponent<LocalizeStringEvent>();
            localize.StringReference = reference;
            localize.OnUpdateString.AddListener(value => text.text = value);
            target.SetActive(true);
            return text;
        }
    }
}
