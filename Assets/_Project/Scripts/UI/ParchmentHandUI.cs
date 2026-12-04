using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using _Project.Scripts.Utility;
using Cards;
using Core.Events;
using Draft.Services;

namespace UI
{
    /// <summary>
    /// Shows the local player's secret parchment hand ("pacts") as icon rows:
    /// what the pact counts, then what each one is worth. Identical pacts collapse
    /// into one row with a multiplier, and the panel grows with the list.
    /// Refreshes whenever picks are submitted or the phase changes.
    /// </summary>
    public class ParchmentHandUI : MonoBehaviour
    {
        [Header("UI References")]
        [Tooltip("Shown only while the player holds no pacts.")]
        [SerializeField] private TMP_Text listText;
        [Tooltip("Vertical layout the pact rows are added to.")]
        [SerializeField] private Transform rowContainer;

        [Header("Layout")]
        [Tooltip("Panel height with no rows; each row adds its own height on top.")]
        [SerializeField] private float baseHeight = 56f;
        [SerializeField] private float minHeight = 96f;
        [SerializeField] private float rowSpacing = 4f;

        private readonly List<GameObject> _rows = new();

        private IEventBus _eventBus;

        private void Start()
        {
            if (ServiceLocator.TryGetService(out _eventBus))
            {
                _eventBus.Subscribe<LocalPicksSubmittedEvent>(OnPicksSubmitted);
                _eventBus.Subscribe<GamePhaseChangedEvent>(OnPhaseChanged);
                _eventBus.Subscribe<CardsGrantedEvent>(OnCardsGranted);
            }
            Refresh();
        }

        private void OnDestroy()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<LocalPicksSubmittedEvent>(OnPicksSubmitted);
                _eventBus.Unsubscribe<GamePhaseChangedEvent>(OnPhaseChanged);
                _eventBus.Unsubscribe<CardsGrantedEvent>(OnCardsGranted);
            }
        }

        private void OnPicksSubmitted(LocalPicksSubmittedEvent _) => Refresh();
        private void OnPhaseChanged(GamePhaseChangedEvent _) => Refresh();
        private void OnCardsGranted(CardsGrantedEvent _) => Refresh();

        private void Refresh()
        {
            var draft = ServiceLocator.GetService<IDraftService>();
            var network = ServiceLocator.GetService<INetworkService>();
            if (draft == null || network == null) return;

            var pacts = draft.GetPlayerParchments(network.LocalPlayerId);

            foreach (var row in _rows)
                if (row != null) Destroy(row);
            _rows.Clear();

            if (listText != null)
            {
                listText.text = "none yet";
                listText.gameObject.SetActive(pacts.Count == 0);
            }

            // Old scenes without a row container keep the text list.
            if (rowContainer == null)
            {
                if (listText != null && pacts.Count > 0)
                {
                    listText.gameObject.SetActive(true);
                    listText.text = string.Join("\n", pacts.Select(p => "• " + Describe(p)));
                }
                return;
            }

            var groups = pacts.GroupBy(p => (p.Rule, p.Amount, p.Resource))
                              .OrderBy(g => g.Key.Rule)
                              .ThenByDescending(g => g.Key.Amount)
                              .ToList();
            foreach (var group in groups)
                _rows.Add(BuildRow(group.First(), group.Count()));

            if (TryGetComponent<LayoutElement>(out var element))
            {
                float height = baseHeight + groups.Count * (IconRow.Height + rowSpacing);
                // Preferred, not minimum: when the sidebar is short of room the panel
                // is given less than this and its rows scroll.
                element.minHeight = minHeight;
                element.preferredHeight = Mathf.Max(minHeight, height);
            }
        }

        /// <summary>
        /// "[what it counts] +N [infamy] each". The leading icon is the thing the
        /// player should go and collect, so it is the first thing the eye lands on.
        /// </summary>
        /// <summary>The local player's tiles a pact is scoring right now.</summary>
        public static IEnumerable<TileData> TilesCounted(CardData pact)
        {
            var grid = ServiceLocator.GetService<IGridService>();
            var network = ServiceLocator.GetService<INetworkService>();
            if (grid == null || network == null) return Enumerable.Empty<TileData>();
            return Scoring.ParchmentEvaluator.CountedTiles(pact, network.LocalPlayerId, grid);
        }

        private GameObject BuildRow(CardData pact, int copies)
        {
            var row = IconRow.Create(rowContainer);

            // Hover or tap lights up what the pact counts. Treasures count nothing.
            if (pact.Rule != ParchmentRule.Treasure)
            {
                var card = pact;
                FocusRow.Attach(row, $"pact:{pact.Serialize()}", () => TilesCounted(card));
            }

            if (copies > 1)
                IconRow.Number(row, $"{copies}x", IconRow.Soft, 18f);

            if (UIIconSet.Instance == null)
            {
                IconRow.Word(row, Describe(pact));
                return row.gameObject;
            }

            // [seal] Name   +3 / [icon]   - the same seal and formula as the card.
            if (pact.Rule == ParchmentRule.Treasure)
            {
                IconRow.Icon(row, UIIconSet.Instance.Treasure(pact.Amount));
                IconRow.Number(row, $"+{pact.Amount}", IconRow.Bright);
                IconRow.Word(row, GameLexicon.TreasureName(pact.Amount));
                return row.gameObject;
            }
            IconRow.Icon(row, PactArt.Seal(pact), 30f);
            IconRow.Number(row, PactInfo.Name(pact), IconRow.Accent, 17f);
            foreach (var (text, icon) in CardFormula.Parts(pact))
            {
                if (icon != null) IconRow.Icon(row, icon, 22f);
                else IconRow.Number(row, text, IconRow.Bright, text == "/" ? 14f : 18f);
            }
            return row.gameObject;
        }

        private static string Describe(CardData p) => p.Rule == ParchmentRule.Treasure
            ? $"{GameLexicon.TreasureName(p.Amount)}: +{p.Amount}"
            : $"{PactInfo.Name(p)}: {PactInfo.Rule(p)}";
    }
}
