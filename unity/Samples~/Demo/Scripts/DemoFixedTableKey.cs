using UnityEngine;
using UnityEngine.UI;

namespace LocCapture.Samples.Demo
{
    /// <summary>
    /// A demo key component without a table field; the demo configuration gives it a fixed table name.
    /// On Start it replaces the text of the <see cref="Text"/> next to it with the display text of <see cref="textId"/>.
    /// </summary>
    public class DemoFixedTableKey : MonoBehaviour
    {
        public string textId;

        private void Start()
        {
            DemoTextService.Apply(GetComponent<Text>(), textId, this);
        }
    }
}
