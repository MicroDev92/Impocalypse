using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// One screen that explains the game: what happens in a round, how a domain
    /// scores, and what pacts are. Opened from a "How to play" button on the main
    /// menu and a "?" button next to Recenter in the game; it also opens by itself
    /// the first time someone reaches the main menu.
    ///
    /// Everything is built in code when a scene loads, so neither scene needs
    /// wiring. The buttons are copies of an existing button in that scene, so they
    /// match its look without knowing anything about it.
    /// </summary>
    public class HowToPlay : MonoBehaviour
    {
        private const string SeenKey = "impocalypse.howto.seen";
        private const float PanelWidth = 1180f;
        private const float PanelHeight = 780f;

        private static readonly Color Body = new(0.93f, 0.88f, 0.80f, 1f);

        private GameObject _overlay;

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
            // Main menu: a full button under the join row.
            var options = GameObject.Find("OptionsButton");
            if (options != null)
            {
                var howTo = Attach(options.transform.root);
                var button = CopyButton(options, "HowToPlayButton", "HOW TO PLAY", 22f);
                var rt = (RectTransform)button.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(300f, 56f);
                rt.anchoredPosition = new Vector2(-100f, -335f);
                button.onClick.AddListener(howTo.Open);

                var sound = SoundButton(options, true);
                var srt = (RectTransform)sound.transform;
                srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
                srt.pivot = new Vector2(0.5f, 0.5f);
                srt.sizeDelta = new Vector2(180f, 56f);
                srt.anchoredPosition = new Vector2(160f, -335f);

                if (PlayerPrefs.GetInt(SeenKey, 0) == 0)
                {
                    PlayerPrefs.SetInt(SeenKey, 1);
                    PlayerPrefs.Save();
                    howTo.Open();
                }
                return;
            }

            // Game: a small "?" button beside Recenter.
            var recenter = GameObject.Find("RecenterButton");
            if (recenter != null)
            {
                var howTo = Attach(recenter.transform.root);
                var button = CopyButton(recenter, "HowToPlayButton", "?", 32f);
                var source = (RectTransform)recenter.transform;
                var rt = (RectTransform)button.transform;
                rt.sizeDelta = new Vector2(64f, source.sizeDelta.y);
                float px = source.pivot.x;
                rt.anchoredPosition = source.anchoredPosition +
                    new Vector2(source.rect.width * (1f - px) + 14f + 64f * px, 0f);
                button.onClick.AddListener(howTo.Open);

                var sound = SoundButton(recenter, false);
                var srt = (RectTransform)sound.transform;
                srt.sizeDelta = new Vector2(120f, source.sizeDelta.y);
                srt.anchoredPosition = rt.anchoredPosition + new Vector2(64f * (1f - px) + 14f + 120f * px, 0f);
            }
        }

        /// <summary>A copied button that cycles the sound volume and shows the current step.</summary>
        private static Button SoundButton(GameObject source, bool longForm)
        {
            var button = CopyButton(source, "SoundButton", Audio.Sfx.VolumeLabel(longForm), longForm ? 20f : 20f);
            var label = button.GetComponentInChildren<TMP_Text>(true);
            button.onClick.AddListener(() =>
            {
                Audio.Sfx.CycleVolume();
                if (label != null) label.text = Audio.Sfx.VolumeLabel(longForm);
            });
            return button;
        }

        private static HowToPlay Attach(Transform canvasRoot)
        {
            var existing = canvasRoot.GetComponent<HowToPlay>();
            return existing != null ? existing : canvasRoot.gameObject.AddComponent<HowToPlay>();
        }

        /// <summary>A copy of a styled button with its own label and no behaviour of its own.</summary>
        private static Button CopyButton(GameObject source, string name, string label, float fontSize)
        {
            var copy = Instantiate(source, source.transform.parent);
            copy.name = name;

            // Drop any script that came along with the copy; only the look is wanted.
            // Immediately, not Destroy(): the Recenter script wires its click in Start,
            // which would otherwise still run on the copy before a deferred removal.
            foreach (var behaviour in copy.GetComponents<MonoBehaviour>())
                if (!(behaviour is Graphic) && !(behaviour is Selectable) && !(behaviour is LayoutElement))
                    DestroyImmediate(behaviour);

            var button = copy.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();

            var text = copy.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
            {
                text.text = label;
                text.fontSize = fontSize;
            }
            return button;
        }

        // ==========================================
        // OPEN / CLOSE
        // ==========================================

        public void Open()
        {
            if (_overlay == null) Build();
            _overlay.transform.SetAsLastSibling();
            _overlay.SetActive(true);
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
            var icons = UIIconSet.Instance;

            // Full-screen shade; it also swallows clicks meant for what is behind it.
            _overlay = new GameObject("HowToPlay", typeof(RectTransform), typeof(Image), typeof(Button));
            var overlay = (RectTransform)_overlay.transform;
            overlay.SetParent(transform, false);
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = overlay.offsetMax = Vector2.zero;
            _overlay.GetComponent<Image>().color = new Color(0.03f, 0.02f, 0.02f, 0.82f);
            var shade = _overlay.GetComponent<Button>();
            shade.transition = Selectable.Transition.None;
            shade.onClick.AddListener(Close);

            var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            var panel = (RectTransform)panelGo.transform;
            panel.SetParent(overlay, false);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(PanelWidth, PanelHeight);
            var frame = panelGo.GetComponent<Image>();
            if (icons != null && icons.panelFrame != null)
            {
                frame.sprite = icons.panelFrame;
                frame.type = Image.Type.Sliced;
            }
            else frame.color = new Color(0.16f, 0.10f, 0.08f, 1f);
            frame.raycastTarget = true;   // clicks on the panel itself must not close it

            Label(panel, "HOW TO PLAY", 44f, IconRow.Accent, true, TextAlignmentOptions.Center, 0f, 46f, PanelWidth, 56f);
            Label(panel, "Imps race to rule the underworld. After 4 rounds, the most infamy wins.",
                  21f, Body, false, TextAlignmentOptions.Center, 0f, 106f, PanelWidth, 32f);

            // ---- left column: a round ----
            float leftX = 70f, colW = 500f, y = 168f;
            Label(panel, "EACH ROUND", 26f, IconRow.Accent, true, TextAlignmentOptions.Left, leftX, y, colW, 34f);
            y += 50f;
            y = Step(panel, icons != null ? icons.tile : null, "1  DRAFT",
                     "Pick 2 cards from your hand and pass the rest on. Repeat until every hand is empty.", leftX, y, colW);
            y = Step(panel, icons != null ? icons.strength : null, "2  BUILD",
                     "Place the citadels, farms and other buildings you drafted on tiles you own.", leftX, y, colW);
            y = Step(panel, icons != null ? icons.infamy : null, "3  SCORE",
                     "Every domain scores. Watch the totals add up, then the next round begins.", leftX, y, colW);

            // ---- right column: scoring ----
            float rightX = 620f;
            y = 168f;
            Label(panel, "SCORING", 26f, IconRow.Accent, true, TextAlignmentOptions.Left, rightX, y, colW, 34f);
            y += 50f;
            y = Step(panel, icons != null ? icons.domain : null, "DOMAINS",
                     "Tiles you own that touch each other form a domain. Each domain scores on its own.", rightX, y, colW);

            // The formula, in the same icons the sidebar uses.
            var formula = IconRow.Create(panel, 48f, 8f);
            Place(formula, rightX, y, colW, 48f);
            IconRow.Icon(formula, icons != null ? icons.strength : null, 40f);
            IconRow.Number(formula, "STRENGTH", IconRow.Bright, 22f);
            IconRow.Number(formula, "x", IconRow.Soft, 22f);
            IconRow.Icon(formula, icons != null ? icons.wealth : null, 40f);
            IconRow.Number(formula, "WEALTH", IconRow.Bright, 22f);
            IconRow.Number(formula, "=", IconRow.Soft, 22f);
            IconRow.Icon(formula, icons != null ? icons.infamy : null, 40f);
            y += 58f;

            Label(panel, "Strength: the towers on the domain's citadels.", 20f, Body, false, TextAlignmentOptions.Left, rightX, y, colW, 28f);
            y += 32f;
            Label(panel, "Wealth: how many different resources it has.", 20f, Body, false, TextAlignmentOptions.Left, rightX, y, colW, 28f);
            y += 34f;
            var resources = IconRow.Create(panel, 36f, 6f);
            Place(resources, rightX, y, colW, 36f);
            if (icons != null)
                foreach (var sprite in new[] { icons.charwood, icons.bloodroot, icons.souls, icons.demonsilk, icons.soulwine, icons.ectoplasm })
                    IconRow.Icon(resources, sprite, 32f);
            y += 44f;
            Label(panel, "No citadel, or no resource, and the domain scores 0.", 20f, IconRow.Soft, false, TextAlignmentOptions.Left, rightX, y, colW, 28f);
            y += 44f;
            Step(panel, icons != null ? icons.pact : null, "PACTS",
                 "Secret cards you draft. They score extra at the very end of the game.", rightX, y, colW);

            // ---- tips and close ----
            Label(panel, "Tip: tap a player's portrait to see their land. Hover a territory card to see what it is worth.",
                  19f, IconRow.Soft, false, TextAlignmentOptions.Center, 0f, PanelHeight - 132f, PanelWidth, 28f);

            var closeGo = new GameObject("GotIt", typeof(RectTransform), typeof(Image), typeof(Button));
            var close = (RectTransform)closeGo.transform;
            close.SetParent(panel, false);
            Place(close, (PanelWidth - 260f) / 2f, PanelHeight - 92f, 260f, 64f);
            var closeImage = closeGo.GetComponent<Image>();
            if (icons != null && icons.button != null)
            {
                closeImage.sprite = icons.button;
                closeImage.type = Image.Type.Sliced;
            }
            else closeImage.color = new Color(0.78f, 0.28f, 0.16f, 1f);
            closeGo.GetComponent<Button>().onClick.AddListener(Close);
            // Centred on the button face: the art has a lip along its bottom edge.
            var closeLabel = Label(close, "GOT IT", 26f, IconRow.Bright, true, TextAlignmentOptions.Center, 0f, 0f, 260f, 64f);
            closeLabel.rectTransform.anchorMin = Vector2.zero;
            closeLabel.rectTransform.anchorMax = Vector2.one;
            closeLabel.rectTransform.offsetMin = new Vector2(10f, 12f);
            closeLabel.rectTransform.offsetMax = new Vector2(-10f, -5f);

            _overlay.SetActive(false);
        }

        /// <summary>Icon on the left; a heading and a short sentence beside it. Returns the next y.</summary>
        private float Step(RectTransform panel, Sprite icon, string heading, string text, float x, float y, float width)
        {
            if (icon != null)
            {
                var go = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                var rt = (RectTransform)go.transform;
                rt.SetParent(panel, false);
                Place(rt, x, y + 4f, 52f, 52f);
                var image = go.GetComponent<Image>();
                image.sprite = icon;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }

            float textX = x + 68f, textW = width - 68f;
            Label(panel, heading, 22f, IconRow.Bright, true, TextAlignmentOptions.Left, textX, y, textW, 28f);
            Label(panel, text, 19f, Body, false, TextAlignmentOptions.TopLeft, textX, y + 30f, textW, 52f);
            return y + 96f;
        }

        private static TMP_Text Label(RectTransform parent, string text, float size, Color color, bool display,
                                      TextAlignmentOptions alignment, float x, float y, float width, float height)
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
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            return label;
        }

        /// <summary>Positions a rect by its top-left corner, in the parent's top-left coordinates.</summary>
        private static void Place(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = new Vector2(x, -y);
        }
    }
}
