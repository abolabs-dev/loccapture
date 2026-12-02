using UnityEngine;

namespace LocCapture.Tests
{
    /// <summary>Test fixture: a neutral in-house localization component next to a Text.</summary>
    public class LcFixtureLocalize : MonoBehaviour
    {
        public string key;
        [SerializeField] private string sourceKey;
        public string tableName;
        public int numericKey;
    }
}
