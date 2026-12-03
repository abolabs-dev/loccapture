#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.InputSystem;

namespace LocCapture.Capture
{
    /// <summary>F12 through the Input System package.</summary>
    internal sealed class InputSystemCaptureTrigger : ICaptureTrigger
    {
        public const string RegistrationName = "input-system-f12";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            LocCaptureRegistry.RegisterTrigger(RegistrationName, new InputSystemCaptureTrigger());
        }

        public bool WasTriggeredThisFrame()
        {
            return Keyboard.current?.f12Key.wasPressedThisFrame == true;
        }
    }
}
#endif
