using System.Collections.Generic;
using LocCapture.Core;
using NUnit.Framework;

namespace LocCapture.Tests
{
    public class ConfigTests
    {
        private static readonly string[] Candidates =
        {
            "Demo.Loc.DemoLocalize",
            "Game.UI.LabelKey",
            "Tools.LabelKey",
            "Game.UI.Panel+Caption",
            "GlobalLoc",
        };

        private const string ExampleConfig =
            "{\n" +
            "  \"configVersion\": 1,\n" +
            "  \"keyAdapters\": [\n" +
            "    { \"component\": \"Demo.Loc.DemoLocalize\", \"keyField\": \"key\", \"fallbackKeyField\": \"sourceKey\" },\n" +
            "    { \"component\": \"LabelKey\", \"keyField\": \"textId\", \"table\": \"Common\" }\n" +
            "  ]\n" +
            "}\n";

        // ---- parsing ----

        [Test]
        public void Parse_ValidConfig_PreservesOrder()
        {
            AssertExample(LocCaptureConfigParser.Parse(ExampleConfig));
        }

        [Test]
        public void Parse_AllowsLeadingBom()
        {
            AssertExample(LocCaptureConfigParser.Parse("\uFEFF" + ExampleConfig));
        }

        private static void AssertExample(LocCaptureConfig config)
        {
            Assert.AreEqual(1, config.ConfigVersion);
            Assert.AreEqual(2, config.KeyAdapters.Count);

            KeyAdapterConfig first = config.KeyAdapters[0];
            Assert.AreEqual("Demo.Loc.DemoLocalize", first.Component);
            Assert.AreEqual("key", first.KeyField);
            Assert.IsNull(first.TableField);
            Assert.IsNull(first.Table);
            Assert.AreEqual("sourceKey", first.FallbackKeyField);

            KeyAdapterConfig second = config.KeyAdapters[1];
            Assert.AreEqual("LabelKey", second.Component);
            Assert.AreEqual("textId", second.KeyField);
            Assert.IsNull(second.TableField);
            Assert.AreEqual("Common", second.Table);
            Assert.IsNull(second.FallbackKeyField);
        }

        private static string Wrap(string adapters) => "{\"configVersion\":1,\"keyAdapters\":[" + adapters + "]}";

        // E1 - E9: every case must throw LocCaptureConfigException.
        [TestCase("E1", "")]
        [TestCase("E1", "{")]
        [TestCase("E1", "{\"configVersion\":1,\"keyAdapters\":[],}")]
        [TestCase("E1", "{\"configVersion\":1,\"keyAdapters\":[]} x")]
        [TestCase("E1", "{'configVersion':1,'keyAdapters':[]}")]
        [TestCase("E2", "[]")]
        [TestCase("E2", "\"text\"")]
        [TestCase("E2", "{\"configVersion\":1,\"keyAdapters\":[],\"extra\":true}")]
        [TestCase("E3", "{\"keyAdapters\":[]}")]
        [TestCase("E3", "{\"configVersion\":2,\"keyAdapters\":[]}")]
        [TestCase("E3", "{\"configVersion\":\"1\",\"keyAdapters\":[]}")]
        [TestCase("E3", "{\"configVersion\":1.5,\"keyAdapters\":[]}")]
        [TestCase("E4", "{\"configVersion\":1}")]
        [TestCase("E4", "{\"configVersion\":1,\"keyAdapters\":{}}")]
        [TestCase("E4", "{\"configVersion\":1,\"keyAdapters\":null}")]
        [TestCase("E5", "{\"configVersion\":1,\"keyAdapters\":[\"GlobalLoc\"]}")]
        [TestCase("E5", "{\"configVersion\":1,\"keyAdapters\":[{\"component\":\"GlobalLoc\",\"keyField\":\"key\",\"extra\":1}]}")]
        [TestCase("E6", "{\"configVersion\":1,\"keyAdapters\":[{\"keyField\":\"key\"}]}")]
        [TestCase("E6", "{\"configVersion\":1,\"keyAdapters\":[{\"component\":\"GlobalLoc\"}]}")]
        [TestCase("E6", "{\"configVersion\":1,\"keyAdapters\":[{\"component\":5,\"keyField\":\"key\"}]}")]
        [TestCase("E6", "{\"configVersion\":1,\"keyAdapters\":[{\"component\":\"GlobalLoc\",\"keyField\":null}]}")]
        [TestCase("E6", "{\"configVersion\":1,\"keyAdapters\":[{\"component\":\"\",\"keyField\":\"key\"}]}")]
        [TestCase("E6", "{\"configVersion\":1,\"keyAdapters\":[{\"component\":\"GlobalLoc\",\"keyField\":\"\"}]}")]
        [TestCase("E7", "{\"configVersion\":1,\"keyAdapters\":[{\"component\":\"GlobalLoc\",\"keyField\":\"key\",\"tableField\":5}]}")]
        [TestCase("E7", "{\"configVersion\":1,\"keyAdapters\":[{\"component\":\"GlobalLoc\",\"keyField\":\"key\",\"table\":true}]}")]
        [TestCase("E7", "{\"configVersion\":1,\"keyAdapters\":[{\"component\":\"GlobalLoc\",\"keyField\":\"key\",\"fallbackKeyField\":[]}]}")]
        [TestCase("E7", "{\"configVersion\":1,\"keyAdapters\":[{\"component\":\"GlobalLoc\",\"keyField\":\"key\",\"table\":\"\"}]}")]
        [TestCase("E7", "{\"configVersion\":1,\"keyAdapters\":[{\"component\":\"GlobalLoc\",\"keyField\":\"key\",\"tableField\":\"\"}]}")]
        [TestCase("E7", "{\"configVersion\":1,\"keyAdapters\":[{\"component\":\"GlobalLoc\",\"keyField\":\"key\",\"fallbackKeyField\":\"\"}]}")]
        [TestCase("E8", "{\"configVersion\":1,\"keyAdapters\":[{\"component\":\"GlobalLoc\",\"keyField\":\"key\",\"tableField\":\"t\",\"table\":\"Common\"}]}")]
        [TestCase("E9", "{\"configVersion\":1,\"configVersion\":1,\"keyAdapters\":[]}")]
        [TestCase("E9", "{\"configVersion\":1,\"keyAdapters\":[{\"component\":\"GlobalLoc\",\"keyField\":\"key\",\"keyField\":\"key2\"}]}")]
        public void Parse_InvalidConfig_Throws(string rule, string text)
        {
            Assert.That(() => LocCaptureConfigParser.Parse(text), Throws.InstanceOf<LocCaptureConfigException>(), rule + ": " + text);
        }

        // ---- type resolution ----

        [TestCase("Demo.Loc.DemoLocalize", "Demo.Loc.DemoLocalize")]
        [TestCase("DemoLocalize", "Demo.Loc.DemoLocalize")]
        [TestCase("Caption", "Game.UI.Panel+Caption")]
        [TestCase("GlobalLoc", "GlobalLoc")]
        [TestCase("Game.UI.LabelKey", "Game.UI.LabelKey")]
        public void ResolveType_FullAndShortNames(string component, string expected)
        {
            Assert.AreEqual(expected, ConfigTypeResolver.Resolve(component, Candidates));
        }

        [Test]
        public void ResolveType_Ambiguous_Throws()
        {
            var ex = Assert.Throws<LocCaptureConfigException>(() => ConfigTypeResolver.Resolve("LabelKey", Candidates));
            StringAssert.Contains("Game.UI.LabelKey", ex.Message);
            StringAssert.Contains("Tools.LabelKey", ex.Message);
        }

        [Test]
        public void ResolveType_NotFound_Throws()
        {
            Assert.Throws<LocCaptureConfigException>(() => ConfigTypeResolver.Resolve("Missing", Candidates));
        }

        [Test]
        public void ResolveType_TwoEntriesSameType_Throws()
        {
            LocCaptureConfig config = LocCaptureConfigParser.Parse(Wrap(
                "{\"component\":\"DemoLocalize\",\"keyField\":\"key\"}," +
                "{\"component\":\"Demo.Loc.DemoLocalize\",\"keyField\":\"key\"}"));
            Assert.Throws<LocCaptureConfigException>(() => ConfigTypeResolver.ResolveAll(config, Candidates));

            // Different types resolve in order.
            LocCaptureConfig distinct = LocCaptureConfigParser.Parse(ExampleConfig.Replace("\"LabelKey\"", "\"Tools.LabelKey\""));
            CollectionAssert.AreEqual(new[] { "Demo.Loc.DemoLocalize", "Tools.LabelKey" }, ConfigTypeResolver.ResolveAll(distinct, Candidates));
        }

        // ---- key decision ----

        private const string Component = "Demo.Loc.DemoLocalize";

        private static KeyAdapterConfig KeyOnly() => new KeyAdapterConfig(Component, "key", null, null, null);
        private static KeyAdapterConfig WithFallback() => new KeyAdapterConfig(Component, "key", null, null, "sourceKey");
        private static KeyAdapterConfig WithTableField() => new KeyAdapterConfig(Component, "key", "tableName", null, null);
        private static KeyAdapterConfig WithFixedTable() => new KeyAdapterConfig(Component, "key", null, "Common", null);

        private static void AssertConfigKey(CaptureKey key, string table, string entry)
        {
            Assert.IsNotNull(key);
            Assert.AreEqual("config", key.Source);
            Assert.AreEqual(table, key.Table);
            Assert.AreEqual(entry, key.Entry);
            Assert.AreEqual(entry, key.Raw);
            Assert.IsNull(key.TableId);
            Assert.IsNull(key.EntryId);
        }

        [Test]
        public void ResolveKey_PrimaryHasValue()
        {
            AssertConfigKey(ConfigKeyResolver.Resolve(KeyOnly(), Component, "ui.confirm", null, null).Key, null, "ui.confirm");
            AssertConfigKey(ConfigKeyResolver.Resolve(WithFallback(), Component, "ui.confirm", null, "Other").Key, null, "ui.confirm");
            AssertConfigKey(ConfigKeyResolver.Resolve(KeyOnly(), Component, " ui.confirm ", null, null).Key, null, " ui.confirm ");
        }

        [Test]
        public void ResolveKey_PrimaryEmpty_NoFallback_IsNull()
        {
            Assert.IsNull(ConfigKeyResolver.Resolve(KeyOnly(), Component, "", null, null).Key);
            Assert.IsNull(ConfigKeyResolver.Resolve(KeyOnly(), Component, null, null, null).Key);
        }

        [Test]
        public void ResolveKey_PrimaryEmpty_FallbackUsed()
        {
            AssertConfigKey(ConfigKeyResolver.Resolve(WithFallback(), Component, "", null, "ui.confirm").Key, null, "ui.confirm");
        }

        [Test]
        public void ResolveKey_PrimaryEmpty_FallbackEmpty_IsNull()
        {
            Assert.IsNull(ConfigKeyResolver.Resolve(WithFallback(), Component, "", null, "").Key);
            Assert.IsNull(ConfigKeyResolver.Resolve(WithFallback(), Component, "", null, null).Key);
        }

        [Test]
        public void ResolveKey_TableField()
        {
            AssertConfigKey(ConfigKeyResolver.Resolve(WithTableField(), Component, "ui.confirm", "UI", null).Key, "UI", "ui.confirm");
            AssertConfigKey(ConfigKeyResolver.Resolve(WithTableField(), Component, "ui.confirm", "", null).Key, null, "ui.confirm");
            AssertConfigKey(ConfigKeyResolver.Resolve(WithTableField(), Component, "ui.confirm", null, null).Key, null, "ui.confirm");
        }

        [Test]
        public void ResolveKey_FixedTable()
        {
            AssertConfigKey(ConfigKeyResolver.Resolve(WithFixedTable(), Component, "ui.confirm", null, null).Key, "Common", "ui.confirm");
        }

        private static void AssertNative(JsonValue native, params object[] expectedPairs)
        {
            Assert.AreEqual(JsonValueKind.Object, native.Kind);
            var actualKeys = new List<string>();
            foreach (var member in native.Members) actualKeys.Add(member.Key);
            var expectedKeys = new List<string>();
            for (int i = 0; i < expectedPairs.Length; i += 2) expectedKeys.Add((string)expectedPairs[i]);
            CollectionAssert.AreEqual(expectedKeys, actualKeys);

            for (int i = 0; i < expectedPairs.Length; i += 2)
            {
                JsonValue value = native.Members[i / 2].Value;
                object expected = expectedPairs[i + 1];
                if (expected is bool b)
                {
                    Assert.AreEqual(JsonValueKind.Bool, value.Kind, (string)expectedPairs[i]);
                    Assert.AreEqual(b, value.BoolValue, (string)expectedPairs[i]);
                }
                else
                {
                    Assert.AreEqual(JsonValueKind.String, value.Kind, (string)expectedPairs[i]);
                    Assert.AreEqual((string)expected, value.StringValue, (string)expectedPairs[i]);
                }
            }
        }

        [Test]
        public void ResolveKey_NativeRecords()
        {
            AssertNative(ConfigKeyResolver.Resolve(KeyOnly(), Component, "ui.confirm", null, null).Native,
                "keyComponent", Component,
                "keyField", "key",
                "keyFieldEmpty", false);

            AssertNative(ConfigKeyResolver.Resolve(WithTableField(), Component, "", "", null).Native,
                "keyComponent", Component,
                "keyField", "key",
                "keyFieldEmpty", true,
                "tableField", "tableName",
                "tableFieldEmpty", true);

            AssertNative(ConfigKeyResolver.Resolve(WithFallback(), Component, "", null, "ui.confirm").Native,
                "keyComponent", Component,
                "keyField", "key",
                "keyFieldEmpty", true,
                "fallbackKeyField", "sourceKey",
                "fallbackKeyFieldEmpty", false);
        }
    }
}
