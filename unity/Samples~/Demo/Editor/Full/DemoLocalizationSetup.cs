using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace LocCapture.Samples.Demo.Editor
{
    /// <summary>
    /// Creates what the Full demo scene needs from Unity Localization: Addressables settings, active Localization
    /// settings, the locale <c>en</c> and the string table collection <c>LcDemoStrings</c> with two entries that have
    /// fixed Key IDs. Safe to run again: anything that already exists is kept.
    /// </summary>
    public static class DemoLocalizationSetup
    {
        public const string AssetFolder = "Assets/LocCaptureDemoLocalization";
        public const string SettingsPath = AssetFolder + "/LocCaptureDemoLocalizationSettings.asset";
        public const string LocaleCode = "en";
        public const string TableName = "LcDemoStrings";

        private static readonly string[] EntryKeys = { "demo.loc.title", "demo.loc.subtitle" };
        private static readonly long[] EntryIds = { 1000001L, 1000002L };
        private static readonly string[] EntryTexts = { "Localized Title", "Localized Subtitle" };

        [MenuItem("Tools/LocCapture Demo/Set Up Localization")]
        public static void Run()
        {
            var report = new StringBuilder("LocCapture demo localization setup done.");

            AddressableAssetSettings addressables = AddressableAssetSettingsDefaultObject.GetSettings(true);
            if (addressables == null) throw new InvalidOperationException("Addressables settings could not be created.");
            report.Append("\n  Addressables settings: ").Append(AssetDatabase.GetAssetPath(addressables));

            EnsureFolder();

            LocalizationSettings settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            if (settings != null)
            {
                report.Append("\n  Localization settings: kept ").Append(AssetDatabase.GetAssetPath(settings));
            }
            else
            {
                settings = AssetDatabase.LoadAssetAtPath<LocalizationSettings>(SettingsPath);
                bool created = settings == null;
                if (created)
                {
                    settings = ScriptableObject.CreateInstance<LocalizationSettings>();
                    settings.name = "LocCaptureDemoLocalizationSettings";
                    AssetDatabase.CreateAsset(settings, SettingsPath);
                }
                LocalizationEditorSettings.ActiveLocalizationSettings = settings;
                report.Append("\n  Localization settings: ").Append(created ? "created " : "activated ").Append(SettingsPath);
            }

            Locale locale = FindLocale(LocaleCode);
            if (locale != null)
            {
                report.Append("\n  Locale ").Append(LocaleCode).Append(": kept ").Append(AssetDatabase.GetAssetPath(locale));
            }
            else
            {
                locale = Locale.CreateLocale(LocaleCode);
                string localePath = AssetDatabase.GenerateUniqueAssetPath(AssetFolder + "/LocCaptureDemoLocale_" + LocaleCode + ".asset");
                AssetDatabase.CreateAsset(locale, localePath);
                LocalizationEditorSettings.AddLocale(locale);
                report.Append("\n  Locale ").Append(LocaleCode).Append(": created ").Append(localePath);
            }

            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(TableName);
            if (collection != null)
            {
                report.Append("\n  String table collection ").Append(TableName).Append(": kept ").Append(AssetDatabase.GetAssetPath(collection));
            }
            else
            {
                collection = LocalizationEditorSettings.CreateStringTableCollection(TableName, AssetFolder, new List<Locale> { locale });
                if (collection == null) throw new InvalidOperationException("String table collection " + TableName + " could not be created.");
                report.Append("\n  String table collection ").Append(TableName).Append(": created ").Append(AssetDatabase.GetAssetPath(collection));
            }

            var table = collection.GetTable(locale.Identifier) as StringTable;
            if (table == null)
            {
                table = collection.AddNewTable(locale.Identifier) as StringTable;
                if (table == null) throw new InvalidOperationException("The " + LocaleCode + " table of " + TableName + " could not be created.");
                report.Append("\n  Table ").Append(TableName).Append(" (").Append(LocaleCode).Append("): created ").Append(AssetDatabase.GetAssetPath(table));
            }
            else
            {
                report.Append("\n  Table ").Append(TableName).Append(" (").Append(LocaleCode).Append("): ").Append(AssetDatabase.GetAssetPath(table));
            }

            SharedTableData shared = collection.SharedData;
            for (int i = 0; i < EntryKeys.Length; i++)
            {
                string key = EntryKeys[i];
                long id = EntryIds[i];

                SharedTableData.SharedTableEntry byId = shared.GetEntry(id);
                string keyState;
                if (byId == null)
                {
                    if (shared.Contains(key))
                        throw new InvalidOperationException("Key " + key + " already exists in " + TableName + " with Key ID " + shared.GetId(key) + ", expected " + id + ".");
                    shared.AddKey(key, id);
                    keyState = "added";
                }
                else if (byId.Key != key)
                {
                    throw new InvalidOperationException("Key ID " + id + " in " + TableName + " belongs to key " + byId.Key + ", expected " + key + ".");
                }
                else
                {
                    keyState = "kept";
                }

                StringTableEntry entry = table.GetEntry(id);
                string textState;
                if (entry == null)
                {
                    table.AddEntry(id, EntryTexts[i]);
                    textState = "added";
                }
                else
                {
                    textState = "kept";
                }

                report.Append("\n  Key ").Append(key).Append(" id ").Append(id).Append(": ").Append(keyState)
                      .Append("; ").Append(LocaleCode).Append(" text \"").Append(table.GetEntry(id).Value).Append("\" ").Append(textState);
            }

            EditorUtility.SetDirty(shared);
            EditorUtility.SetDirty(table);
            EditorUtility.SetDirty(collection);
            AssetDatabase.SaveAssets();

            Debug.Log(report.ToString());
        }

        private static void EnsureFolder()
        {
            if (AssetDatabase.IsValidFolder(AssetFolder)) return;
            int slash = AssetFolder.LastIndexOf('/');
            AssetDatabase.CreateFolder(AssetFolder.Substring(0, slash), AssetFolder.Substring(slash + 1));
        }

        private static Locale FindLocale(string code)
        {
            foreach (Locale locale in LocalizationEditorSettings.GetLocales())
            {
                if (locale != null && locale.Identifier.Code == code) return locale;
            }
            return null;
        }
    }
}
