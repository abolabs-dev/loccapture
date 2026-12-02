using System;
using LocCapture.Capture;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace LocCapture.Tests
{
    public class LocalizationAdapterTests
    {
        private const string GuidN = "0123456789abcdef0123456789abcdef";
        private static readonly Guid TableGuid = Guid.ParseExact(GuidN, "N");

        private SharedTableData _shared;

        [TearDown]
        public void TearDown()
        {
            if (_shared != null) UnityEngine.Object.DestroyImmediate(_shared);
            _shared = null;
        }

        [Test]
        public void TableByName_EntryByName()
        {
            UnityLocalizationKeyParts parts = UnityLocalizationKeyAdapter.ReadParts("UI", "Start", null);

            Assert.AreEqual("UI", parts.TableName);
            Assert.IsNull(parts.TableGuid);
            Assert.AreEqual("Start", parts.EntryName);
            Assert.AreEqual(0L, parts.KeyId);
            Assert.IsFalse(parts.ReferencedById);
        }

        [Test]
        public void TableByGuid_EntryById()
        {
            UnityLocalizationKeyParts parts = UnityLocalizationKeyAdapter.ReadParts(TableGuid, 42L, null);

            Assert.IsNull(parts.TableName);
            Assert.AreEqual(GuidN, parts.TableGuid);
            Assert.IsNull(parts.EntryName);
            Assert.AreEqual(42L, parts.KeyId);
            Assert.IsTrue(parts.ReferencedById);
        }

        [Test]
        public void SharedDataCompletesNamesAndIds()
        {
            _shared = ScriptableObject.CreateInstance<SharedTableData>();
            // The GUID setter is internal; the serialized string is the public way in (OnAfterDeserialize parses it).
            JsonUtility.FromJsonOverwrite("{\"m_TableCollectionNameGuidString\":\"" + GuidN + "\"}", _shared);
            _shared.TableCollectionName = "UI";
            _shared.AddKey("Start", 42L);
            Assert.AreEqual(TableGuid, _shared.TableCollectionNameGuid, "test setup");

            UnityLocalizationKeyParts byGuidAndId = UnityLocalizationKeyAdapter.ReadParts(TableGuid, 42L, _shared);
            Assert.AreEqual("UI", byGuidAndId.TableName);
            Assert.AreEqual(GuidN, byGuidAndId.TableGuid);
            Assert.AreEqual("Start", byGuidAndId.EntryName);
            Assert.AreEqual(42L, byGuidAndId.KeyId);
            Assert.IsTrue(byGuidAndId.ReferencedById);

            UnityLocalizationKeyParts byNames = UnityLocalizationKeyAdapter.ReadParts("UI", "Start", _shared);
            Assert.AreEqual("UI", byNames.TableName);
            Assert.AreEqual(GuidN, byNames.TableGuid);
            Assert.AreEqual("Start", byNames.EntryName);
            Assert.AreEqual(42L, byNames.KeyId);
            Assert.IsFalse(byNames.ReferencedById);
        }

        [Test]
        public void EmptyReference_KeyNull()
        {
            _shared = ScriptableObject.CreateInstance<SharedTableData>();
            _shared.TableCollectionName = "UI";
            _shared.AddKey("Start", 42L);

            string[] emptyTable = UnityLocalizationKeyAdapter.BuildKeyFields(
                UnityLocalizationKeyAdapter.ReadParts(new TableReference(), "Start", null));
            string[] emptyTableWithShared = UnityLocalizationKeyAdapter.BuildKeyFields(
                UnityLocalizationKeyAdapter.ReadParts(new TableReference(), "Start", _shared));
            string[] emptyEntry = UnityLocalizationKeyAdapter.BuildKeyFields(
                UnityLocalizationKeyAdapter.ReadParts("UI", new TableEntryReference(), null));
            string[] emptyEntryWithShared = UnityLocalizationKeyAdapter.BuildKeyFields(
                UnityLocalizationKeyAdapter.ReadParts("UI", new TableEntryReference(), _shared));
            string[] complete = UnityLocalizationKeyAdapter.BuildKeyFields(
                UnityLocalizationKeyAdapter.ReadParts("UI", "Start", null));

            Assert.IsNull(emptyTable);
            Assert.IsNull(emptyTableWithShared);
            Assert.IsNull(emptyEntry);
            Assert.IsNull(emptyEntryWithShared);
            CollectionAssert.AreEqual(
                new[] { "unity-localization", "UI", null, "Start", null, "Start" }, complete,
                "control: a complete reference gives a key");
        }
    }
}
