using _Project.Scripts.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// The in-game menu: a menu icon at the right end of the top bar, opening a
    /// small panel with How to play, the sound level and Leave game. (A MENU button
    /// beside Recenter was tried first; it covered the first card of the hand.)
    ///
    /// Leaving asks first, because it ends the game for everyone: phase progress is
    /// run by the host, so the game cannot carry on with a seat empty. The other
    /// players are told who left by DisconnectWatcher, which reacts to the player
    /// leaving the room - the same path as a dropped connection, only immediate
    /// instead of after Photon's timeout. Before this, the only way out was the
    /// browser's Back button.
    ///
    /// Built in code when the game scene loads; the scene needs no wiring.
    /// </summary>
    public class InGameMenu : MonoBehaviour
    {
        private const float PanelWidth = 520f;
        public const float TopBarSize = 46f, TopBarMargin = 16f;   // SoundToggle sits left of this
        private static readonly Color Body = new(0.93f, 0.88f, 0.80f, 1f);

        private GameObject _overlay;
        private GameObject _menu;
        private GameObject _confirm;
        private TMP_Text _soundLabel;

        // ==========================================
        // SCENE HOOK
        // ==========================================

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            var bar = GameObject.Find("TopBar");
            if (bar == null || !(bar.transform is RectTransform barRect)) return;   // not the game scene

            var root = bar.transform.root;
            var menu = root.GetComponent<InGameMenu>();
            if (menu == null) menu = root.gameObject.AddComponent<InGameMenu>();

            // The icon in the top bar's right corner; the whole square is the tap target.
            var go = new GameObject("MenuButton", typeof(RectTransform), typeof(Image), typeof(Button));
            var rt = (RectTransform)go.transform;
            rt.SetParent(barRect, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0.5f);
            rt.sizeDelta = new Vector2(TopBarSize, TopBarSize);
            rt.anchoredPosition = new Vector2(-TopBarMargin, 13f / 2f);   // 13: the wooden lip at the bar's foot
            go.GetComponent<Image>().color = Color.clear;
            var button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(menu.Open);

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            var irt = (RectTransform)iconGo.transform;
            irt.SetParent(rt, false);
            irt.anchorMin = Vector2.zero;
            irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(5f, 5f);
            irt.offsetMax = new Vector2(-5f, -5f);
            var icon = iconGo.GetComponent<Image>();
            icon.sprite = UIIconSet.Instance != null ? UIIconSet.Instance.menu : null;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            if (icon.sprite == null) icon.color = IconRow.Bright;

            // The "On board" counters move left to make room. Moved, not shrunk:
            // their area has no slack left after the speaker, and shrinking it cut
            // the text off ("ON BO 13/").
            if (barRect.Find("ResourceGroup") is RectTransform counters)
            {
                float shift = TopBarSize + 12f;
                counters.offsetMin = new Vector2(counters.offsetMin.x - shift, counters.offsetMin.y);
                counters.offsetMax = new Vector2(counters.offsetMax.x - shift, counters.offsetMax.y);
            }
        }

        // ==========================================
        // OPEN / CLOSE
        // ==========================================

        public void Open()
        {
            if (_overlay == null) Build();
            _overlay.transform.SetAsLastSibling();
            _overlay.SetActive(true);
            _menu.SetActive(true);
            _confirm.SetActive(false);
            RefreshSound();
        }

        public void Close()
        {
            if (_overlay != null) _overlay.SetActive(false);
        }

        // ==========================================
        // BUILD
        // ==========================================

        private void Build()
        {
            _overlay = new GameObject("InGameMenu", typeof(RectTransform), typeof(Image), typeof(Button));
            var overlay = (RectTransform)_overlay.transform;
            overlay.SetParent(transform, false);
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = overlay.offsetMax = Vector2.zero;
            _overlay.GetComponent<Image>().color = new Color(0.03f, 0.02f, 0.02f, 0.72f);
            var shade = _overlay.GetComponent<Button>();
            shade.transition = Selectable.Transition.None;
            shade.onClick.AddListener(Close);   // tapping outside closes, like How to play

            // ---- the menu ----
            var menu = Panel(overlay, "Menu", 470f);
            _menu = menu.gameObject;
            Label(menu, "MENU", 40f, IconRow.Accent, true, 0f, 34f, PanelWidth, 50f);
            float y = 110f;
            MakeButton(menu, "HOW TO PLAY", y, OpenHowToPlay);
            y += 82f;
            _soundLabel = MakeButton(menu, "SOUND", y, CycleSound);
            y += 82f;
            MakeButton(menu, "LEAVE GAME", y, AskLeave, danger: true);
            y += 98f;
            MakeButton(menu, "BACK TO GAME", y, Close, quiet: true);

            // ---- leave, are you sure ----
            var confirm = Panel(overlay, "ConfirmLeave", 360f);
            _confirm = confirm.gameObject;
            Label(confirm, "LEAVE THE GAME?", 36f, IconRow.Accent, true, 0f, 40f, PanelWidth, 46f);
            Label(confirm, "The game ends for everyone,\nand the others see that you left.", 22f, Body, false, 0f, 104f, PanelWidth, 64f);
            MakeButton(confirm, "LEAVE", 196f, Leave, danger: true);
            MakeButton(confirm, "STAY", 276f, BackToMenu, quiet: true);
        }

        private static RectTransform Panel(RectTransform overlay, string name, float height)
        {
            var icons = UIIconSet.Instance;
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var panel = (RectTransform)go.transform;
            panel.SetParent(overlay, false);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(PanelWidth, height);
            var frame = go.GetComponent<Image>();
            if (icons != null && icons.panelFrame != null)
            {
                frame.sprite = icons.panelFrame;
                frame.type = Image.Type.Sliced;
            }
            else frame.color = new Color(0.16f, 0.10f, 0.08f, 1f);
            frame.raycastTarget = true;   // taps on the panel must not reach the shade
            return panel;
        }

        /// <summary>A full-width button in the panel's style. Returns its label.</summary>
        private static TMP_Text MakeButton(RectTransform panel, string text, float y, UnityEngine.Events.UnityAction action,
                                       bool danger = false, bool quiet = false)
        {
            var icons = UIIconSet.Instance;
            const float width = 340f, height = 64f;
            var go = new GameObject(text, typeof(RectTransform), typeof(Image), typeof(Button));
            var rt = (RectTransform)go.transform;
            rt.SetParent(panel, false);
            Place(rt, (PanelWidth - width) / 2f, y, width, height);

            var image = go.GetComponent<Image>();
            if (icons != null && icons.button != null)
            {
                image.sprite = icons.button;
                image.type = Image.Type.Sliced;
            }
            // The button art is the game's orange-red. Leave is a deeper red; the
            // quiet "back" choices are a muted brown so the eye goes to the others.
            image.color = danger ? new Color(0.78f, 0.36f, 0.32f) : quiet ? new Color(0.62f, 0.50f, 0.42f) : Color.white;
            go.GetComponent<Button>().onClick.AddListener(action);

            var label = Label(rt, text, 26f, IconRow.Bright, true, 0f, 0f, width, height);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(10f, 12f);   // the art has a lip along its bottom edge
            label.rectTransform.offsetMax = new Vector2(-10f, -5f);
            return label;
        }

        private static TMP_Text Label(RectTransform parent, string text, float size, Color color, bool display,
                                      float x, float y, float width, float height)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            Place(rt, x, y, width, height);
            var label = go.GetComponent<TextMeshProUGUI>();
            var icons = UIIconSet.Instance;
            if (display && icons != null && icons.displayFont != null) label.font = icons.displayFont;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            return label;
        }

        private static void Place(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = new Vector2(x, -y);
        }

        // ==========================================
        // ACTIONS
        // ==========================================

        private void OpenHowToPlay()
        {
            Close();
            var howTo = FindAnyObjectByType<HowToPlay>();
            if (howTo != null) howTo.Open();
        }

        private void CycleSound()
        {
            Audio.Sfx.CycleVolume();   // clicks at the new level; the top-bar speaker follows on its own
            RefreshSound();
        }

        private void RefreshSound()
        {
            if (_soundLabel != null) _soundLabel.text = Audio.Sfx.VolumeLabel(longForm: true);
        }

        private void AskLeave()
        {
            _menu.SetActive(false);
            _confirm.SetActive(true);
        }

        private void BackToMenu()
        {
            _confirm.SetActive(false);
            _menu.SetActive(true);
        }

        private void Leave()
        {
            // Leave the ROOM, not the server: the menu needs the connection to start
            // the next game (see GameOverState.ReturnToMenu, which does the same).
            ServiceLocator.GetService<INetworkService>()?.LeaveRoom();
            SceneManager.LoadScene("Launcher");
        }
    }
}
