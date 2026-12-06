using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using _Project.Scripts.Utility;
using Config;
using Core.Events;
using Players;

/// <summary>
/// Right sidebar panel that shows details about a selected tile.
/// Listens for tile clicks (TileHighlightedEvent) and displays:
///   terrain type, coordinate, owner name, city strength, resource type.
///
/// Hierarchy expected:
///   TileInfoPanel
///   ├── HeaderText           ("Territory Info")
///   ├── TilePreviewPanel
///   │   ├── TileImage        (Image — terrain sprite)
///   │   └── TileTypeName     (TMP_Text — "Mountain", "Wood", etc.)
///   ├── StatsContainer
///   │   ├── CoordRow         (label + value)
///   │   ├── OwnerRow         (label + value)
///   │   ├── ResourceRow      (label + value)
///   │   └── CityRow          (label + value)
///   └── EmptyStateText       ("Click a tile to inspect")
/// </summary>
public class TileInfoPanel : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Panel title. Switches between tile and card wording so the header never contradicts what's shown.")]
    [SerializeField] private TMP_Text headerText;
    [SerializeField] private GameObject contentPanel;
    [SerializeField] private GameObject emptyStatePanel;
    [SerializeField] private TMP_Text emptyStateText;

    [Header("Tile Preview")]
    [SerializeField] private Image tilePreviewImage;
    [SerializeField] private TMP_Text tileTypeName;

    [Header("Stat Values")]
    [SerializeField] private TMP_Text coordValue;
    [SerializeField] private TMP_Text ownerValue;
    [SerializeField] private TMP_Text resourceValue;
    [SerializeField] private TMP_Text cityValue;
    [SerializeField] private GameObject cityRow;
    [Tooltip("Container holding the tile stat rows. Hidden while inspecting a card, whose stats don't apply.")]
    [SerializeField] private GameObject statsContainer;

    [Header("Description")]
    [Tooltip("Free text under the stats: what a card does, or what claiming a tile means. This is where the rules explanation lives - cards in hand are too small for it.")]
    [SerializeField] private TMP_Text descriptionText;

    [Header("Configuration")]
    [SerializeField] private GameTheme theme;
    [SerializeField] private PlayerColorPalette colorPalette;

    private IEventBus _eventBus;
    private string _selectedCoord;

    private void Start()
    {
        if (ServiceLocator.TryGetService<IEventBus>(out _eventBus))
        {
            _eventBus.Subscribe<TileHighlightedEvent>(OnTileHighlighted);
            _eventBus.Subscribe<TileOwnerChangedEvent>(OnTileOwnerChanged);
            _eventBus.Subscribe<CityPlacedEvent>(OnCityPlaced);
            _eventBus.Subscribe<CardInspectedEvent>(OnCardInspected);
            _eventBus.Subscribe<GamePhaseChangedEvent>(OnPhaseChanged);
        }

        BuildTabs();
        ShowEmptyState();
    }

    // ---- Tabs: Card Info | History ----
    // Playtest 3: the log and the inspector swapped places on their own and the
    // log was hard to get back to. Now both are tabs; inspecting anything still
    // jumps to Card Info, and History is one tap away.
    private const int InfoTab = 0, HistoryTab = 1;
    private const float TabHeight = 38f;
    private UI.TabStrip _tabs;
    private bool _hasContent;

    private void BuildTabs()
    {
        if (contentPanel == null || emptyStatePanel == null) return;
        var content = (RectTransform)contentPanel.transform;
        var history = (RectTransform)emptyStatePanel.transform;

        _tabs = UI.TabStrip.Create((RectTransform)transform, "SidebarTabs", new[] { "Card Info", "History" }, OpenTab);
        var strip = _tabs.Rect;
        strip.anchorMin = new Vector2(0f, 1f);
        strip.anchorMax = new Vector2(1f, 1f);
        strip.pivot = new Vector2(0.5f, 1f);
        strip.offsetMin = new Vector2(content.offsetMin.x, content.offsetMax.y - TabHeight);
        strip.offsetMax = new Vector2(content.offsetMax.x, content.offsetMax.y);

        // Both views start under the strip.
        float push = TabHeight + 8f;
        content.offsetMax = new Vector2(content.offsetMax.x, content.offsetMax.y - push);
        history.offsetMax = new Vector2(history.offsetMax.x, history.offsetMax.y - push);
    }

    private void OpenTab(int tab)
    {
        if (tab == InfoTab && !_hasContent) ShowInfoPlaceholder();
        if (contentPanel != null) contentPanel.SetActive(tab == InfoTab);
        if (emptyStatePanel != null) emptyStatePanel.SetActive(tab == HistoryTab);
        _tabs?.Select(tab);
    }

    /// <summary>Card Info opened with nothing inspected yet: say how to fill it.</summary>
    private void ShowInfoPlaceholder()
    {
        if (headerText != null) headerText.text = "Card Info";
        if (statsContainer != null) statsContainer.SetActive(false);
        if (tileTypeName != null) tileTypeName.text = "";
        if (tilePreviewImage != null) tilePreviewImage.enabled = false;
        if (descriptionText != null)
        {
            descriptionText.text = "Hover a card or click a tile to see what it does.";
            descriptionText.gameObject.SetActive(true);
        }
    }

    private void OnDestroy()
    {
        if (_eventBus != null)
        {
            _eventBus.Unsubscribe<TileHighlightedEvent>(OnTileHighlighted);
            _eventBus.Unsubscribe<TileOwnerChangedEvent>(OnTileOwnerChanged);
            _eventBus.Unsubscribe<CityPlacedEvent>(OnCityPlaced);
            _eventBus.Unsubscribe<CardInspectedEvent>(OnCardInspected);
            _eventBus.Unsubscribe<GamePhaseChangedEvent>(OnPhaseChanged);
        }
    }

    private void OnTileHighlighted(TileHighlightedEvent evt)
    {
        if (evt.IsHighlighted)
        {
            ShowTileInfo(evt.Coordinate);
        }
    }

    private void OnTileOwnerChanged(TileOwnerChangedEvent evt)
    {
        if (evt.Coordinate == _selectedCoord)
            ShowTileInfo(_selectedCoord);
    }

    private void OnCityPlaced(CityPlacedEvent evt)
    {
        if (evt.Coordinate == _selectedCoord)
            ShowTileInfo(_selectedCoord);
    }

    /// <summary>
    /// Shows info for a specific tile coordinate.
    /// Can also be called externally (e.g. from a tile click handler).
    /// </summary>
    public void ShowTileInfo(string coord)
    {
        var gridService = ServiceLocator.GetService<IGridService>();
        if (gridService == null || string.IsNullOrEmpty(coord))
        {
            ShowEmptyState();
            return;
        }

        var tile = gridService.GetTileByCoord(coord);
        if (tile == null)
        {
            ShowEmptyState();
            return;
        }

        _selectedCoord = coord;
        ShowContent();

        // Coming back from a card inspection - restore the header and stat rows.
        if (headerText != null) headerText.text = "Territory Info";
        if (statsContainer != null) statsContainer.SetActive(true);

        if (descriptionText != null)
        {
            descriptionText.text = Scoring.BlightBoard.IsBlighted(tile)
                ? $"{GameLexicon.BlightName}ed: this tile produces no resource at this round's scoring. It recovers afterwards."
                : tile.IsOwned
                    ? "Tiles you own join up into Domains, which score Strength x Wealth at the end of each round."
                    : "Claiming this tile adds it to your Domain and scores at the end of the round.";
            descriptionText.gameObject.SetActive(true);
        }

        // Type name
        if (tileTypeName != null)
            tileTypeName.text = GetTileTypeName(tile.type);

        // Preview image — grab sprite from the tile's SpriteRenderer
        if (tilePreviewImage != null)
        {
            var sr = tile.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
            {
                tilePreviewImage.sprite = sr.sprite;
                tilePreviewImage.color = Color.white;
                tilePreviewImage.enabled = true;
            }
            else
            {
                tilePreviewImage.enabled = false;
            }
        }

        // Coordinate
        if (coordValue != null)
            coordValue.text = coord;

        // Owner
        if (ownerValue != null)
        {
            if (tile.IsOwned)
            {
                var playerService = ServiceLocator.GetService<IPlayerService>();
                var player = playerService?.GetPlayer(tile.OwnerActorNumber);
                ownerValue.text = player?.Nickname ?? $"Player {tile.OwnerActorNumber}";

                if (colorPalette != null && player != null && !string.IsNullOrEmpty(player.ImpColor))
                    ownerValue.color = colorPalette.GetPrimaryColor(player.ImpColor);
                else if (theme != null)
                    ownerValue.color = theme.textPrimary;
            }
            else
            {
                ownerValue.text = "Unclaimed";
                if (theme != null) ownerValue.color = theme.textSecondary;
            }
        }

        // Resource (base terrain resource via the lexicon; None for barren terrain)
        if (resourceValue != null)
        {
            var baseRes = tile.BaseResource;
            resourceValue.text = baseRes != Cards.ResourceType.None
                ? GameLexicon.Resource(baseRes)
                : "None";
        }

        // Building (city / farm / market)
        if (cityRow != null)
        {
            bool hasBuilding = tile.HasBuilding;
            cityRow.SetActive(hasBuilding);

            if (hasBuilding && cityValue != null)
            {
                cityValue.text = tile.Building switch
                {
                    BuildingKind.City => $"{GameLexicon.CityName} (Str {(int)tile.BuildingStrength})",
                    BuildingKind.Market => $"{GameLexicon.AltarName} (any): {AnyAltarFills(tile)}",
                    BuildingKind.SpecialFarm => $"Refinery ({GameLexicon.Resource(tile.AddedResource)})",
                    BuildingKind.CommonFarm => $"{GameLexicon.AltarName} ({GameLexicon.Resource(tile.AddedResource)})",
                    BuildingKind.Camp => $"{GameLexicon.CampName} (provisional)",
                    _ => "—"
                };
            }
        }
    }

    private void OnCardInspected(CardInspectedEvent evt) => ShowCardInfo(evt.Card, evt.Art);

    /// <summary>
    /// A card's rules are only meaningful for the hand it came from. Without this the
    /// last card hovered during the draft stayed in the panel right through
    /// Construction, confidently describing something the player no longer holds -
    /// worse than showing nothing.
    /// </summary>
    private void OnPhaseChanged(GamePhaseChangedEvent evt) => ClearSelection();

    /// <summary>
    /// Shows a hand card's name, art and full rules. Tile stat rows are hidden -
    /// owner/resource/building don't apply to a card in hand.
    /// </summary>
    private float _titleSize;   // the title's designed font size, before auto-fit

    public void ShowCardInfo(Cards.CardData card, Sprite art)
    {
        if (card == null) return;

        _selectedCoord = null;
        ShowContent();

        if (headerText != null) headerText.text = "Card Info";
        if (statsContainer != null) statsContainer.SetActive(false);
        if (cityRow != null) cityRow.SetActive(false);

        if (tileTypeName != null)
        {
            // Pact titles run long ("Pact: +1 per tile, biggest Domain"): shrink to
            // fit on one line rather than cut off, never above the designed size.
            if (_titleSize <= 0f) _titleSize = tileTypeName.fontSize;
            tileTypeName.enableAutoSizing = true;
            tileTypeName.fontSizeMax = _titleSize;
            tileTypeName.fontSizeMin = Mathf.Min(14f, _titleSize);
            tileTypeName.text = GameLexicon.CardName(card);
        }

        if (tilePreviewImage != null)
        {
            tilePreviewImage.sprite = art;
            tilePreviewImage.color = Color.white;
            tilePreviewImage.preserveAspect = true;
            tilePreviewImage.enabled = art != null;
        }

        if (descriptionText != null)
        {
            string text = GameLexicon.CardDescription(card);

            // Territory cards also say what claiming the tile would do for you now.
            if (card.IsTerritory)
            {
                var network = ServiceLocator.GetService<INetworkService>();
                var grid = ServiceLocator.GetService<IGridService>();
                var preview = network != null ? Scoring.ClaimPreview.For(network.LocalPlayerId, card.Coordinate, grid) : null;
                if (preview != null) text += "\n\n" + preview.Describe();
            }

            // Pacts say what they are worth on the board as it stands.
            if (card.IsParchment)
            {
                var network = ServiceLocator.GetService<INetworkService>();
                var grid = ServiceLocator.GetService<IGridService>();
                string progress = network != null ? Scoring.ParchmentEvaluator.Progress(card, network.LocalPlayerId, grid) : null;
                if (!string.IsNullOrEmpty(progress)) text += "\n\n" + progress;
            }

            descriptionText.text = text;
            descriptionText.gameObject.SetActive(true);
        }
    }

    public void ClearSelection()
    {
        _selectedCoord = null;
        ShowEmptyState();
    }

    private void ShowEmptyState()
    {
        _hasContent = false;
        if (emptyStateText != null) emptyStateText.text = "Click a tile or hover a card to inspect";
        OpenTab(HistoryTab);
    }

    private void ShowContent()
    {
        _hasContent = true;
        OpenTab(InfoTab);
    }

    /// <summary>
    /// What an any-resource Altar fills right now, the same way scoring decides:
    /// its domain's missing common resources, in order, shared among the domain's
    /// any-Altars.
    /// </summary>
    private static string AnyAltarFills(TileData tile)
    {
        var grid = ServiceLocator.GetService<IGridService>();
        if (grid == null || !tile.IsOwned) return "-";
        var domain = Scoring.FiefCalculator.CalculateFiefs(tile.OwnerActorNumber, grid)
                                           .FirstOrDefault(f => f.Tiles.Contains(tile));
        if (domain == null) return "-";
        var have = new System.Collections.Generic.HashSet<Cards.ResourceType>();
        foreach (var t in domain.Tiles)
        {
            if (Scoring.BlightBoard.IsBlighted(t)) continue;
            if (t.BaseResource != Cards.ResourceType.None) have.Add(t.BaseResource);
            if (!t.ProducesWildcard && t.AddedResource != Cards.ResourceType.None) have.Add(t.AddedResource);
        }
        var missing = Cards.ResourceTypes.Commons.Where(c => !have.Contains(c)).ToList();
        var altars = domain.Tiles.Where(t => t.ProducesWildcard && !Scoring.BlightBoard.IsBlighted(t))
                                 .OrderBy(t => t.coord, System.StringComparer.Ordinal).ToList();
        int i = altars.IndexOf(tile);
        return i >= 0 && i < missing.Count ? GameLexicon.Resource(missing[i]) : "nothing (domain is full)";
    }

    private static string GetTileTypeName(TileData.TileType type)
    {
        return GameLexicon.Terrain(type);
    }
}
