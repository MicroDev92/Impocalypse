using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Core.Events;
using _Project.Scripts.Utility;
using Core;

namespace UI
{
    /// <summary>
    /// The short announcement when a phase starts: a plaque in the middle of the
    /// screen with the phase name and one line under it, e.g.
    ///
    ///   ROUND 2 OF 4          (the draft banner doubles as the round banner)
    ///   Pick 2, pass the rest
    ///
    /// It pops in, holds for a moment and fades. It never blocks taps, so a player
    /// who already knows what to do can carry on through it.
    ///
    /// The scene object was a greybox band (grey strip, default font); Restyle()
    /// turns it into the plaque at startup, so the scene needs no edits.
    /// </summary>
    public class PhaseAnnouncementBanner : MonoBehaviour
    {
        [SerializeField] private TMP_Text phaseText;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private float displayDuration = 1.4f;
        [SerializeField] private float fadeDuration = 0.35f;

        private const float Width = 660f, Height = 168f;
        private static readonly Color Body = new(0.93f, 0.88f, 0.80f, 1f);

        private IEventBus _eventBus;
        private TMP_Text _subtitle;
        private RectTransform _rect;

        private void Start()
        {
            Restyle();
            if (canvasGroup != null) canvasGroup.alpha = 0f;

            if (ServiceLocator.TryGetService<IEventBus>(out _eventBus))
            {
                _eventBus.Subscribe<GamePhaseChangedEvent>(OnPhaseChanged);
                _eventBus.Subscribe<ProvisionsDrawnEvent>(OnProvisionsDrawn);
            }
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<GamePhaseChangedEvent>(OnPhaseChanged);
            _eventBus?.Unsubscribe<ProvisionsDrawnEvent>(OnProvisionsDrawn);
        }

        // ---- Provisions ----
        // Only the player who drew sees this (the event is raised on their client
        // alone). It waits for a phase banner that is already up, and a phase
        // banner that arrives meanwhile waits for it, so neither cuts the other off.
        private readonly System.Collections.Generic.Queue<System.Func<IEnumerator>> _queue = new();
        private bool _running;
        private RectTransform _cardRow;

        private void OnProvisionsDrawn(ProvisionsDrawnEvent evt)
        {
            var cards = new System.Collections.Generic.List<Cards.CardData>();
            foreach (var s in evt.Cards)
            {
                var c = Cards.CardData.Deserialize(s);
                if (c != null) cards.Add(c);
            }
            if (cards.Count == 0) return;
            Enqueue(() => ShowProvisions(cards));
        }

        private void Enqueue(System.Func<IEnumerator> show)
        {
            _queue.Enqueue(show);
            if (!_running) StartCoroutine(RunQueue());
        }

        private IEnumerator RunQueue()
        {
            _running = true;
            while (_queue.Count > 0)
                yield return StartCoroutine(_queue.Dequeue()());
            _running = false;
        }

        private IEnumerator ShowProvisions(System.Collections.Generic.List<Cards.CardData> cards)
        {
            if (phaseText != null) phaseText.text = "PROVISIONS";
            if (_subtitle != null) _subtitle.text = "";

            var grid = ServiceLocator.GetService<IGridService>();
            var art = FindAnyObjectByType<Construction.ConstructionUIHandler>()?.CardArt;

            // A row of what was drawn: each card's art with its short name under it.
            _cardRow = IconRow.Create(transform, 96f, 18f);
            _cardRow.anchorMin = new Vector2(0f, 0f);
            _cardRow.anchorMax = new Vector2(1f, 0.58f);
            _cardRow.offsetMin = new Vector2(24f, 18f);
            _cardRow.offsetMax = new Vector2(-24f, 0f);
            _cardRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            _cardRow.GetComponent<LayoutElement>().ignoreLayout = true;

            foreach (var card in cards)
            {
                Sprite sprite = null;
                string name;
                if (card.IsTerritory)
                {
                    var tile = grid?.GetTileByCoord(card.Coordinate);
                    sprite = tile != null ? tile.TerrainSprite : null;
                    name = card.Coordinate;
                }
                else
                {
                    sprite = art != null ? art.SpriteFor(card) : null;
                    name = ShortName(card);
                }
                var cell = new GameObject("Drawn", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
                cell.transform.SetParent(_cardRow, false);
                var v = cell.GetComponent<VerticalLayoutGroup>();
                v.childAlignment = TextAnchor.MiddleCenter;
                v.childControlWidth = v.childControlHeight = true;
                v.childForceExpandWidth = v.childForceExpandHeight = false;
                v.spacing = 2f;
                cell.GetComponent<LayoutElement>().preferredWidth = 120f;
                IconRow.Icon(cell.transform, sprite, 64f);
                var label = IconRow.Number(cell.transform, name, Body, 20f);
                label.alignment = TextAlignmentOptions.Center;
            }

            // Taller than a phase banner, and up longer: there is something to read.
            var size = _rect.sizeDelta;
            _rect.sizeDelta = new Vector2(Mathf.Max(Width, 160f * cards.Count + 80f), 230f);
            if (phaseText != null) phaseText.rectTransform.anchorMin = new Vector2(0f, 0.6f);
            Audio.Sfx.Play("pick");

            yield return Present(displayDuration + 1.6f);

            Destroy(_cardRow.gameObject);
            _cardRow = null;
            _rect.sizeDelta = size;
            if (phaseText != null) phaseText.rectTransform.anchorMin = new Vector2(0f, 0.42f);
        }

        private static string ShortName(Cards.CardData c)
        {
            if (c.IsCity) return $"Str {(int)c.Strength}";
            if (c.IsCamp) return $"Camp #{c.Amount}";
            if (c.IsTreasure) return $"+{c.Amount}";
            if (c.IsParchment) return GameLexicon.ParchmentName;
            if (c.IsFarm) return c.Farm == Cards.FarmKind.Special ? "Refinery" : GameLexicon.AltarName;
            if (c.IsSkyTower) return GameLexicon.SkyTowerName;
            if (c.IsBlight) return GameLexicon.BlightName;
            if (c.IsProvisions) return "Provisions";
            return c.ToString();
        }

        private void Restyle()
        {
            var icons = UIIconSet.Instance;

            // The scene still carries the greybox timings (2 s hold, 0.5 s fades),
            // which kept the band over the board for three seconds.
            displayDuration = Mathf.Min(displayDuration, 1.4f);
            fadeDuration = Mathf.Min(fadeDuration, 0.35f);

            _rect = (RectTransform)transform;
            _rect.anchorMin = _rect.anchorMax = _rect.pivot = new Vector2(0.5f, 0.5f);
            _rect.sizeDelta = new Vector2(Width, Height);
            _rect.anchoredPosition = new Vector2(0f, 40f);

            var background = GetComponent<Image>();
            if (background != null)
            {
                if (icons != null && icons.panelFrame != null)
                {
                    background.sprite = icons.panelFrame;
                    background.type = Image.Type.Sliced;
                    background.color = Color.white;
                }
                else background.color = new Color(0.16f, 0.10f, 0.08f, 0.96f);
                background.raycastTarget = false;
            }

            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }

            if (phaseText != null)
            {
                if (icons != null && icons.displayFont != null) phaseText.font = icons.displayFont;
                phaseText.fontSize = 54f;
                phaseText.color = IconRow.Accent;
                phaseText.alignment = TextAlignmentOptions.Center;
                phaseText.textWrappingMode = TextWrappingModes.NoWrap;
                phaseText.raycastTarget = false;
                var rt = phaseText.rectTransform;
                rt.anchorMin = new Vector2(0f, 0.42f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.offsetMin = new Vector2(24f, 0f);
                rt.offsetMax = new Vector2(-24f, -18f);

                var go = new GameObject("Subtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
                go.transform.SetParent(transform, false);
                _subtitle = go.GetComponent<TextMeshProUGUI>();
                _subtitle.fontSize = 24f;
                _subtitle.color = Body;
                _subtitle.alignment = TextAlignmentOptions.Center;
                _subtitle.textWrappingMode = TextWrappingModes.NoWrap;
                _subtitle.raycastTarget = false;
                var srt = _subtitle.rectTransform;
                srt.anchorMin = new Vector2(0f, 0f);
                srt.anchorMax = new Vector2(1f, 0.42f);
                srt.offsetMin = new Vector2(24f, 26f);
                srt.offsetMax = new Vector2(-24f, 0f);
            }
        }

        private void OnPhaseChanged(GamePhaseChangedEvent evt)
        {
            // The final scores screen announces the end of the game itself.
            if (evt.NewPhase == GamePhase.GameOver || evt.NewPhase == GamePhase.Lobby) return;

            var phase = evt.NewPhase;
            Enqueue(() => ShowBanner(phase));
        }

        private IEnumerator ShowBanner(GamePhase phase)
        {
            var game = ServiceLocator.GetService<IGameManager>();
            int round = game?.CurrentRound ?? 1;
            int rounds = game?.MaxRounds ?? 4;
            bool lastRound = round >= rounds;

            (string title, string line) = phase switch
            {
                GamePhase.Draft => (lastRound ? "FINAL ROUND" : $"ROUND {round} OF {rounds}", "Pick 2 cards, pass the rest"),
                GamePhase.Build => ("BUILD", "Place what you drafted"),
                GamePhase.Scoring => (lastRound ? "FINAL SCORING" : "SCORING", lastRound ? "Domains, then pacts" : "Every domain scores"),
                _ => (phase.ToString().ToUpper(), "")
            };
            if (phaseText != null) phaseText.text = title;
            if (_subtitle != null) _subtitle.text = line;

            yield return Present(displayDuration);
        }

        /// <summary>Pops the banner in, holds it for <paramref name="hold"/> seconds, fades it out.</summary>
        private IEnumerator Present(float hold)
        {
            transform.SetAsLastSibling();

            // Pop in: a little overshoot while fading up.
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / fadeDuration)
            {
                float s = 0.85f + 0.15f * t + 0.08f * Mathf.Sin(t * Mathf.PI);
                _rect.localScale = new Vector3(s, s, 1f);
                canvasGroup.alpha = t;
                yield return null;
            }
            _rect.localScale = Vector3.one;
            canvasGroup.alpha = 1f;

            yield return new WaitForSecondsRealtime(hold);

            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / fadeDuration)
            {
                canvasGroup.alpha = 1f - t;
                yield return null;
            }
            canvasGroup.alpha = 0f;
        }
    }
}
