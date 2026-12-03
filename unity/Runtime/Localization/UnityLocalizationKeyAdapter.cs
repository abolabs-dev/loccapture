#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using LocCapture.Core;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace LocCapture.Capture
{
    /// <summary>The five values passed to <see cref="UnityLocalizationKeyBuilder.Build"/>.</summary>
    internal readonly struct UnityLocalizationKeyParts
    {
        public UnityLocalizationKeyParts(string tableName, string tableGuid, string entryName, long keyId, bool referencedById)
        {
            TableName = tableName;
            TableGuid = tableGuid;
            EntryName = entryName;
            KeyId = keyId;
            ReferencedById = referencedById;
        }

        public string TableName { get; }
        public string TableGuid { get; }
        public string EntryName { get; }
        public long KeyId { get; }
        public bool ReferencedById { get; }
    }

    /// <summary>
    /// Key adapter for <c>LocalizeStringEvent</c> (rule F). Never starts a load and never touches
    /// <c>LocalizationSettings</c>; <c>locale</c> is not read.
    /// </summary>
    internal sealed class UnityLocalizationKeyAdapter : IKeyAdapter
    {
        public const string RegistrationName = UnityLocalizationKeyBuilder.Source;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            LocCaptureRegistry.RegisterKeyAdapter(RegistrationName, new UnityLocalizationKeyAdapter());
        }

        public CaptureKey GetKey(Component textComponent)
        {
            LocalizeStringEvent localize = textComponent.GetComponent<LocalizeStringEvent>();
            if (localize == null) return null;
            LocalizedString reference = localize.StringReference;
            if (reference == null) return null;

            SharedTableData shared = null;
            AsyncOperationHandle<LocalizedStringDatabase.TableEntryResult> handle = reference.CurrentLoadingOperationHandle;
            if (handle.IsValid() && handle.IsDone)
            {
                StringTable table = handle.Result.Table;
                if (table != null) shared = table.SharedData;
            }

            return BuildKey(ReadParts(reference.TableReference, reference.TableEntryReference, shared));
        }

        /// <summary>
        /// F-2 and F-3: the values given by the references, completed from <paramref name="shared"/> when it is not null.
        /// The table name of a GUID reference is never read from the reference itself, because that getter looks up
        /// LocalizationSettings and may load assets.
        /// </summary>
        public static UnityLocalizationKeyParts ReadParts(TableReference table, TableEntryReference entry, SharedTableData shared)
        {
            string tableName = null;
            string tableGuid = null;
            string entryName = null;
            long keyId = SharedTableData.EmptyId;
            bool referencedById = false;

            switch (table.ReferenceType)
            {
                case TableReference.Type.Name:
                    tableName = table.TableCollectionName;
                    break;
                case TableReference.Type.Guid:
                    tableGuid = table.TableCollectionNameGuid.ToString("N");
                    break;
            }

            switch (entry.ReferenceType)
            {
                case TableEntryReference.Type.Name:
                    entryName = entry.Key;
                    break;
                case TableEntryReference.Type.Id:
                    keyId = entry.KeyId;
                    referencedById = true;
                    break;
            }

            // Shared data belongs to the referenced table; without a table reference it cannot be matched to it.
            if (shared != null && table.ReferenceType != TableReference.Type.Empty)
            {
                if (string.IsNullOrEmpty(tableName) && !string.IsNullOrEmpty(shared.TableCollectionName))
                    tableName = shared.TableCollectionName;
                if (tableGuid == null && shared.TableCollectionNameGuid != Guid.Empty)
                    tableGuid = shared.TableCollectionNameGuid.ToString("N");
                if (string.IsNullOrEmpty(entryName) && keyId != SharedTableData.EmptyId)
                    entryName = shared.GetKey(keyId);
                else if (keyId == SharedTableData.EmptyId && !string.IsNullOrEmpty(entryName))
                    keyId = shared.GetId(entryName);
            }

            return new UnityLocalizationKeyParts(tableName, tableGuid, entryName, keyId, referencedById);
        }

        public static CaptureKey BuildKey(UnityLocalizationKeyParts parts)
        {
            return UnityLocalizationKeyBuilder.Build(parts.TableName, parts.TableGuid, parts.EntryName, parts.KeyId, parts.ReferencedById);
        }

        /// <summary>
        /// The key from <see cref="BuildKey"/> as { source, table, tableId, entry, entryId, raw }, or null when there is no key.
        /// For the Edit Mode tests, which cannot see the Core key type.
        /// </summary>
        public static string[] BuildKeyFields(UnityLocalizationKeyParts parts)
        {
            CaptureKey key = BuildKey(parts);
            if (key == null) return null;
            return new[] { key.Source, key.Table, key.TableId, key.Entry, key.EntryId, key.Raw };
        }
    }
}
#endif
