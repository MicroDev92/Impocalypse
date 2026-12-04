using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using _Project.Scripts.Utility;
using Cards;
using Core.Events;

namespace Construction
{
    /// <summary>
    /// UI handler for the construction phase.
    /// Shows city cards at screen bottom, highlights valid tiles, handles placement.
    /// All layout is configured in the Editor — this script only instantiates
    /// CityCardButton prefabs and manages interaction logic.
    /// </summary>
    public class ConstructionUIHandler : MonoBehaviour
    {
        [Tooltip("Smallest the building row may shrink to when the stock is large. Below this buttons stay this size and the row may overflow.")]
        [Range(0.3f, 1f)]
        [SerializeField] private float minButtonScale = 0.55f;

        [Header("Card Art")]
        [Tooltip("Same art the draft hand uses, so a building looks identical in hand and while constructing.")]
        [SerializeField] private CardArtSet cardArt = new CardArtSet();

        /// <summary>The building art, shared with the sidebar's buildings list.</summary>
        public CardArtSet CardArt => cardArt;

        [Header("UI References")]
        [SerializeField] private Transform cityCardContainer;
        [SerializeField] private GameObject cityCardButtonPrefab;
        [SerializeField] private Button doneButton;
        [SerializeField] private TextMeshProUGUI instructionText;
        [Tooltip("Build Phase block in the right sidebar that holds the instruction text. The text used to float over the board, where it hid tiles and swallowed clicks (playtest finding). It is no longer a child of this object, so it is shown and hidden explicitly.")]
        [SerializeField] private GameObject guidancePanel;

        private IConstructionService _constructionService;
        private IGridService _gridService;
        private INetworkService _networkService;
        private IEventBus _eventBus;

        private CardData _selectedCityCard;
        private string _pendingSkyCoord; // first endpoint of a sky tower (two-click placement)
        private List<TileData> _blightBlock; // the previewed block (Blight: tap to preview, tap it again to cast)
        private TileData _blightAnchor;
        public const string BlightFocusKey = "blight-preview";
        private readonly List<GameObject> _cityCardButtons = new();
        private readonly List<TileData> _highlightedTiles = new();
        private bool _isActive;

        private void Awake()
        {
            ServiceLocator.RegisterService<ConstructionUIHandler>(this);
        }

        private void Start()
        {
            ServiceLocator.TryGetService(out _constructionService);
            ServiceLocator.TryGetService(out _gridService);
            ServiceLocator.TryGetService(out _networkService);
            ServiceLocator.TryGetService(out _eventBus);

            if (doneButton != null)
            {
                doneButton.onClick.AddListener(OnDoneClicked);
            }

            Hide();
        }

        private void OnDestroy()
        {
            ClearHighlights();
            ServiceLocator.UnregisterService<ConstructionUIHandler>();
        }

        public void Show(IReadOnlyList<CardData> cityCards)
        {
            Debug.Log($"[ConstructionUI] Showing with {cityCards?.Count ?? 0} cards");
            _isActive = true;
            _selectedCityCard = null;
            SetChildrenActive(true);
            if (guidancePanel != null) guidancePanel.SetActive(true);

            ClearCityCardButtons();
            ClearHighlights();

            if (cityCards == null || cityCards.Count == 0)
            {
                Debug.LogWarning("[ConstructionUI] No city cards provided to Show()");
                if (instructionText != null)
                    instructionText.text = "Nothing to build. Click Done.";
                if (doneButton != null)
                {
                    doneButton.gameObject.SetActive(true);
                    doneButton.interactable = true;
                }
                return;
            }

            if (instructionText != null)
                instructionText.text = $"Pick a building, then tap a highlighted tile. {KeepNote()}";

            BuildButtons(cityCards);

            if (doneButton != null)
            {
                doneButton.gameObject.SetActive(true);
                doneButton.interactable = true;
            }
        }

        public void Hide()
        {
            _isActive = false;
            _selectedCityCard = null;
            _pendingSkyCoord = null;
            ClearBlightPreview();
            ClearCityCardButtons();
            ClearHighlights();
            SetChildrenActive(false);
            if (guidancePanel != null) guidancePanel.SetActive(false);
        }

        private void SetChildrenActive(bool active)
        {
            foreach (Transform child in transform)
            {
                child.gameObject.SetActive(active);
            }
        }

        /// <summary>
        /// Creates one button per DISTINCT card, stacking duplicates with a ×N count and
        /// sorting by category (Cities, Farms, Markets, Camps, Sky Towers). Bounded distinct
        /// types mean the row can never overflow.
        /// </summary>
        private void BuildButtons(IReadOnlyList<CardData> cards)
        {
            ClearCityCardButtons();
            if (cards == null) return;

            var groups = cards
                .GroupBy(StackKey)
                .OrderBy(g => SortIndex(g.First()))
                .ThenBy(g => (int)g.First().Strength)
                .ThenBy(g => g.First().Amount);

            foreach (var group in groups)
                CreateCityCardButton(group.First(), group.Count());

            // Measure only once every button exists, and only after Unity has laid
            // them out - reading rect sizes before the rebuild returns stale values.
            if (cityCardContainer is RectTransform containerRect)
                LayoutRebuilder.ForceRebuildLayoutImmediate(containerRect);
            FitButtonsToContainer();
        }

        /// <summary>Gameplay identity ignoring unique ids - identical cards share a stack.</summary>
        private static string StackKey(CardData c)
        {
            if (c.IsCity) return $"C{(int)c.Strength}";
            if (c.IsCamp) return $"K{c.Amount}";      // priorities are distinct on purpose
            if (c.IsSkyTower) return "S";
            if (c.IsBlight) return "B";
            if (c.IsFarm)
            {
                return c.Farm switch
                {
                    FarmKind.Market => "FM",
                    FarmKind.Special => $"FS{(int)c.Resource}:{(int)c.AllowedTerrain}",
                    _ => $"FC{(int)c.Resource}"
                };
            }
            return c.Serialize();
        }

        private static int SortIndex(CardData c)
        {
            if (c.IsCity) return 0;
            if (c.IsFarm)
                return c.Farm switch { FarmKind.Common => 1, FarmKind.Special => 2, _ => 3 };
            if (c.IsCamp) return 4;
            if (c.IsSkyTower) return 5;
            if (c.IsBlight) return 6;
            return 7;
        }

        private void CreateCityCardButton(CardData card, int stackCount = 1)
        {
            if (cityCardContainer == null || cityCardButtonPrefab == null)
            {
                Debug.LogWarning("[ConstructionUI] Missing cityCardContainer or cityCardButtonPrefab reference");
                return;
            }

            var buttonObj = Instantiate(cityCardButtonPrefab, cityCardContainer);
            
            // If it's a 'Card' prefab, it might have a Card script that wipes listeners in Awake.
            // We'll get the button and add our listener, ensuring it's not the first thing in Awake.
            var btn = buttonObj.GetComponent<Button>();
            if (btn != null)
            {
                // Delay slightly or just clear then add to be sure we are the ones in control
                var capturedCard = card;
                var capturedObj = buttonObj;
                btn.onClick.RemoveAllListeners(); 
                btn.onClick.AddListener(() => OnCityCardSelected(capturedCard, capturedObj));
            }

            var label = buttonObj.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null)
            {
                label.text = stackCount > 1
                    ? BuildingFaceLabel(card) + "\n×" + stackCount
                    : BuildingFaceLabel(card);
                // Altars and Refineries show "+ [icon]" like in the hand.
                CardFormula.Apply(label, card, stackCount > 1 ? "×" + stackCount : null);
            }
            
            // If it has a Card script, disable it so it doesn't fight our UI logic
            var cardScript = buttonObj.GetComponent<Card>();
            if (cardScript != null) cardScript.enabled = false;

            // ...but the disabled Card script also means nothing fills its thumbnail,
            // so set the art here from the shared set. Buildings look the same while
            // constructing as they did in hand.
            ApplyButtonArt(buttonObj, card);

            _cityCardButtons.Add(buttonObj);
        }

        /// <summary>
        /// Shrinks the whole button row so a large building stock stays on screen,
        /// the same auto-fit rule the draft hand uses. A player who drafted ten
        /// buildings could otherwise push the last ones off the edge - and a
        /// building you cannot click is a building you cannot place.
        /// </summary>
        private void FitButtonsToContainer()
        {
            if (cityCardContainer is not RectTransform containerRect) return;

            int count = _cityCardButtons.Count;
            if (count == 0)
            {
                containerRect.localScale = Vector3.one;
                return;
            }

            float available = containerRect.rect.width;
            if (available <= 1f) return; // layout not built yet

            float buttonWidth = 150f;
            var firstRect = _cityCardButtons[0].GetComponent<RectTransform>();
            if (firstRect != null && firstRect.rect.width > 1f) buttonWidth = firstRect.rect.width;

            float spacing = 8f;
            if (cityCardContainer.TryGetComponent<HorizontalLayoutGroup>(out var hlg))
            {
                spacing = hlg.spacing + hlg.padding.left + hlg.padding.right;

                // Centre the row like the draft hand does, rather than letting it
                // pile up against one edge as the buttons shrink.
                hlg.childAlignment = TextAnchor.MiddleCenter;
            }

            float needed = count * buttonWidth + (count - 1) * spacing;
            float scale = needed > available ? available / needed : 1f;
            scale = Mathf.Clamp(scale, minButtonScale, 1f);

            // Scaling collapses toward the pivot, so a non-centred pivot would drag
            // the row sideways as it shrinks. Force a centred pivot without moving
            // the rect: shifting the pivot needs an equal compensating shift.
            if (!Mathf.Approximately(containerRect.pivot.x, 0.5f))
            {
                float deltaPivot = 0.5f - containerRect.pivot.x;
                containerRect.pivot = new Vector2(0.5f, containerRect.pivot.y);
                containerRect.anchoredPosition += new Vector2(deltaPivot * containerRect.rect.width, 0f);
            }

            containerRect.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>
        /// Fills the button's "Thumbnail" image with the building's art. Falls back
        /// to hiding it when the art is missing, so a button never shows a white box.
        /// </summary>
        private void ApplyButtonArt(GameObject buttonObj, CardData card)
        {
            // Find by name rather than by path: Card.prefab nests the thumbnail
            // under its Content safe-area object, and a direct-child Find silently
            // returns null there, leaving an Image with no sprite drawing a white box.
            Transform thumbTransform = FindDeep(buttonObj.transform, "Thumbnail");
            if (thumbTransform == null) return;

            var thumb = thumbTransform.GetComponent<Image>();
            if (thumb == null) return;

            var art = cardArt.SpriteFor(card);
            thumb.sprite = art;
            thumb.preserveAspect = true;
            // Deactivate, not disable: Content's layout group still reserves space for
            // a disabled Image, which would leave the label squashed into half a card.
            thumb.gameObject.SetActive(art != null);
        }

        private void OnCityCardSelected(CardData card, GameObject buttonObj)
        {
            // A second click on the selected card puts it back (playtest: there
            // was no way to un-pick a building once chosen).
            if (_selectedCityCard != null && ReferenceEquals(_selectedCityCard, card))
            {
                DeselectBuilding();
                return;
            }

            _selectedCityCard = card;

            // Like hovering a card in hand: the right sidebar explains it.
            if (ServiceLocator.TryGetService<IEventBus>(out var bus))
            {
                var thumb = FindDeep(buttonObj.transform, "Thumbnail");
                var art = thumb != null ? thumb.GetComponent<Image>()?.sprite : null;
                bus.Publish(new CardInspectedEvent(card, art));
            }
            _pendingSkyCoord = null;
            ClearBlightPreview();

            // Reset all button colors
            foreach (var btn in _cityCardButtons)
            {
                var img = btn.GetComponent<Image>();
                // White = the frame art as drawn. The old bluish tint was left over
                // from the stock Unity button sprite and washed the card out.
                if (img != null) img.color = Color.white;
            }

            // Highlight selected
            var selectedImg = buttonObj.GetComponent<Image>();
            if (selectedImg != null) selectedImg.color = new Color(1f, 0.82f, 0.55f, 1f);

            if (instructionText != null)
                instructionText.text = card.IsBlight
                    ? "Blight: tap a tile to see the 2x2 block it would hit and what it costs. Tap the block again to cast it."
                    : $"Selected {BuildingLabel(card)}. Click a highlighted tile to place.";

            HighlightValidTiles(card);
        }

        /// <summary>Un-picks the selected building: no highlights, no half-placed gate or blight preview.</summary>
        private void DeselectBuilding()
        {
            _selectedCityCard = null;
            _pendingSkyCoord = null;
            ClearBlightPreview();
            ClearHighlights();
            foreach (var btn in _cityCardButtons)
            {
                var img = btn != null ? btn.GetComponent<Image>() : null;
                if (img != null) img.color = Color.white;
            }
            if (instructionText != null)
                instructionText.text = $"Pick a building, then tap a highlighted tile. {KeepNote()}";
            Audio.Sfx.Play("unpick");
        }

        private void HighlightValidTiles(CardData card)
        {
            ClearHighlights();

            int localPlayer = _networkService?.LocalPlayerId ?? -1;
            if (localPlayer < 0) return;

            // Nearly every tile can take a Blight, so lighting them all says nothing.
            // The preview lights the block instead (PreviewBlight).
            if (card.IsBlight) return;

            // Camps target EMPTY tiles; everything else targets your own tiles.
            IEnumerable<TileData> candidates;
            if (card.IsCamp || card.IsBlight)
            {
                var coords = _gridService?.GetAllPlayableCoords();
                if (coords == null) return;
                candidates = coords.Select(c => _gridService.GetTileByCoord(c)).Where(t => t != null);
            }
            else
            {
                var owned = _gridService?.GetOwnedTiles(localPlayer);
                if (owned == null) return;
                candidates = owned;
            }

            foreach (var tile in candidates)
            {
                if (CanPlace(tile, card))
                {
                    tile.Highlight(true);
                    _highlightedTiles.Add(tile);
                }
            }

            Debug.Log($"[ConstructionUI] Highlighted {_highlightedTiles.Count} valid tiles for {BuildingLabel(card)}");
        }

        /// <summary>Whether the given building card can be placed on this tile.</summary>
        private static bool CanPlace(TileData tile, CardData card)
        {
            if (card.IsCity) return tile.CanPlaceCity(card.Strength);
            if (card.IsCamp) return !tile.IsOwned;
            if (card.IsSkyTower) return tile.CanPlaceSkyTower();
            if (card.IsBlight) return Scoring.BlightBoard.CanBlight(tile, ServiceLocator.GetService<IGridService>());
            if (card.IsFarm)
            {
                if (card.Farm == FarmKind.Special) return tile.CanPlaceSpecialFarm(card.AllowedTerrain);
                return tile.CanPlaceCommonResource(); // common farm or market
            }
            return false;
        }

        /// <summary>
        /// What goes on the card itself. Deliberately the same wording the draft hand
        /// uses, so a building looks identical in hand and on the construction bar, and
        /// short enough for the card: BuildingLabel's parenthetical hints run to 29
        /// characters, which no 130px card can hold. Those hints live on the
        /// instruction line instead, which has the whole width of the screen.
        /// </summary>
        private static string BuildingFaceLabel(CardData card)
        {
            if (card.IsCity) return $"Str {(int)card.Strength}";
            if (card.IsCamp) return $"Camp #{card.Amount}";
            if (card.IsSkyTower) return GameLexicon.SkyTowerName;
            if (card.IsBlight) return GameLexicon.BlightName;
            if (card.IsFarm)
            {
                return card.Farm switch
                {
                    FarmKind.Market => GameLexicon.MarketName,
                    FarmKind.Special => $"{GameLexicon.ResourceShort(card.Resource)}\non {GameLexicon.TerrainShort(card.AllowedTerrain)}",
                    _ => GameLexicon.ResourceShort(card.Resource)
                };
            }
            return "Building";
        }

        /// <summary>Recursive child lookup by name; Transform.Find only sees direct children.</summary>
        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindDeep(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>Full sentence-case description, for the instruction line and logs.</summary>
        private static string BuildingLabel(CardData card)
        {
            if (card.IsCity) return $"{GameLexicon.CityName} Str {(int)card.Strength}";
            if (card.IsCamp) return $"{GameLexicon.CampName} #{card.Amount} (claim empty tile)";
            if (card.IsSkyTower) return $"{GameLexicon.SkyTowerName} (link 2 domains)";
            if (card.IsBlight) return $"{GameLexicon.BlightName} (2x2 block)";
            if (card.IsFarm)
            {
                return card.Farm switch
                {
                    FarmKind.Market => $"{GameLexicon.AltarName}: any resource you lack",
                    FarmKind.Special => $"Refinery: {GameLexicon.Resource(card.Resource)} (on {GameLexicon.TerrainShort(card.AllowedTerrain)})",
                    _ => $"{GameLexicon.AltarName}: +{GameLexicon.Resource(card.Resource)}"
                };
            }
            return "Building";
        }

        private void ClearHighlights()
        {
            foreach (var tile in _highlightedTiles)
            {
                if (tile != null) tile.Highlight(false);
            }
            _highlightedTiles.Clear();
        }

        private void Update()
        {
            if (!_isActive || _selectedCityCard == null) return;

            // Mouse OR touch, same as TileClickInspector. Gating on Mouse.current alone
            // meant placement was dead on a touch device - Mouse.current is null there -
            // while the building CARDS still worked, because Unity UI routes touch through
            // the EventSystem. Picking a building and then being unable to place it is a
            // worse failure than neither working.
            Vector2 screenPos;
            var mouse = Mouse.current;
            var touch = Touchscreen.current;

            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                screenPos = mouse.position.ReadValue();
            else if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
                screenPos = touch.primaryTouch.position.ReadValue();
            else return;

            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                    return;

                Vector2 worldPos = Camera.main.ScreenToWorldPoint(screenPos);

                var hit = Physics2D.Raycast(worldPos, Vector2.zero);

                TileData tile = null;

                if (hit.collider != null)
                {
                    tile = hit.collider.GetComponent<TileData>();
                }

                if (tile == null)
                {
                    tile = FindTileAtWorldPosition(worldPos);
                }

                if (tile != null)
                {
                    TryPlaceOnTile(tile);
                }
                else
                {
                    Debug.Log($"[ConstructionUI] No tile found at world pos {worldPos}");
                }
            }
        }

        private TileData FindTileAtWorldPosition(Vector2 worldPos)
        {
            int gridX = Mathf.RoundToInt(worldPos.x);
            int gridY = Mathf.RoundToInt(worldPos.y);

            return _gridService?.GetTileByPosition(new Vector2Int(gridX, gridY));
        }

        private void TryPlaceOnTile(TileData tile)
        {
            if (_selectedCityCard == null || _constructionService == null) return;

            int localPlayer = _networkService?.LocalPlayerId ?? -1;
            if (localPlayer < 0) return;

            // Blight takes two taps: the first shows the block and its price, a tap
            // inside that block casts it, a tap anywhere else moves the preview.
            if (_selectedCityCard.IsBlight)
            {
                if (_blightBlock == null || !_blightBlock.Contains(tile))
                {
                    PreviewBlight(tile, localPlayer);
                    return;
                }
                if (!_constructionService.TryPlaceBlight(localPlayer, _selectedCityCard, _blightAnchor.coord))
                {
                    if (instructionText != null) instructionText.text = "Nothing in that block can be blighted. Tap another tile.";
                    return;
                }
                ClearBlightPreview();
                _selectedCityCard = null;
                ClearHighlights();
                AfterPlacement(localPlayer, "Blighted! Those tiles produce nothing at this round's scoring.");
                return;
            }

            // Sky towers take two clicks: first endpoint, then the second.
            if (_selectedCityCard.IsSkyTower && _pendingSkyCoord == null)
            {
                if (!tile.IsOwnedBy(localPlayer) || tile.HasSkyLink)
                {
                    Debug.Log($"[ConstructionUI] {tile.coord} is not a valid sky tower endpoint");
                    return;
                }
                _pendingSkyCoord = tile.coord;
                if (instructionText != null)
                    instructionText.text = $"First gate on {tile.coord}. Click a tile in a DIFFERENT domain for the second.";
                return;
            }

            bool placed = _selectedCityCard.IsSkyTower
                ? _constructionService.TryPlaceSkyTower(localPlayer, _selectedCityCard, _pendingSkyCoord, tile.coord)
                : _constructionService.TryPlaceCity(localPlayer, _selectedCityCard, tile.coord);
            if (_selectedCityCard.IsSkyTower && !placed)
            {
                _pendingSkyCoord = null;
                if (instructionText != null)
                    instructionText.text = $"Invalid second endpoint - {GameLexicon.SkyTowerName} reset. Click the first tile again.";
                return;
            }
            _pendingSkyCoord = null;
            if (placed)
            {
                Debug.Log($"[ConstructionUI] Placed city at {tile.coord}");

                _selectedCityCard = null;
                ClearHighlights();
                AfterPlacement(localPlayer, "Placed!");
            }
            else
            {
                Debug.Log($"[ConstructionUI] Cannot place city at {tile.coord}");
            }
        }

        /// <summary>
        /// What happens to buildings left unbuilt: kept for later rounds, except in
        /// the last round. New players assumed Done threw them away.
        /// </summary>
        private static string KeepNote() => IsLastRound()
            ? "Last round: unbuilt cards are lost."
            : "Unbuilt cards carry over to later rounds.";

        private static bool IsLastRound()
        {
            var game = ServiceLocator.GetService<IGameManager>();
            return game != null && game.CurrentRound >= game.MaxRounds;
        }

        private void AfterPlacement(int localPlayer, string message)
        {
            var remaining = _constructionService.GetAvailableCityCards(localPlayer);
            BuildButtons(remaining);
            if (instructionText != null)
                instructionText.text = remaining.Count > 0
                    ? $"{message} Select another card or click Done."
                    : $"{message} Everything built!";
        }

        // ==========================================
        // BLIGHT PREVIEW
        // ==========================================

        /// <summary>
        /// Lights up the block a Blight would hit from <paramref name="tapped"/> and
        /// spells out what it would do: who loses how much, and the caster's price.
        /// The rules say the price must be visible while placing.
        /// </summary>
        private void PreviewBlight(TileData tapped, int localPlayer)
        {
            var block = Scoring.BlightBoard.BlockAt(tapped, _gridService, out var anchor);
            var targets = Scoring.BlightBoard.Targets(block, _gridService);
            if (anchor == null || block.Count == 0) return;

            _blightBlock = block;
            _blightAnchor = anchor;
            var lit = block;
            UI.BoardFocus.Show(BlightFocusKey, () => lit);

            // Within the lit block, the tiles that would really be hit glow; shielded ones don't.
            ClearHighlights();
            foreach (var t in targets)
            {
                t.Highlight(true);
                _highlightedTiles.Add(t);
            }

            if (instructionText == null) return;
            if (targets.Count == 0)
            {
                instructionText.text = "Every tile in that block is shielded (a citadel protects its own tile and its neighbours) or already blighted. Tap another tile.";
                return;
            }

            var players = _networkService?.GetPlayerIds()?.ToList() ?? new List<int> { localPlayer };
            var (losses, price) = Scoring.BlightBoard.Preview(localPlayer, targets, _gridService, players);

            var parts = new List<string>();
            foreach (var kv in losses.OrderByDescending(kv => kv.Value))
                parts.Add(kv.Key == localPlayer ? $"you -{kv.Value}" : $"{PlayerName(kv.Key)} -{kv.Value}");

            string effect = parts.Count > 0
                ? $"Hits {string.Join(", ", parts)} this round."
                : "Costs nobody anything right now.";
            int shielded = block.Count - targets.Count;
            string spared = shielded > 0 ? $" {shielded} tile{(shielded == 1 ? " is" : "s are")} shielded." : "";
            instructionText.text = $"{effect}{spared} Your price at scoring: -{price}. Tap the lit block again to cast.";
        }

        private void ClearBlightPreview()
        {
            if (_blightBlock != null) ClearHighlights();
            _blightBlock = null;
            _blightAnchor = null;
            if (UI.BoardFocus.IsActive(BlightFocusKey)) UI.BoardFocus.Clear();
        }

        private static string PlayerName(int actor)
        {
            var player = ServiceLocator.GetService<Players.IPlayerService>()?.GetPlayer(actor);
            return player != null && !string.IsNullOrEmpty(player.Nickname) ? player.Nickname : $"Player {actor}";
        }

        private void OnDoneClicked()
        {
            int localPlayer = _networkService?.LocalPlayerId ?? -1;
            if (localPlayer >= 0)
            {
                _constructionService?.MarkPlayerDone(localPlayer);
            }

            if (doneButton != null) doneButton.interactable = false;
            if (instructionText != null)
            {
                int left = localPlayer >= 0 ? _constructionService?.GetAvailableCityCards(localPlayer)?.Count ?? 0 : 0;
                instructionText.text = left == 0 || IsLastRound()
                    ? "Waiting for other players..."
                    : $"Waiting for other players... Your {left} unbuilt card{(left == 1 ? " is" : "s are")} kept for later rounds.";
            }

            _selectedCityCard = null;
            ClearBlightPreview();
            ClearHighlights();
        }

        private void ClearCityCardButtons()
        {
            foreach (var btn in _cityCardButtons)
            {
                if (btn != null) Destroy(btn);
            }
            _cityCardButtons.Clear();
        }
    }
}
