using LocCapture.Core;
using NUnit.Framework;

namespace LocCapture.Tests
{
    public class KeyMatchTests
    {
        private const string UiShopGuid = "c4f1a2b3d4e5f60718293a4b5c6d7e8f";
        private const string FooterGuid = "3b1e6f0c9d2a4e7f8a5b6c7d8e9f0a1b";

        private static CaptureKey Key(string table, string tableId, string entry, string entryId, string raw)
        {
            return new CaptureKey { Source = "unity-localization", Table = table, TableId = tableId, Entry = entry, EntryId = entryId, Raw = raw };
        }

        [Test]
        public void SameTableIdSameEntryId_Matched()
        {
            CaptureKey built = UnityLocalizationKeyBuilder.Build("UI_Shop", "GUID:c4f1a2b3d4e5f60718293a4b5c6d7e8f", "shop.title", 1048576001, false);
            // First node of the document built by SampleCaptureFactory.BuildSpecSample()
            CaptureKey sample = Key("UI_Shop", UiShopGuid, "shop.title", "1048576001", "shop.title");
            Assert.IsTrue(UnityLocalizationKeyMatcher.Matches(built, sample));
            Assert.IsTrue(UnityLocalizationKeyMatcher.Matches(sample, built));
        }

        [Test]
        public void EntryIdWins_OverEntryText()
        {
            CaptureKey resolved = Key("UI_Shop", FooterGuid, "prices.tax", "1048576044", "id:1048576044");
            CaptureKey unresolved = Key(null, FooterGuid, "1048576044", "1048576044", "id:1048576044");
            Assert.IsTrue(UnityLocalizationKeyMatcher.IsUnresolvedKeyId(unresolved));
            Assert.IsFalse(UnityLocalizationKeyMatcher.IsUnresolvedKeyId(resolved));
            Assert.IsTrue(UnityLocalizationKeyMatcher.Matches(resolved, unresolved));
            Assert.IsTrue(UnityLocalizationKeyMatcher.Matches(unresolved, resolved));
        }

        [Test]
        public void TableIdVsTableNameOnly_NotMatched()
        {
            CaptureKey idOnly = Key(null, UiShopGuid, "shop.title", "1048576001", "shop.title");
            CaptureKey nameOnly = Key("UI_Shop", null, "shop.title", "1048576001", "shop.title");
            Assert.IsFalse(UnityLocalizationKeyMatcher.Matches(idOnly, nameOnly));
            Assert.IsFalse(UnityLocalizationKeyMatcher.Matches(nameOnly, idOnly));
        }

        [Test]
        public void SameTableName_SameResolvedName_Matched()
        {
            CaptureKey a = Key("UI_Shop", null, "shop.title", null, "shop.title");
            CaptureKey b = Key("UI_Shop", null, "shop.title", null, "shop.title");
            Assert.IsTrue(UnityLocalizationKeyMatcher.Matches(a, b));
        }

        [Test]
        public void SameEntryDifferentTable_NotMatched()
        {
            CaptureKey a = Key("UI_Shop", UiShopGuid, "shop.title", "1048576001", "shop.title");
            CaptureKey b = Key("UI_Shop", FooterGuid, "shop.title", "1048576001", "shop.title");
            Assert.IsFalse(UnityLocalizationKeyMatcher.Matches(a, b));
        }

        [Test]
        public void UnresolvedIdVsNameOnly_NotMatched()
        {
            CaptureKey unresolved = Key(null, FooterGuid, "1048576044", "1048576044", "id:1048576044");
            CaptureKey nameOnly = Key(null, FooterGuid, "prices.tax", null, "prices.tax");
            Assert.IsFalse(UnityLocalizationKeyMatcher.Matches(unresolved, nameOnly));
            Assert.IsFalse(UnityLocalizationKeyMatcher.Matches(nameOnly, unresolved));
        }

        [Test]
        public void BuilderOutputs_ByNameAndById_SameTable_Matched()
        {
            CaptureKey byName = UnityLocalizationKeyBuilder.Build("UI_Shop", "GUID:" + UiShopGuid, "shop.title", 1048576001, false);
            CaptureKey byId = UnityLocalizationKeyBuilder.Build(null, "GUID:" + UiShopGuid, null, 1048576001, true);
            Assert.IsNotNull(byName);
            Assert.IsNotNull(byId);
            Assert.IsTrue(UnityLocalizationKeyMatcher.IsUnresolvedKeyId(byId));
            Assert.IsTrue(UnityLocalizationKeyMatcher.Matches(byName, byId));
        }
    }
}
