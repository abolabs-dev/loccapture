using LocCapture.Core;
using NUnit.Framework;

namespace LocCapture.Tests
{
    // Builder arguments: table name, GUID, entry name, Key ID, referenced by ID.
    public class UnityLocalizationKeyTests
    {
        private const string ValidGuid = "GUID:c4f1a2b3d4e5f60718293a4b5c6d7e8f";

        private static void AssertKey(CaptureKey key, string table, string tableId, string entry, string entryId, string raw)
        {
            Assert.IsNotNull(key);
            Assert.AreEqual("unity-localization", key.Source);
            Assert.AreEqual(table, key.Table, "table");
            Assert.AreEqual(tableId, key.TableId, "tableId");
            Assert.AreEqual(entry, key.Entry, "entry");
            Assert.AreEqual(entryId, key.EntryId, "entryId");
            Assert.AreEqual(raw, key.Raw, "raw");
        }

        [Test]
        public void ByName_WithGuid()
        {
            AssertKey(
                UnityLocalizationKeyBuilder.Build("UI_Shop", "GUID:c4f1a2b3d4e5f60718293a4b5c6d7e8f", "shop.title", 1048576001, false),
                "UI_Shop", "c4f1a2b3d4e5f60718293a4b5c6d7e8f", "shop.title", "1048576001", "shop.title");
        }

        [Test]
        public void ById_NameUnresolved()
        {
            AssertKey(
                UnityLocalizationKeyBuilder.Build(null, "3b1e6f0c-9d2a-4e7f-8a5b-6c7d8e9f0a1b", null, 1048576044, true),
                null, "3b1e6f0c9d2a4e7f8a5b6c7d8e9f0a1b", "1048576044", "1048576044", "id:1048576044");
        }

        [Test]
        public void ById_NameResolved()
        {
            AssertKey(
                UnityLocalizationKeyBuilder.Build("UI_Shop", null, "prices.tax", 1048576044, true),
                "UI_Shop", null, "prices.tax", "1048576044", "id:1048576044");
        }

        [Test]
        public void NoTableNoGuid_IsNull()
        {
            Assert.IsNull(UnityLocalizationKeyBuilder.Build(null, null, "shop.title", 1, false));
        }

        [Test]
        public void EmptyGuid_TreatedAsUnknown()
        {
            AssertKey(
                UnityLocalizationKeyBuilder.Build("UI_Shop", "00000000000000000000000000000000", "shop.title", 0, false),
                "UI_Shop", null, "shop.title", null, "shop.title");
        }

        [TestCase("C4F1A2B3-D4E5-F607-1829-3A4B5C6D7E8F")]
        [TestCase("GUID:C4F1A2B3D4E5F60718293A4B5C6D7E8F")]
        public void GuidNormalization(string guid)
        {
            CaptureKey key = UnityLocalizationKeyBuilder.Build("UI_Shop", guid, "shop.title", 1048576001, false);
            Assert.IsNotNull(key);
            Assert.AreEqual("c4f1a2b3d4e5f60718293a4b5c6d7e8f", key.TableId);
        }

        [TestCase(null, false)]
        [TestCase("", false)]
        [TestCase(null, true)]
        [TestCase("", true)]
        public void NoEntry_IsNull(string entryName, bool referencedById)
        {
            Assert.IsNull(UnityLocalizationKeyBuilder.Build("UI_Shop", ValidGuid, entryName, 0, referencedById));
        }

        [Test]
        public void MalformedGuid_TreatedAsUnknown()
        {
            Assert.IsNull(UnityLocalizationKeyBuilder.Build(null, "xyz", "shop.title", 1, false));
        }
    }
}
