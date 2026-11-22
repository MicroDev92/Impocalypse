using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Config;
using Core.Events;
using Draft.Services;
using Players;
using Scoring;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using _Project.Scripts.Utility;

namespace UI
{
    /// <summary>
    /// The scoring reveal: at the end of a round the game walks through the players
    /// one at a time, lights up each of their domains on the board and shows the
    /// sum it is worth - strength x wealth - adding up to their round total. On the
    /// last round each player's pacts are added on top.
    ///
    /// It is the payoff of the round and the only place a new player sees HOW
    /// scoring works, so it is deliberately slow enough to read: about five
    /// seconds a player. Players who have seen it can skip it, but only together -
    /// one impatient player must not take it away from the others - so Skip is a
    /// vote, and the reveal ends when every player has voted.
    ///
    /// Presentation only. The scores are computed by ScoringState before this
    /// starts; nothing here changes them. Each client runs its own copy from the
    /// same board, so no reveal data is sent over the network - only skip votes.
    ///
    /// The component adds itself to the game canvas when the game scene loads and
    /// builds its own panel, so the scene needs no wiring.
    /// </summary>
    public class ScoringReveal : MonoBehaviour
    {
        public const float SecondsPerPlayer = 5f;
        public const float PactSecondsPerPlayer = 3f;   // final round only
        public const float BlightSeconds = 1.6f;        // per player who cast a Blight this round
        private const int MaxDomainsShown = 4;
        private const string FocusKey = "scoring-reveal";
        private const string CanvasName = "UICanvas_v2";

        private static ScoringReveal _instance;

        /// <summary>True once every player has voted to skip the reveal that is running.</summary>
        public static bool SkipAgreed { get; private set; }

        /// <summary>How long ScoringState should hold the scoring phase for this many players.</summary>
        public static float DurationFor(int playerCount, bool finalRound)
        {
            float perPlayer = SecondsPerPlayer + (finalRound ? PactSecondsPerPlayer : 0f);
            return Mathf.Max(1, playerCount) * perPlayer + 0.5f;
        }

        /// <summary>Called by ScoringState when the scoring phase starts.</summary>
        public static void Begin(bool finalRound)
        {
            SkipAgreed = false;
            if (_instance != null) _instance.StartReveal(finalRound);
        }

        /// <summary>Called by ScoringState as it leaves the scoring phase.</summary>
        public static void End()
        {
            if (_instance != null) _instance.StopReveal();
        }

        // ==========================================
        // LIFETIME
        // ==========================================

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            SkipAgreed = false;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            var canvas = GameObject.Find(CanvasName);
            if (canvas != null && canvas.GetComponent<ScoringReveal>() == null)
                canvas.AddComponent<ScoringReveal>();
        }

        private RectTransform _panel;
        private Image _portrait;
        private TMP_Text _name, _line, _total, _skipLabel;
        private RectTransform _lineRow;
        private Coroutine _routine;
        private INetworkService _network;
        private PlayerColorPalette _palette;
        private readonly HashSet<int> _skipVotes = new();
        private bool _votedSkip;

        private void Awake()
        {
            _instance = this;
            _palette = Resources.Load<PlayerColorPalette>("PlayerColorPalette");
            BuildPanel();
            _panel.gameObject.SetActive(false);
        }

        private void Start()
        {
            if (ServiceLocator.TryGetService(out _network) && _network != null)
                _network.OnEventReceived += OnNetworkEvent;
        }

        private void OnDestroy()
        {
            if (_network != null) _network.OnEventReceived -= OnNetworkEvent;
            if (_instance == this) _instance = null;
        }

        // ==========================================
        // PANEL
        // ==========================================

        private void BuildPanel()
        {
            var icons = UIIconSet.Instance;

            var go = new GameObject("ScoringReveal", typeof(RectTransform), typeof(Image));
            _panel = (RectTransform)go.transform;
            _panel.SetParent(transform, false);
            _panel.anchorMin = _panel.anchorMax = new Vector2(0.5f, 0f);
            _panel.pivot = new Vector2(0.5f, 0f);
            _panel.sizeDelta = new Vector2(620f, 150f);
            _panel.anchoredPosition = new Vector2(0f, 36f);
            var background = go.GetComponent<Image>();
            if (icons != null && icons.panelInset != null)
            {
                background.sprite = icons.panelInset;
                background.type = Image.Type.Sliced;
            }
            else background.color = new Color(0.12f, 0.07f, 0.055f, 0.96f);

            _portrait = Child<Image>("Portrait");
            Place(_portrait.rectTransform, new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(104f, 104f), new Vector2(0f, 0.5f));
            _portrait.preserveAspect = true;
            _portrait.raycastTarget = false;

            _name = Text("Name", 26f, IconRow.Bright, TextAlignmentOptions.MidlineLeft);
            Stretch(_name.rectTransform, 138f, 98f, -150f, -14f);

            // Middle line: the sum for the domain being shown, in icons.
            _lineRow = IconRow.Create(_panel, 40f, 6f);
            Stretch(_lineRow, 138f, 54f, -150f, -56f);
            _line = Text("Line", 20f, IconRow.Soft, TextAlignmentOptions.MidlineLeft);
            Stretch(_line.rectTransform, 138f, 54f, -150f, -56f);

            _total = Text("Total", 30f, IconRow.Accent, TextAlignmentOptions.MidlineLeft);
            Stretch(_total.rectTransform, 138f, 10f, -150f, -100f);

            // Skip is a vote: the label shows how many have agreed so far.
            var skipGo = new GameObject("Skip", typeof(RectTransform), typeof(Image), typeof(Button));
            var skip = (RectTransform)skipGo.transform;
            skip.SetParent(_panel, false);
            Place(skip, new Vector2(1f, 0f), new Vector2(-16f, 16f), new Vector2(126f, 46f), new Vector2(1f, 0f));
            var skipImage = skipGo.GetComponent<Image>();
            skipImage.sprite = icons != null ? icons.chip : null;
            skipImage.type = Image.Type.Sliced;
            skipImage.color = new Color(0.47f, 0.29f, 0.16f, 1f);
            skipGo.GetComponent<Button>().onClick.AddListener(VoteSkip);
            _skipLabel = Text("Label", 18f, IconRow.Bright, TextAlignmentOptions.Center, skip);
            Stretch(_skipLabel.rectTransform, 0f, 0f, 0f, 0f);
        }

        private T Child<T>(string name) where T : Component
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(T));
            go.transform.SetParent(_panel, false);
            return go.GetComponent<T>();
        }

        private TMP_Text Text(string name, float size, Color color, TextAlignmentOptions alignment, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent != null ? parent : _panel, false);
            var text = go.GetComponent<TextMeshProUGUI>();
            var icons = UIIconSet.Instance;
            if (icons != null && icons.displayFont != null) text.font = icons.displayFont;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            return text;
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size, Vector2 pivot)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
        }

        private static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(right, top);
        }

        // ==========================================
        // REVEAL
        // ==========================================

        private void StartReveal(bool finalRound)
        {
            StopReveal();
            _skipVotes.Clear();
            _votedSkip = false;
            UpdateSkipLabel();
            _panel.gameObject.SetActive(true);
            _panel.SetAsLastSibling();
            _routine = StartCoroutine(Reveal(finalRound));
        }

        private void StopReveal()
        {
            if (_routine != null) StopCoroutine(_routine);
            _routine = null;
            if (BoardFocus.IsActive(FocusKey)) BoardFocus.Clear();
            if (_panel != null) _panel.gameObject.SetActive(false);
        }

        private IEnumerator Reveal(bool finalRound)
        {
            var grid = ServiceLocator.GetService<IGridService>();
            if (grid == null) yield break;

            foreach (int actor in PlayerOrder(grid))
            {
                var domains = FiefCalculator.CalculateFiefs(actor, grid)
                                            .OrderByDescending(f => f.Score)
                                            .ThenByDescending(f => f.Tiles.Count)
                                            .ToList();
                ShowPlayer(actor);

                // Whole territory first, so it is clear whose turn this is.
                var owned = grid.GetOwnedTiles(actor);
                BoardFocus.Show(FocusKey, () => owned);
                SetLine(null, domains.Count == 0 ? "No domains yet" : $"{domains.Count} domain{(domains.Count == 1 ? "" : "s")}");
                SetTotal(0);
                yield return new WaitForSeconds(0.8f);

                // Then the domains, best first. Small ones beyond the limit are added
                // in one step so a sprawling player still fits in the five seconds.
                var shown = domains.Take(MaxDomainsShown).ToList();
                var rest = domains.Skip(MaxDomainsShown).ToList();
                int steps = shown.Count + (rest.Count > 0 ? 1 : 0);
                float perStep = steps > 0 ? (SecondsPerPlayer - 1.6f) / steps : 0f;
                int running = 0;

                foreach (var domain in shown)
                {
                    var tiles = domain.Tiles;
                    BoardFocus.Show(FocusKey, () => tiles);
                    SetLine(domain, null);
                    Audio.Sfx.Play("domain");
                    yield return CountTotal(running, running + domain.Score, perStep);
                    running += domain.Score;
                }

                if (rest.Count > 0)
                {
                    var tiles = rest.SelectMany(d => d.Tiles).ToList();
                    BoardFocus.Show(FocusKey, () => tiles);
                    int restScore = rest.Sum(d => d.Score);
                    SetLine(null, $"{rest.Count} smaller domain{(rest.Count == 1 ? "" : "s")}: +{restScore}");
                    yield return CountTotal(running, running + restScore, perStep);
                    running += restScore;
                }

                // Round total over the whole territory again.
                BoardFocus.Show(FocusKey, () => owned);
                SetLine(null, "This round");
                SetTotal(running);
                Audio.Sfx.Play("total");
                yield return new WaitForSeconds(steps > 0 ? 0.8f : SecondsPerPlayer - 0.8f);

                // A Blight's price comes off after the domains, over the tiles it hit.
                if (BlightBoard.LastPrices.TryGetValue(actor, out int price) && price > 0)
                {
                    var blighted = BlightBoard.Tiles.Where(t => BlightBoard.CasterOf(t) == actor).ToList();
                    BoardFocus.Show(FocusKey, () => blighted);
                    SetLine(null, $"{GameLexicon.BlightName} price: -{price}");
                    Audio.Sfx.Play("deny", 0.8f);
                    yield return CountTotal(running, running - price, BlightSeconds);
                    running -= price;
                }

                if (finalRound)
                {
                    int bonus = PactBonus(actor, grid, out int count);
                    SetLine(null, count == 0 ? "No pacts" : $"{count} pact{(count == 1 ? "" : "s")}: +{bonus}");
                    yield return CountTotal(running, running + bonus, PactSecondsPerPlayer - 0.8f);
                    yield return new WaitForSeconds(0.8f);
                }
            }
        }

        /// <summary>Slot order if the player service knows it, else whoever owns land.</summary>
        private static List<int> PlayerOrder(IGridService grid)
        {
            if (ServiceLocator.TryGetService(out IPlayerService players) && players != null)
            {
                var ordered = players.GetPlayersInSlotOrder();
                if (ordered != null && ordered.Count > 0) return ordered.Select(p => p.ActorNumber).ToList();
            }
            return grid.GetAllTiles().Where(t => t != null && t.IsOwned)
                       .Select(t => t.OwnerActorNumber).Distinct().OrderBy(a => a).ToList();
        }

        private static int PactBonus(int actor, IGridService grid, out int count)
        {
            count = 0;
            var draft = ServiceLocator.GetService<IDraftService>();
            var pacts = draft != null ? draft.GetPlayerParchments(actor) : null;
            if (pacts == null) return 0;

            int bonus = 0;
            foreach (var pact in pacts)
            {
                bonus += ParchmentEvaluator.Evaluate(pact, actor, grid);
                count++;
            }
            return bonus;
        }

        private void ShowPlayer(int actor)
        {
            string name = $"Player {actor}";
            Sprite portrait = null;
            if (ServiceLocator.TryGetService(out IPlayerService players) && players != null)
            {
                var player = players.GetPlayer(actor);
                if (player != null)
                {
                    name = player.Nickname;
                    if (_palette != null && !string.IsNullOrEmpty(player.ImpColor))
                        portrait = _palette.GetPortrait(player.ImpColor);
                }
            }
            _name.text = name;
            _portrait.sprite = portrait;
            _portrait.enabled = portrait != null;
        }

        /// <summary>The middle line: either a domain's sum in icons, or a plain sentence.</summary>
        private void SetLine(Fief domain, string sentence)
        {
            for (int i = _lineRow.childCount - 1; i >= 0; i--)
                Destroy(_lineRow.GetChild(i).gameObject);

            _line.text = sentence ?? string.Empty;
            if (domain == null) return;

            var icons = UIIconSet.Instance;
            if (icons == null)
            {
                _line.text = $"{domain.Tiles.Count} tiles: {domain.Strength} x {domain.Wealth} = {domain.Score}";
                return;
            }

            IconRow.Icon(_lineRow, icons.tile);
            IconRow.Number(_lineRow, domain.Tiles.Count.ToString(), IconRow.Bright);
            IconRow.Word(_lineRow, " ");
            IconRow.Icon(_lineRow, icons.strength);
            IconRow.Number(_lineRow, domain.Strength.ToString(), IconRow.Bright);
            IconRow.Number(_lineRow, "x", IconRow.Soft, 16f);
            IconRow.Icon(_lineRow, icons.wealth);
            IconRow.Number(_lineRow, domain.Wealth.ToString(), IconRow.Bright);
            IconRow.Number(_lineRow, "=", IconRow.Soft, 16f);
            IconRow.Icon(_lineRow, icons.infamy);
            IconRow.Number(_lineRow, domain.Score.ToString(), domain.Score > 0 ? IconRow.Accent : IconRow.Soft);
        }

        private void SetTotal(int value) => _total.text = value >= 0 ? $"+{value}" : $"−{-value}";

        /// <summary>Holds for <paramref name="seconds"/>, counting the total up over the first part of it.</summary>
        private IEnumerator CountTotal(int from, int to, float seconds)
        {
            float count = Mathf.Min(0.5f, seconds * 0.6f);
            int shown = from;
            for (float t = 0f; t < count; t += Time.deltaTime)
            {
                int value = Mathf.RoundToInt(Mathf.Lerp(from, to, t / count));
                if (value != shown)
                {
                    // Each new number ticks, a little higher as the total climbs.
                    Audio.Sfx.Play("score_tick", 1f + Mathf.Min(0.6f, value * 0.02f));
                    shown = value;
                }
                SetTotal(value);
                yield return null;
            }
            SetTotal(to);
            if (seconds > count) yield return new WaitForSeconds(seconds - count);
        }

        // ==========================================
        // SKIP VOTE
        // ==========================================

        private void VoteSkip()
        {
            if (_votedSkip) return;
            _votedSkip = true;

            if (_network != null && _network.IsConnected)
                _network.SendToAll(NetworkEventCodes.ScoringSkipVote, _network.LocalPlayerId);
            else
                RegisterVote(_network != null ? _network.LocalPlayerId : 0);   // offline: the only voter
        }

        private void OnNetworkEvent(byte code, object data, int senderActorId)
        {
            if (code == NetworkEventCodes.ScoringSkipVote) RegisterVote(senderActorId);
        }

        private void RegisterVote(int actor)
        {
            if (_routine == null) return;   // a late vote for a reveal that is already over

            _skipVotes.Add(actor);
            UpdateSkipLabel();
            if (_skipVotes.Count >= VoterCount()) SkipAgreed = true;
        }

        private int VoterCount()
        {
            var ids = _network != null ? _network.GetPlayerIds() : null;
            return ids != null && ids.Count > 0 ? ids.Count : 1;
        }

        private void UpdateSkipLabel()
        {
            if (_skipLabel == null) return;
            int needed = VoterCount();
            _skipLabel.text = needed <= 1 ? "Skip" : $"Skip {_skipVotes.Count}/{needed}";
        }
    }
}
