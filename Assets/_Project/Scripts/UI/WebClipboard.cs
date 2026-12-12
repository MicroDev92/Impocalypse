using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.EventSystems;

namespace UI
{
    /// <summary>
    /// Copies text to the clipboard when the button it sits on is tapped.
    ///
    /// GUIUtility.systemCopyBuffer does nothing in a browser, so Web builds go
    /// through Plugins/WebGL/Clipboard.jslib. Browsers only allow a clipboard write
    /// inside a user gesture, so the copy is armed on pointer down and performed by
    /// the browser on the release of the same tap.
    /// </summary>
    public class WebClipboard : MonoBehaviour, IPointerDownHandler
    {
        /// <summary>Returns the text to copy at the moment of the tap.</summary>
        public System.Func<string> Text;

        /// <summary>Also open the phone's share sheet (only where <see cref="CanShare"/>).</summary>
        public bool Share;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void ImpCopyOnRelease(string text, int share);
        [DllImport("__Internal")] private static extern int ImpCanShare();

        /// <summary>A phone or tablet browser with a system share sheet.</summary>
        public static bool CanShare => ImpCanShare() != 0;
#else
        public static bool CanShare => false;
#endif

        public void OnPointerDown(PointerEventData eventData)
        {
            string text = Text?.Invoke();
            if (string.IsNullOrEmpty(text)) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            ImpCopyOnRelease(text, Share ? 1 : 0);
#else
            GUIUtility.systemCopyBuffer = text;
#endif
        }
    }
}
