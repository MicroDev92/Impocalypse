using UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Audio
{
    /// <summary>
    /// The volume control: a speaker icon whose sound waves show the level.
    ///
    ///   three waves = 100%, two = 60%, one = 30%, a red cross = muted
    ///
    /// Tapping cycles the level. The visible waves ripple outward one after
    /// another, so the icon reads as "sound is on" even at a glance, and it gives
    /// a quick pop when the level changes. Muted, it sits still.
    ///
    /// It places itself when a scene loads: at the right end of the game's top bar
    /// (where it covers nothing), and in the top-right corner of the main menu.
    /// The art is five stacked layers drawn by Tools/ArtGen (icons.js) so each wave
    /// can be shown and animated on its own.
    /// </summary>
    public class SoundToggle : MonoBehaviour
    {
        private const float Period = 1.5f;     // one ripple across all three waves
        private const float WaveDelay = 0.16f; // between neighbouring waves
        private const float PopTime = 0.22f;

        // The speaker's centre within the 256 px icon frame: waves scale out from it.
        private static readonly Vector2 Centre = new(118f / 256f, 128f / 256f);

        private RectTransform _icon;
        private Image[] _waves;
        private Image _cross;
        private float _pop = 1f;

        // ==========================================
        // PLACEMENT
        // ==========================================

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Game: the right end of the top bar, just left of the menu button
            // (UI.InGameMenu takes the corner). The "On board" counters move left
            // to make room for both, so nothing in the bar is covered.
            var bar = GameObject.Find("TopBar");
            if (bar != null && bar.transform is RectTransform barRect)
            {
                const float size = 46f, lip = 13f;   // lip: wooden edge at the foot of the bar art
                const float margin = UI.InGameMenu.TopBarMargin + UI.InGameMenu.TopBarSize + 12f;
                var toggle = Create(barRect, size);
                var rt = (RectTransform)toggle.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
                rt.pivot = new Vector2(1f, 0.5f);
                rt.anchoredPosition = new Vector2(-margin, lip / 2f);

                if (barRect.Find("ResourceGroup") is RectTransform counters)
                    // Shrink by the speaker's own width only; the menu button moves
                    // the counters along for its slot (InGameMenu).
                    counters.offsetMax = new Vector2(counters.offsetMax.x - (size + 22f), counters.offsetMax.y);
                return;
            }

            // Lobby (GameRoom): the top-right corner, as on the main menu.
            var room = Object.FindAnyObjectByType<GameRoomUI>();
            if (room != null && room.GetComponentInParent<Canvas>() is Canvas roomCanvas)
            {
                var toggle = Create((RectTransform)roomCanvas.rootCanvas.transform, 72f);
                var rt = (RectTransform)toggle.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-40f, -40f);
                return;
            }

            // Main menu: the top-right corner.
            var options = GameObject.Find("OptionsButton");
            if (options != null && options.transform.parent is RectTransform menu)
            {
                var toggle = Create(menu, 72f);
                var rt = (RectTransform)toggle.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-40f, -40f);
            }
        }

        /// <summary>Builds the control under <paramref name="parent"/>; position it afterwards.</summary>
        public static SoundToggle Create(RectTransform parent, float size)
        {
            var icons = UIIconSet.Instance;

            var go = new GameObject("SoundToggle", typeof(RectTransform), typeof(Image), typeof(Button));
            var root = (RectTransform)go.transform;
            root.SetParent(parent, false);
            root.sizeDelta = new Vector2(size, size);

            // Invisible, but the whole square is the tap target.
            go.GetComponent<Image>().color = Color.clear;
            var button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;

            var toggle = go.AddComponent<SoundToggle>();
            toggle._icon = Layer(root, "Icon", null);
            Layer(toggle._icon, "Speaker", icons != null ? icons.speaker : null);
            toggle._waves = new[]
            {
                Layer(toggle._icon, "Wave1", icons != null ? icons.speakerWave1 : null).GetComponent<Image>(),
                Layer(toggle._icon, "Wave2", icons != null ? icons.speakerWave2 : null).GetComponent<Image>(),
                Layer(toggle._icon, "Wave3", icons != null ? icons.speakerWave3 : null).GetComponent<Image>(),
            };
            toggle._cross = Layer(toggle._icon, "Mute", icons != null ? icons.speakerMute : null).GetComponent<Image>();

            button.onClick.AddListener(toggle.Cycle);
            toggle.Refresh();
            return toggle;
        }

        /// <summary>A full-size layer of the icon. Null sprite = an empty container.</summary>
        private static RectTransform Layer(RectTransform parent, string name, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.pivot = Centre;   // so scaling a wave grows it out from the speaker

            if (sprite != null || name != "Icon")
            {
                var image = go.AddComponent<Image>();
                image.sprite = sprite;
                image.preserveAspect = true;
                image.raycastTarget = false;
                image.enabled = sprite != null;
            }
            return rt;
        }

        // ==========================================
        // BEHAVIOUR
        // ==========================================

        private void Cycle()
        {
            Sfx.CycleVolume();   // plays a click at the NEW level, so the change is heard
            _pop = 0f;
            Refresh();
        }

        private int WavesShown => Sfx.MasterVolume <= 0f ? 0 : Sfx.Steps.Length - 1 - Sfx.VolumeStep;

        private void Refresh()
        {
            int shown = WavesShown;
            for (int i = 0; i < _waves.Length; i++)
                _waves[i].gameObject.SetActive(i < shown && _waves[i].sprite != null);
            if (_cross != null) _cross.gameObject.SetActive(shown == 0 && _cross.sprite != null);
        }

        private void Update()
        {
            // Pop when the level changes: overshoot, then settle.
            if (_pop < 1f)
            {
                _pop = Mathf.Min(1f, _pop + Time.unscaledDeltaTime / PopTime);
                float s = 1f + 0.28f * Mathf.Sin(_pop * Mathf.PI) * (1f - _pop * 0.5f);
                _icon.localScale = new Vector3(s, s, 1f);
            }

            // Ripple: each visible wave brightens and swells a little in turn,
            // innermost first, like sound leaving the speaker.
            int shown = WavesShown;
            float t = Time.unscaledTime;
            for (int i = 0; i < shown && i < _waves.Length; i++)
            {
                float phase = Mathf.Repeat((t - i * WaveDelay) / Period, 1f);
                float pulse = phase < 0.35f ? Mathf.Sin(phase / 0.35f * Mathf.PI) : 0f;
                var c = _waves[i].color;
                c.a = 0.55f + 0.45f * pulse;
                _waves[i].color = c;
                float s = 1f + 0.07f * pulse;
                _waves[i].rectTransform.localScale = new Vector3(s, s, 1f);
            }
        }
    }
}
