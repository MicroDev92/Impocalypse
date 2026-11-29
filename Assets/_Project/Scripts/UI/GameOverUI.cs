using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using _Project.Scripts.Utility;
using Config;
using Core;
using Core.Events;
using Draft.Services;
using Players;
using Scoring;
using StateMachine;
using StateMachine.States;
using UI;

/// <summary>
/// The final scores screen.
///
/// The winner's portrait and name across the top, then a table with every player:
/// their score in each round, what their pacts added at the end, and the total.
/// The rows come in from last place up, the winner last, so the screen builds to
/// the result instead of opening on it.
///
/// "See board" hides the panel so players can look at the final board (the fief
/// outlines and buildings are still there); a small button brings it back.
///
/// Built in code in the same style as How to play and the scoring reveal. The old
/// scene panel (gameOverPanel) is kept hidden; its fields stay only so the scene
/// keeps loading cleanly.
/// </summary>
public class GameOverUI : MonoBehaviour
{
    [Header("Legacy - kept hidden, replaced by the panel built in code")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text winnerText;
    [SerializeField] private Transform scoreContainer;
    [SerializeField] private GameObject scoreEntryPrefab;
    [SerializeField] private GameObject fiefDetailPrefab;
    [SerializeField] private Button playAgainButton;
    [SerializeField] private Button returnToMenuButton;

    private const float PanelWidth = 1180f;
    private const float PanelHeight = 780f;
    private const float RowHeight = 88f;
    private const float RowGap = 10f;
    private const float TableTop = 268f;

    // Column x positions (left edges) inside the panel.
    private const float RankX = 56f, PortraitX = 112f, NameX = 196f, RoundX = 560f, RoundW = 74f;
    private const float PactX = 880f, PactW = 100f, TotalX = 996f, TotalW = 128f;

    private static readonly Color Body = new(0.93f, 0.88f, 0.80f, 1f);
    private static readonly Color RowColor = new(0.30f, 0.19f, 0.13f, 0.85f);
    private static readonly Color WinnerRowColor = new(0.55f, 0.30f, 0.12f, 0.95f);

    private IEventBus _eventBus;
    private PlayerColorPalette _palette;

    private GameObject _overlay;
    private RectTransform _panel;
    private GameObject _showAgain;
    private Coroutine _intro;

    private void Start()
    {
        ServiceLocator.TryGetService(out _eventBus);
        _palette = Resources.Load<PlayerColorPalette>("PlayerColorPalette");

        if (_eventBus != null)
        {
            _eventBus.Subscribe<GameEndedEvent>(OnGameEnded);
            _eventBus.Subscribe<GamePhaseChangedEvent>(OnPhaseChanged);
        }

        if (gameOverPanel != null) gameOverPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (_eventBus != null)
        {
            _eventBus.Unsubscribe<GameEndedEvent>(OnGameEnded);
            _eventBus.Unsubscribe<GamePhaseChangedEvent>(OnPhaseChanged);
        }
    }

    private void OnPhaseChanged(GamePhaseChangedEvent evt)
    {
        if (evt.NewPhase != GamePhase.GameOver) Hide();
    }

    private void OnGameEnded(GameEndedEvent evt) => Show(evt.PlayerScores, evt.EndReason);

    // ==========================================
    // DATA
    // ==========================================

    private class Row
    {
        public int Actor;
        public string Name;
        public Color Color;
        public Sprite Portrait;
        public IReadOnlyList<int> Rounds;
        public int Pacts;
        public int PactCount;
        public int TreasureCount;
        public int Total;
        public int Rank;
    }

    private List<Row> BuildRows(Dictionary<int, int> scores, bool final)
    {
        var network = ServiceLocator.GetService<INetworkService>();
        var players = ServiceLocator.GetService<IPlayerService>();
        var draft = ServiceLocator.GetService<IDraftService>();
        var grid = ServiceLocator.GetService<IGridService>();

        var rows = new List<Row>();
        foreach (var kv in scores)
        {
            var player = players?.GetPlayer(kv.Key);
            var row = new Row
            {
                Actor = kv.Key,
                Name = player != null && !string.IsNullOrEmpty(player.Nickname)
                    ? player.Nickname
                    : network?.GetPlayerName(kv.Key) ?? $"Player {kv.Key}",
                Color = players != null ? players.GetPlayerColor(kv.Key) : Color.white,
                Portrait = _palette != null && player != null && !string.IsNullOrEmpty(player.ImpColor)
                    ? _palette.GetPortrait(player.ImpColor) : null,
                Rounds = RoundScoreHistory.For(kv.Key),
                Total = kv.Value,
            };

            // Pacts only score when the game reaches its end.
            if (final && draft != null && grid != null)
            {
                foreach (var pact in draft.GetPlayerParchments(kv.Key))
                {
                    row.Pacts += ParchmentEvaluator.Evaluate(pact, kv.Key, grid);
                    if (pact.IsTreasure) row.TreasureCount++;
                    else row.PactCount++;
                }
            }
            rows.Add(row);
        }

        // Highest first; equal totals share a rank.
        rows = rows.OrderByDescending(r => r.Total).ThenBy(r => r.Name).ToList();
        for (int i = 0; i < rows.Count; i++)
            rows[i].Rank = i > 0 && rows[i].Total == rows[i - 1].Total ? rows[i - 1].Rank : i + 1;
        return rows;
    }

    // ==========================================
    // SHOW / HIDE
    // ==========================================

    private void Show(Dictionary<int, int> scores, string endReason)
    {
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        Hide();

        bool abandoned = !string.IsNullOrEmpty(endReason);
        var rows = scores != null && scores.Count > 0 ? BuildRows(scores, !abandoned) : new List<Row>();

        BuildScreen(rows, abandoned, endReason);
        _intro = StartCoroutine(Intro(rows.Count));
    }

    private void Hide()
    {
        if (_intro != null) StopCoroutine(_intro);
        _intro = null;
        if (_overlay != null) Destroy(_overlay);
        if (_showAgain != null) Destroy(_showAgain);
        _overlay = null;
        _showAgain = null;
    }

    /// <summary>Hides the results so the final board can be looked at; a button brings them back.</summary>
    private void SeeBoard()
    {
        if (_overlay == null) return;
        _overlay.SetActive(false);
        if (_showAgain != null) _showAgain.SetActive(true);
    }

    private void ShowResultsAgain()
    {
        if (_overlay == null) return;
        _overlay.SetActive(true);
        _overlay.transform.SetAsLastSibling();
        if (_showAgain != null) _showAgain.SetActive(false);
    }

    // ==========================================
    // BUILD
    // ==========================================

    private Transform CanvasRoot()
    {
        var canvas = GameObject.Find("UICanvas_v2");
        if (canvas != null) return canvas.transform;
        var own = GetComponentInParent<Canvas>();
        return own != null ? own.rootCanvas.transform : transform;
    }

    private void BuildScreen(List<Row> rows, bool abandoned, string endReason)
    {
        var icons = UIIconSet.Instance;
        var root = CanvasRoot();

        // Full-screen shade. Unlike How to play it does not close on a tap:
        // there is nothing behind it to go back to.
        _overlay = new GameObject("FinalScores", typeof(RectTransform), typeof(Image));
        var overlay = (RectTransform)_overlay.transform;
        overlay.SetParent(root, false);
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        _overlay.GetComponent<Image>().color = new Color(0.03f, 0.02f, 0.02f, 0.78f);
        overlay.SetAsLastSibling();

        var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        _panel = (RectTransform)panelGo.transform;
        _panel.SetParent(overlay, false);
        _panel.anchorMin = _panel.anchorMax = new Vector2(0.5f, 0.5f);
        _panel.sizeDelta = new Vector2(PanelWidth, PanelHeight);
        var frame = panelGo.GetComponent<Image>();
        if (icons != null && icons.panelFrame != null)
        {
            frame.sprite = icons.panelFrame;
            frame.type = Image.Type.Sliced;
        }
        else frame.color = new Color(0.16f, 0.10f, 0.08f, 1f);

        BuildHeadline(rows, abandoned, endReason);
        BuildTableHeader(rows);
        for (int i = 0; i < rows.Count; i++)
            BuildRow(rows[i], i);

        // Buttons along the bottom.
        float y = PanelHeight - 104f;
        float buttonW = 250f, gap = 24f;
        var labels = new List<(string label, UnityEngine.Events.UnityAction action)>();
        if (!abandoned) labels.Add(("PLAY AGAIN", OnPlayAgain));   // rejoining a room someone left can't work
        labels.Add(("SEE BOARD", SeeBoard));
        labels.Add(("MAIN MENU", OnReturnToMenu));
        float startX = (PanelWidth - (labels.Count * buttonW + (labels.Count - 1) * gap)) / 2f;
        for (int i = 0; i < labels.Count; i++)
            MakeButton(_panel, labels[i].label, startX + i * (buttonW + gap), y, buttonW, 64f, labels[i].action);

        // The way back from "See board": bottom centre, where the hand was - empty
        // now, and clear of the board and of the corner buttons.
        _showAgain = MakeButton((RectTransform)root, "RESULTS", 0f, 0f, 220f, 64f, ShowResultsAgain).gameObject;
        var sa = (RectTransform)_showAgain.transform;
        sa.anchorMin = sa.anchorMax = sa.pivot = new Vector2(0.5f, 0f);
        sa.anchoredPosition = new Vector2(0f, 48f);
        _showAgain.SetActive(false);
    }

    private void BuildHeadline(List<Row> rows, bool abandoned, string endReason)
    {
        var icons = UIIconSet.Instance;

        if (abandoned)
        {
            Label(_panel, "GAME ENDED", 46f, IconRow.Accent, true, TextAlignmentOptions.Center, 0f, 54f, PanelWidth, 58f);
            Label(_panel, char.ToUpper(endReason[0]) + endReason.Substring(1) + ". Scores so far:",
                  22f, Body, false, TextAlignmentOptions.Center, 0f, 122f, PanelWidth, 32f);
            return;
        }
        if (rows.Count == 0)
        {
            Label(_panel, "GAME OVER", 46f, IconRow.Accent, true, TextAlignmentOptions.Center, 0f, 80f, PanelWidth, 58f);
            return;
        }

        var winners = rows.Where(r => r.Rank == 1).ToList();
        string headline = winners.Count == 1
            ? $"{winners[0].Name} RULES THE UNDERWORLD"
            : $"{string.Join(" & ", winners.Select(w => w.Name))} SHARE THE THRONE";

        // Winner's portrait in its ring, centred above the headline (one winner only).
        if (winners.Count == 1 && winners[0].Portrait != null)
        {
            var ring = Img(_panel, "WinnerRing", icons != null ? icons.portraitRing : null, PanelWidth / 2f - 56f, 34f, 112f, 112f);
            ring.color = winners[0].Color;
            if (ring.sprite == null) ring.enabled = false;
            var face = Img(_panel, "WinnerPortrait", winners[0].Portrait, PanelWidth / 2f - 46f, 44f, 92f, 92f);
            face.preserveAspect = true;
        }
        float textY = winners.Count == 1 && winners[0].Portrait != null ? 150f : 70f;
        var title = Label(_panel, headline, 38f, IconRow.Accent, true, TextAlignmentOptions.Center, 40f, textY, PanelWidth - 80f, 48f);
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.enableAutoSizing = true;
        title.fontSizeMin = 24f;
        title.fontSizeMax = 38f;
        Label(_panel, $"{winners[0].Total} {GameLexicon.ScoreName}", 22f, Body, false, TextAlignmentOptions.Center,
              0f, textY + 48f, PanelWidth, 30f);
    }

    private void BuildTableHeader(List<Row> rows)
    {
        var icons = UIIconSet.Instance;
        float y = TableTop - 34f;
        int rounds = Mathf.Max(4, rows.Count > 0 ? rows.Max(r => r.Rounds.Count) : 0);

        for (int i = 0; i < rounds; i++)
            Label(_panel, $"R{i + 1}", 22f, IconRow.Soft, true, TextAlignmentOptions.Center, RoundX + i * RoundW, y, RoundW, 28f);

        if (icons != null && icons.pact != null)
            Img(_panel, "PactIcon", icons.pact, PactX + PactW / 2f - 18f, y - 6f, 36f, 36f).preserveAspect = true;
        else
            Label(_panel, GameLexicon.ParchmentName.ToUpper() + "S", 20f, IconRow.Soft, true, TextAlignmentOptions.Center, PactX, y, PactW, 28f);

        if (icons != null && icons.infamy != null)
            Img(_panel, "InfamyIcon", icons.infamy, TotalX + TotalW / 2f - 18f, y - 6f, 36f, 36f).preserveAspect = true;
    }

    private void BuildRow(Row row, int index)
    {
        var icons = UIIconSet.Instance;
        bool winner = row.Rank == 1;
        float y = TableTop + index * (RowHeight + RowGap);

        // Each row has its own CanvasGroup so it can fade in on its own.
        var rowGo = new GameObject($"Row{index}", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        var rt = (RectTransform)rowGo.transform;
        rt.SetParent(_panel, false);
        Place(rt, 40f, y, PanelWidth - 80f, RowHeight);
        var bg = rowGo.GetComponent<Image>();
        if (icons != null && icons.chip != null)
        {
            bg.sprite = icons.chip;
            bg.type = Image.Type.Sliced;
        }
        bg.color = winner ? WinnerRowColor : RowColor;
        bg.raycastTarget = false;

        // Positions below are panel columns; the row starts 40 px in.
        const float o = -40f;
        float mid = (RowHeight - 44f) / 2f;

        Label(rt, row.Rank.ToString(), 40f, winner ? IconRow.Accent : IconRow.Soft, true, TextAlignmentOptions.Center,
              RankX + o, mid - 2f, 48f, 48f);

        var ring = Img(rt, "Ring", icons != null ? icons.portraitRing : null, PortraitX + o, (RowHeight - 70f) / 2f, 70f, 70f);
        ring.color = row.Color;
        if (ring.sprite == null) ring.enabled = false;
        if (row.Portrait != null)
            Img(rt, "Portrait", row.Portrait, PortraitX + o + 7f, (RowHeight - 56f) / 2f, 56f, 56f).preserveAspect = true;

        // The name sits in the middle of the row, or a little higher when a pact
        // count goes under it.
        var subParts = new List<string>();
        if (row.PactCount > 0) subParts.Add($"{row.PactCount} {GameLexicon.ParchmentName.ToLower()}{(row.PactCount == 1 ? "" : "s")}");
        if (row.TreasureCount > 0) subParts.Add($"{row.TreasureCount} treasure{(row.TreasureCount == 1 ? "" : "s")}");
        string sub = string.Join(", ", subParts);
        bool hasSub = !string.IsNullOrEmpty(sub);
        var name = Label(rt, row.Name, 28f, IconRow.Bright, true, TextAlignmentOptions.MidlineLeft,
                         NameX + o, hasSub ? mid - 12f : mid + 2f, 340f, 40f);
        name.textWrappingMode = TextWrappingModes.NoWrap;
        name.overflowMode = TextOverflowModes.Ellipsis;
        if (hasSub)
            Label(rt, sub, 17f, IconRow.Soft, false, TextAlignmentOptions.Left, NameX + o, mid + 28f, 340f, 24f);

        int rounds = Mathf.Max(4, row.Rounds.Count);
        for (int i = 0; i < rounds; i++)
        {
            string value = i < row.Rounds.Count ? row.Rounds[i].ToString() : "-";
            Label(rt, value, 26f, Body, true, TextAlignmentOptions.Center, RoundX + i * RoundW + o, mid, RoundW, 44f);
        }

        Label(rt, row.PactCount + row.TreasureCount > 0 || row.Pacts != 0 ? $"+{row.Pacts}" : "-", 26f, Body, true, TextAlignmentOptions.Center,
              PactX + o, mid, PactW, 44f);
        Label(rt, row.Total.ToString(), 40f, winner ? IconRow.Accent : IconRow.Bright, true, TextAlignmentOptions.Center,
              TotalX + o, mid - 4f, TotalW, 50f);
    }

    /// <summary>Rows appear from last place up, the winner last with a chime.</summary>
    private IEnumerator Intro(int count)
    {
        var rows = new List<CanvasGroup>();
        for (int i = 0; i < count; i++)
        {
            var row = _panel.Find($"Row{i}");
            if (row == null) continue;
            var group = row.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            rows.Add(group);
        }

        yield return new WaitForSecondsRealtime(0.35f);
        for (int i = rows.Count - 1; i >= 0; i--)
        {
            bool winner = i == 0;
            var rt = (RectTransform)rows[i].transform;
            Vector2 home = rt.anchoredPosition;
            Audio.Sfx.Play(winner ? "total" : "score_tick", winner ? 1f : 0.9f + 0.1f * (rows.Count - i));

            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.3f)
            {
                float e = 1f - (1f - t) * (1f - t);
                rows[i].alpha = e;
                rt.anchoredPosition = home + new Vector2(0f, -18f * (1f - e));
                yield return null;
            }
            rows[i].alpha = 1f;
            rt.anchoredPosition = home;
            yield return new WaitForSecondsRealtime(winner ? 0f : 0.25f);
        }
        _intro = null;
    }

    // ==========================================
    // HELPERS
    // ==========================================

    private static Button MakeButton(RectTransform parent, string text, float x, float y, float width, float height,
                                     UnityEngine.Events.UnityAction action)
    {
        var icons = UIIconSet.Instance;
        var go = new GameObject(text, typeof(RectTransform), typeof(Image), typeof(Button));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        Place(rt, x, y, width, height);
        var image = go.GetComponent<Image>();
        if (icons != null && icons.button != null)
        {
            image.sprite = icons.button;
            image.type = Image.Type.Sliced;
        }
        else image.color = new Color(0.78f, 0.28f, 0.16f, 1f);
        var button = go.GetComponent<Button>();
        button.onClick.AddListener(action);

        // Centred on the button face: the art has a lip along its bottom edge.
        var label = Label(rt, text, 24f, IconRow.Bright, true, TextAlignmentOptions.Center, 0f, 0f, width, height);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(10f, 12f);
        label.rectTransform.offsetMax = new Vector2(-10f, -5f);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        return button;
    }

    private static Image Img(RectTransform parent, string name, Sprite sprite, float x, float y, float width, float height)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        Place(rt, x, y, width, height);
        var image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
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

    // ==========================================
    // BUTTONS
    // ==========================================

    private void OnPlayAgain()
    {
        var stateMachine = ServiceLocator.GetService<GameStateMachine>();
        stateMachine?.GetState<GameOverState>()?.PlayAgain();
    }

    private void OnReturnToMenu()
    {
        var stateMachine = ServiceLocator.GetService<GameStateMachine>();
        stateMachine?.GetState<GameOverState>()?.ReturnToMenu();
    }
}
