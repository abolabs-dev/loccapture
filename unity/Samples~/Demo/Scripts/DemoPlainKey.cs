using UnityEngine;
using UnityEngine.UI;

namespace LocCapture.Samples.Demo
{
    /// <summary>
    /// A demo key component with no table at all.
    /// On Start it replaces the text of the <see cref="Text"/> next to it with the display text of <see cref="id"/>.
    /// </summary>
    public class DemoPlainKey : MonoBehaviour
    {
        public string id;

        private void Start()
        {
            DemoTextService.Apply(GetComponent<Text>(), id, this);
        }
    }
}
