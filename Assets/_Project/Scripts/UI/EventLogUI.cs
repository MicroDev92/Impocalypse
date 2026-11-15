using System.Collections.Generic;
using Config;
using Core;
using Core.Events;
using Players;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using _Project.Scripts.Utility;

namespace UI
{
    /// <summary>
    /// "What just happened" - a short log of public board events, shown in the
    /// right sidebar while nothing is being inspected.
    ///
    /// That panel used to be one line of hint text for most of the game. The log
    /// fills the same space with the thing players otherwise have to work out by
    /// staring at the board: who claimed what, who built what. It only reports
    /// what every player can already see - never picks, hands or pacts.
    ///
    /// Lives on the sidebar's empty-state object, so it is visible exactly when
    /// the tile / card info is not. It keeps recording while hidden.
    /// </summary>
    public class EventLogUI : MonoBehaviour
    {
        [Tooltip("Newest entries at the top; older ones beyond this are dropped.")]
        [SerializeField] private int maxRows = 9;
        [Tooltip("Longest list of tiles one 'claimed' line collects before a new line starts.")]
        [SerializeField] private int maxCoordsPerRow = 4;

        private const float Top = 54f;      // room for the header
        private const float Bottom = 64f;   // room for the hint text underneath

        private RectTransform _list;
        private IEventBus _bus;
        private PlayerColorPalette _palette;
        private readonly List<GameObject> _rows = new();

        // The newest line, if it is a "claimed" line that can still take more tiles.
        private int _claimActor = -1;
        private TMP_Text _claimText;
        private int _claimCount;

        private void Start()
        {
            _palette = Resources.Load<PlayerColorPalette>("PlayerColorPalette");
            Build();
            Subscribe();
        }

        private void OnEnable() => Subscribe();

        private void OnDestroy()
        {
            if (_bus == null) return;
            _bus.Unsubscribe<ImpSpawnedEvent>(OnImpSpawned);
            _bus.Unsubscribe<CityPlacedEvent>(OnBuildingPlaced);
            _bus.Unsubscribe<RoundStartedEvent>(OnRoundStarted);
            _bus.Unsubscribe<GamePhaseChangedEvent>(OnPhaseChanged);
        }

        private void Subscribe()
        {
            if (_bus != null || _list == null) return;
            if (!ServiceLocator.TryGetService(out _bus) || _bus == null) return;

            _bus.Subscribe<ImpSpawnedEvent>(OnImpSpawned);
            _bus.Subscribe<CityPlacedEvent>(OnBuildingPlaced);
            _bus.Subscribe<RoundStartedEvent>(OnRoundStarted);
            _bus.Subscribe<GamePhaseChangedEvent>(OnPhaseChanged);
        }

        private void Build()
        {
            var icons = UIIconSet.Instance;

            var headerGo = new GameObject("LogHeader", typeof(RectTransform), typeof(TextMeshProUGUI));
            var header = (RectTransform)headerGo.transform;
            header.SetParent(transform, false);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.offsetMin = new Vector2(24f, -Top);
            header.offsetMax = new Vector2(-24f, -16f);
            var headerText = headerGo.GetComponent<TextMeshProUGUI>();
            if (icons != null && icons.displayFont != null) headerText.font = icons.displayFont;
            headerText.text = "Latest";
            headerText.fontSize = 22f;
            headerText.color = IconRow.Accent;
            headerText.alignment = TextAlignmentOptions.MidlineLeft;
            headerText.raycastTarget = false;

            var listGo = new GameObject("LogRows", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(RectMask2D));
            _list = (RectTransform)listGo.transform;
            _list.SetParent(transform, false);
            _list.anchorMin = Vector2.zero;
            _list.anchorMax = Vector2.one;
            _list.offsetMin = new Vector2(24f, Bottom);
            _list.offsetMax = new Vector2(-24f, -Top - 4f);
            var layout = listGo.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.spacing = 4f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
        }

        // ==========================================
        // EVENTS
        // ==========================================

        private void OnImpSpawned(ImpSpawnedEvent evt)
        {
            // Several claims by one player in a row share a line: "claimed C4, D5".
            if (_claimText != null && _claimActor == evt.OwnerActorNumber && _claimCount < maxCoordsPerRow)
            {
                _claimText.text += ", " + evt.Coordinate;
                _claimCount++;
                return;
            }

            var row = AddRow(evt.OwnerActorNumber);
            IconRow.Word(row, "claimed");
            _claimText = IconRow.Number(row, evt.Coordinate, IconRow.Bright, 18f);
            _claimActor = evt.OwnerActorNumber;
            _claimCount = 1;
        }

        private void OnBuildingPlaced(CityPlacedEvent evt)
        {
            var row = AddRow(evt.ActorNumber);
            IconRow.Word(row, "built");
            IconRow.Number(row, DescribeBuilding(evt), IconRow.Bright, 18f);
            IconRow.Word(row, "at");
            IconRow.Number(row, evt.Coordinate, IconRow.Bright, 18f);
            _claimText = null;
        }

        private void OnRoundStarted(RoundStartedEvent evt) => AddDivider($"Round {evt.RoundNumber}");

        private void OnPhaseChanged(GamePhaseChangedEvent evt)
        {
            if (evt.NewPhase == GamePhase.Build) AddDivider("Build phase");
        }

        private static string DescribeBuilding(CityPlacedEvent evt)
        {
            var grid = ServiceLocator.GetService<IGridService>();
            var tile = grid != null ? grid.GetTileByCoord(evt.Coordinate) : null;
            if (tile == null) return "a building";

            switch (tile.Building)
            {
                case BuildingKind.City: return evt.Strength > 0 ? $"Citadel {evt.Strength}" : "a Citadel";
                case BuildingKind.CommonFarm:
                case BuildingKind.SpecialFarm: return "a Farm";
                case BuildingKind.Market: return "a Bazaar";
                case BuildingKind.Camp: return "a Warcamp";
                default: return tile.HasSkyLink ? "a Hellgate" : "a building";
            }
        }

        // ==========================================
        // ROWS
        // ==========================================

        /// <summary>A new line at the top, starting with the acting player's portrait.</summary>
        private RectTransform AddRow(int actorNumber)
        {
            var row = IconRow.Create(_list, 30f, 6f);
            row.SetAsFirstSibling();
            Track(row.gameObject);

            Sprite portrait = null;
            string name = null;
            if (ServiceLocator.TryGetService(out IPlayerService players) && players != null)
            {
                var player = players.GetPlayer(actorNumber);
                if (player != null)
                {
                    name = player.Nickname;
                    if (_palette != null && !string.IsNullOrEmpty(player.ImpColor))
                        portrait = _palette.GetPortrait(player.ImpColor);
                }
            }

            // The portrait says who; the name is only a fallback when there is no art.
            if (portrait != null) IconRow.Icon(row, portrait, 28f);
            else IconRow.Number(row, string.IsNullOrEmpty(name) ? $"P{actorNumber}" : name, IconRow.Soft, 16f);
            return row;
        }

        private void AddDivider(string label)
        {
            var row = IconRow.Create(_list, 26f, 6f);
            row.SetAsFirstSibling();
            Track(row.gameObject);
            IconRow.Number(row, label, IconRow.Accent, 16f);
            _claimText = null;
        }

        private void Track(GameObject row)
        {
            _rows.Insert(0, row);
            while (_rows.Count > maxRows)
            {
                var last = _rows[_rows.Count - 1];
                _rows.RemoveAt(_rows.Count - 1);
                if (last != null) Destroy(last);
            }
        }
    }
}
