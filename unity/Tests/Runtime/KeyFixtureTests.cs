using System.Collections;
using System.Reflection;
using LocCapture.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace LocCapture.Tests
{
    /// <summary>
    /// D-1, D-2 (with the fallback field variant) and D-3 with the configuration file adapter.
    /// Fixture texts are translations and never equal any key value, so a key equal to the text would mean the text was used as key.
    /// </summary>
    public class KeyFixtureTests : CaptureTestBase
    {
        private const string NodePathEnd = "/LcKeyCanvas[0]/LcKeyLabel[0]";
        private const string TranslatedText = "Spiel starten";

        private const string ConfigKey =
            "{ \"configVersion\": 1, \"keyAdapters\": [ { \"component\": \"LcFixtureLocalize\", \"keyField\": \"key\" } ] }";
        private const string ConfigKeyWithFallback =
            "{ \"configVersion\": 1, \"keyAdapters\": [ { \"component\": \"LcFixtureLocalize\", \"keyField\": \"key\", \"fallbackKeyField\": \"sourceKey\" } ] }";
        private const string ConfigTableField =
            "{ \"configVersion\": 1, \"keyAdapters\": [ { \"component\": \"LcFixtureLocalize\", \"keyField\": \"key\", \"tableField\": \"tableName\" } ] }";
        private const string ConfigFixedTable =
            "{ \"configVersion\": 1, \"keyAdapters\": [ { \"component\": \"LcFixtureLocalize\", \"keyField\": \"key\", \"table\": \"Common\" } ] }";
        private const string ConfigTwoEntries =
            "{ \"configVersion\": 1, \"keyAdapters\": [ " +
            "{ \"component\": \"LcFixtureLocalize\", \"keyField\": \"key\" }, " +
            "{ \"component\": \"LcFixtureLabelKey\", \"keyField\": \"textId\" } ] }";
        private const string ConfigLabelKey =
            "{ \"configVersion\": 1, \"keyAdapters\": [ { \"component\": \"LcFixtureLabelKey\", \"keyField\": \"textId\" } ] }";
        private const string ConfigMissingField =
            "{ \"configVersion\": 1, \"keyAdapters\": [ { \"component\": \"LcFixtureLocalize\", \"keyField\": \"noSuchField\" } ] }";
        private const string ConfigNumeric =
            "{ \"configVersion\": 1, \"keyAdapters\": [ { \"component\": \"LcFixtureLocalize\", \"keyField\": \"numericKey\" } ] }";

        private Text _text;
        private LcFixtureLocalize _localize;

        private IEnumerator CreateLabel(string text)
        {
            Canvas canvas = CreateOverlayCanvas("LcKeyCanvas");
            _text = CreateText(canvas.transform, "LcKeyLabel", text, new Vector2(10f, 10f), new Vector2(300f, 40f));
            _localize = _text.gameObject.AddComponent<LcFixtureLocalize>();
            yield return Settle();
        }

        private static void SetSourceKey(LcFixtureLocalize component, string value)
        {
            FieldInfo field = typeof(LcFixtureLocalize).GetField("sourceKey", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "test setup: private field sourceKey");
            field.SetValue(component, value);
        }

        /// <summary>Captures, checks that no key equals the node text, and returns the label node.</summary>
        private IEnumerator CaptureLabel()
        {
            yield return CaptureSuccess();
            AssertNoTextAsKey();
        }

        private JsonValue LabelNode => NodeByPathEnd(NodePathEnd);

        private void AssertNoTextAsKey()
        {
            foreach (JsonValue node in Nodes.Items)
            {
                JsonValue key = Member(node, "key");
                if (key.Kind == JsonValueKind.Null) continue;
                string text = Member(node, "text").StringValue;
                Assert.AreNotEqual(text, Member(key, "entry").StringValue, "key.entry equals the text of " + Member(node, "path").StringValue);
                Assert.AreNotEqual(text, Member(key, "raw").StringValue, "key.raw equals the text of " + Member(node, "path").StringValue);
            }
        }

        private static void AssertConfigKey(JsonValue node, string table, string entry, string raw)
        {
            JsonValue key = Member(node, "key");
            Assert.AreEqual(JsonValueKind.Object, key.Kind, "key is an object");
            Assert.AreEqual("config", Member(key, "source").StringValue);
            Assert.AreEqual(table, StringOrNull(Member(key, "table")), "key.table");
            Assert.AreEqual(entry, Member(key, "entry").StringValue, "key.entry");
            Assert.AreEqual(raw, Member(key, "raw").StringValue, "key.raw");
        }

        private static void AssertKeyNull(JsonValue node)
        {
            Assert.AreEqual(JsonValueKind.Null, Member(node, "key").Kind, "key is null");
        }

        // ------------------------------------------------------------------

        [UnityTest]
        public IEnumerator D1_KeyFieldValue()
        {
            yield return CreateLabel(TranslatedText);
            _localize.key = "ui.confirm";
            WriteConfig(ConfigPath1, ConfigKey);

            yield return CaptureLabel();

            AssertConfigKey(LabelNode, null, "ui.confirm", "ui.confirm");
        }

        [UnityTest]
        public IEnumerator D2_EmptyKey_TranslatedText_KeyNull()
        {
            yield return CreateLabel(TranslatedText);
            _localize.key = "";
            WriteConfig(ConfigPath1, ConfigKey);

            yield return CaptureLabel();

            AssertKeyNull(LabelNode);
        }

        [UnityTest]
        public IEnumerator D2_FallbackPrivateField()
        {
            yield return CreateLabel(TranslatedText);
            _localize.key = "";
            SetSourceKey(_localize, "ui.confirm");
            WriteConfig(ConfigPath1, ConfigKeyWithFallback);

            yield return CaptureLabel();

            AssertConfigKey(LabelNode, null, "ui.confirm", "ui.confirm");
        }

        [UnityTest]
        public IEnumerator D3_TableFieldFixedTableNone()
        {
            yield return CreateLabel(TranslatedText);
            _localize.key = "ui.confirm";
            _localize.tableName = "UI";

            WriteConfig(ConfigPath1, ConfigTableField);
            yield return CaptureLabel();
            AssertConfigKey(LabelNode, "UI", "ui.confirm", "ui.confirm");

            WriteConfig(ConfigPath1, ConfigFixedTable);
            yield return CaptureLabel();
            AssertConfigKey(LabelNode, "Common", "ui.confirm", "ui.confirm");

            WriteConfig(ConfigPath1, ConfigKey);
            yield return CaptureLabel();
            AssertConfigKey(LabelNode, null, "ui.confirm", "ui.confirm");
        }

        [UnityTest]
        public IEnumerator SecondEntryProvidesKey_NativeFromProvider()
        {
            yield return CreateLabel(TranslatedText);
            _localize.key = "";
            var labelKey = _text.gameObject.AddComponent<LcFixtureLabelKey>();
            labelKey.textId = "ui.confirm";
            WriteConfig(ConfigPath1, ConfigTwoEntries);

            yield return CaptureLabel();
            JsonValue node = LabelNode;
            AssertConfigKey(node, null, "ui.confirm", "ui.confirm");
            JsonValue native = Member(node, "native");
            Assert.AreEqual("LocCapture.Tests.LcFixtureLabelKey", Member(native, "keyComponent").StringValue);
            Assert.AreEqual("textId", Member(native, "keyField").StringValue);
            Assert.IsFalse(Member(native, "keyFieldEmpty").BoolValue);

            labelKey.textId = "";
            yield return CaptureLabel();
            node = LabelNode;
            AssertKeyNull(node);
            native = Member(node, "native");
            Assert.AreEqual("LocCapture.Tests.LcFixtureLocalize", Member(native, "keyComponent").StringValue);
            Assert.AreEqual("key", Member(native, "keyField").StringValue);
            Assert.IsTrue(Member(native, "keyFieldEmpty").BoolValue);
        }

        [UnityTest]
        public IEnumerator D2_NeverWritesTextAsKey()
        {
            // Every capture above already runs this check; here the D-1, D-2 and D-3 cases run again in one place.
            yield return CreateLabel(TranslatedText);
            var labelKey = _text.gameObject.AddComponent<LcFixtureLabelKey>();
            _localize.tableName = "UI";

            string[] configs = { ConfigKey, ConfigKeyWithFallback, ConfigTableField, ConfigFixedTable, ConfigTwoEntries, ConfigNumeric };
            string[] keys = { "ui.confirm", "" };
            string[] sourceKeys = { "ui.confirm", "" };
            string[] textIds = { "ui.confirm", "" };
            foreach (string config in configs)
            {
                WriteConfig(ConfigPath1, config);
                foreach (string key in keys)
                foreach (string sourceKey in sourceKeys)
                foreach (string textId in textIds)
                {
                    _localize.key = key;
                    SetSourceKey(_localize, sourceKey);
                    labelKey.textId = textId;
                    _localize.numericKey = 1048576001;
                    yield return CaptureLabel();
                    Assert.AreEqual(TranslatedText, Member(LabelNode, "text").StringValue);
                }
            }
        }

        [UnityTest]
        public IEnumerator ConfigFieldMissing_CaptureFails_NoDirectory()
        {
            yield return CreateLabel(TranslatedText);
            _localize.key = "ui.confirm";
            WriteConfig(ConfigPath1, ConfigMissingField);

            ExpectCaptureFailedLog();
            yield return Capture();

            Assert.IsFalse(LastResult.Succeeded);
            StringAssert.Contains("noSuchField", LastResult.Error);
            AssertStateRestored(1f, Alpha(_text, 1f));
            AssertNoNewDirectory();
        }

        [UnityTest]
        public IEnumerator IntegerField_DecimalString()
        {
            yield return CreateLabel(TranslatedText);
            _localize.numericKey = 1048576001;
            WriteConfig(ConfigPath1, ConfigNumeric);

            yield return CaptureLabel();

            AssertConfigKey(LabelNode, null, "1048576001", "1048576001");
        }

        [UnityTest]
        public IEnumerator ConfigLookupOrder()
        {
            yield return CreateLabel(TranslatedText);
            _localize.key = "LabA";
            var labelKey = _text.gameObject.AddComponent<LcFixtureLabelKey>();
            labelKey.textId = "LabB";

            WriteConfig(ConfigPath1, ConfigKey);
            WriteConfig(ConfigPath2, ConfigLabelKey);
            yield return CaptureLabel();
            AssertConfigKey(LabelNode, null, "LabA", "LabA");

            DeleteConfigs();
            WriteConfig(ConfigPath2, ConfigLabelKey);
            yield return CaptureLabel();
            AssertConfigKey(LabelNode, null, "LabB", "LabB");

            DeleteConfigs();
            yield return CaptureLabel();
            AssertKeyNull(LabelNode);
            Assert.IsFalse(Member(LabelNode, "native").ContainsKey("keyComponent"), "no configuration record without a configuration file");
        }
    }
}
