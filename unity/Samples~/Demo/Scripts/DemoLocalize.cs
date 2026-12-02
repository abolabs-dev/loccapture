using UnityEngine;
using UnityEngine.UI;

namespace LocCapture.Samples.Demo
{
    /// <summary>
    /// A stand-in for a game's own localization component. It sits next to a <see cref="Text"/> and,
    /// on Start, replaces the text with the display text from <see cref="DemoTextService"/>.
    /// When <see cref="key"/> is empty, the current text (the source text) is used as the lookup key;
    /// with <see cref="storeSourceKey"/> set, that source key is kept in a private field.
    /// </summary>
    public class DemoLocalize : MonoBehaviour
    {
        public string key;
        public string tableName;
        public bool storeSourceKey;
        [SerializeField] private string sourceKey;

        /// <summary>The source key kept on Start, when <see cref="storeSourceKey"/> is set.</summary>
        public string SourceKey => sourceKey;

        private void Start()
        {
            Text text = GetComponent<Text>();
            if (text == null)
            {
                DemoTextService.Apply(null, key, this);
                return;
            }

            string lookup;
            if (!string.IsNullOrEmpty(key))
            {
                lookup = key;
            }
            else
            {
                lookup = text.text;
                if (storeSourceKey) sourceKey = lookup;
            }
            DemoTextService.Apply(text, lookup, this);
        }
    }
}
