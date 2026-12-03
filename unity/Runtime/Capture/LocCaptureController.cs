#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LocCapture.Capture
{
    /// <summary>
    /// The hidden <c>LocCapture</c> object: F12 and an IMGUI button start a capture (rule B).
    /// It has no text component, Canvas or other uGUI object.
    /// </summary>
    [AddComponentMenu("")]
    internal sealed class LocCaptureController : MonoBehaviour
    {
        public const string ObjectName = "LocCapture";
        public const string ButtonText = "LocCapture";

        private static LocCaptureController _instance;

        private bool _capturing;
        private bool _buttonClicked;

        public static LocCaptureController Instance => _instance;

        /// <summary>True from the start of a capture until its state has been restored.</summary>
        public bool IsCapturing => _capturing;

        /// <summary>Whether the IMGUI button is drawn.</summary>
        public bool ButtonVisible => !_capturing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            EnsureInstance();
        }

        public static LocCaptureController EnsureInstance()
        {
            if (_instance != null) return _instance;
            var gameObject = new GameObject(ObjectName) { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(gameObject);
            _instance = gameObject.AddComponent<LocCaptureController>();
            return _instance;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void Update()
        {
            bool requested = _buttonClicked;
            _buttonClicked = false;

#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.F12)) requested = true;
#endif
            List<ICaptureTrigger> triggers = LocCaptureRegistry.Triggers();
            foreach (ICaptureTrigger trigger in triggers)
            {
                if (trigger.WasTriggeredThisFrame()) requested = true;
            }

            if (requested) TryStartCapture(null);
        }

        private void OnGUI()
        {
            if (!ButtonVisible) return;
            const float width = 120f;
            const float height = 32f;
            const float margin = 10f;
            // The click only sets a flag; the capture starts in the next Update, so the button is not drawn in that frame.
            if (GUI.Button(new Rect(Screen.width - width - margin, margin, width, height), ButtonText)) _buttonClicked = true;
        }

        /// <summary>Starts a capture unless one is running. <paramref name="onDone"/> receives the result.</summary>
        public bool TryStartCapture(Action<CaptureResult> onDone)
        {
            if (_capturing) return false;
            _capturing = true;
            StartCoroutine(Capture(onDone));
            return true;
        }

        private IEnumerator Capture(Action<CaptureResult> onDone)
        {
            var operation = new CaptureOperation(gameObject.scene);
            try
            {
                bool ok = operation.Begin();
                if (ok)
                {
                    yield return LocCaptureSeams.WaitForEndOfFrame();
                    ok = operation.CollectAndGrabFull();
                }
                if (ok && operation.HideAll())
                {
                    yield return LocCaptureSeams.WaitForEndOfFrame();
                    operation.VerifyHiddenAndGrabNoText();
                }
            }
            finally
            {
                operation.Restore();
                _capturing = false;
            }

            CaptureResult result = operation.Finish();
            onDone?.Invoke(result);
        }
    }
}
#endif
