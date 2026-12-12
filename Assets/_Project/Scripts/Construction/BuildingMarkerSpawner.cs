using Cards;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using _Project.Scripts.Utility;
using Core.Events;

/// <summary>
/// Gives every structure a body on the board: citadels, farms, bazaars, warcamps,
/// and hellgate endpoints. Logic only - appearance is the generic marker prefab
/// plus the sprite slots below, all swappable without touching code.
///
/// Architecture: state reconciliation, not event choreography. On any relevant
/// event the spawner re-syncs markers against the tile's actual Building/SkyLink
/// state, which automatically covers placements, camp evictions, camp-to-citadel
/// upgrades, network re-broadcasts, and the hellgate's far endpoint (which never
/// receives an event of its own).
/// </summary>
public class BuildingMarkerSpawner : MonoBehaviour
{
    [Header("Marker")]
    [Tooltip("Generic marker prefab: a SpriteRenderer and optionally a TMP_Text (used for citadel strength).")]
    [SerializeField] private GameObject markerPrefab;

    [Tooltip("Local offset from the tile centre so the marker doesn't sit on top of the imp.")]
    [SerializeField] private Vector2 tileOffset = new Vector2(0f, 0.15f);

    [Tooltip("Corner offset for hellgate markers, so they coexist with a building marker on the same tile.")]
    [SerializeField] private Vector2 gateOffset = new Vector2(0.3f, -0.3f);

    [Tooltip("Sorting order applied to marker sprites so they draw above tiles and imps.")]
    [SerializeField] private int sortingOrder = 100;

    [Tooltip("Building marker size as a fraction of a grid cell.")]
    [Range(0.2f, 1f)]
    [SerializeField] private float cellFraction = 0.55f;

    [Tooltip("Hellgate marker size as a fraction of a grid cell.")]
    [Range(0.1f, 0.8f)]
    [SerializeField] private float gateCellFraction = 0.38f;

    [Header("Building Sprites")]
    [Tooltip("Strength 3: the full keep.")]
    [SerializeField] private Sprite citadelSprite;
    [Tooltip("Strength 1: a lone tower. Falls back to the keep if empty.")]
    [SerializeField] private Sprite citadelStrength1Sprite;
    [Tooltip("Strength 2: two towers. Falls back to the keep if empty.")]
    [SerializeField] private Sprite citadelStrength2Sprite;
    [SerializeField] private Sprite farmSprite;
    [SerializeField] private Sprite bazaarSprite;
    [Tooltip("Altar: common farms and the any-resource one. Falls back to the farm sprite.")]
    [SerializeField] private Sprite altarSprite;
    [Tooltip("Refinery: luxury farms. Falls back to the farm sprite.")]
    [SerializeField] private Sprite refinerySprite;
    [SerializeField] private Sprite warcampSprite;
    [SerializeField] private Sprite hellgateSprite;

    private IEventBus _eventBus;
    private IGridService _gridService;

    private readonly Dictionary<string, (GameObject go, BuildingKind kind)> _buildingMarkers = new();
    private readonly Dictionary<string, GameObject> _gateMarkers = new();

    private void Start()
    {
        ServiceLocator.TryGetService(out _eventBus);
        ServiceLocator.TryGetService(out _gridService);
        _eventBus?.Subscribe<CityPlacedEvent>(OnCityPlaced);
        _eventBus?.Subscribe<TileOwnerChangedEvent>(OnTileOwnerChanged);
    }

    private void OnDestroy()
    {
        _eventBus?.Unsubscribe<CityPlacedEvent>(OnCityPlaced);
        _eventBus?.Unsubscribe<TileOwnerChangedEvent>(OnTileOwnerChanged);
    }

    private void OnCityPlaced(CityPlacedEvent evt) => SyncTile(evt.Coordinate);
    private void OnTileOwnerChanged(TileOwnerChangedEvent evt) => SyncTile(evt.Coordinate);

    private void SyncTile(string coord)
    {
        var tile = _gridService?.GetTileByCoord(coord);
        if (tile == null) return;

        SyncBuildingMarker(tile);

        // Hellgates: sync this endpoint, its partner (which gets no event of its
        // own), and sweep stale gate markers left by broken links (evictions).
        SyncGateMarker(tile);
        if (tile.HasSkyLink)
        {
            var partner = _gridService.GetTileByCoord(tile.SkyLinkCoord);
            if (partner != null) SyncGateMarker(partner);
        }
        SweepStaleGates();
    }

    // ==========================================
    // BUILDINGS
    // ==========================================

    private void SyncBuildingMarker(TileData tile)
    {
        _buildingMarkers.TryGetValue(tile.coord, out var current);

        if (!tile.HasBuilding)
        {
            if (current.go != null) Destroy(current.go);
            _buildingMarkers.Remove(tile.coord);
            return;
        }

        // Correct marker already up (idempotent for re-broadcasts).
        if (current.go != null && current.kind == tile.Building) return;

        if (current.go != null) Destroy(current.go);

        var sprite = SpriteForBuilding(tile);
        if (markerPrefab == null || sprite == null)
        {
            Debug.LogWarning($"[BuildingMarkerSpawner] Missing prefab or sprite for {tile.Building}.");
            return;
        }

        var marker = SpawnMarker(tile, sprite, tileOffset, cellFraction);
        marker.name = $"Marker_{tile.coord}_{tile.Building}";

        // No number on the marker: a citadel's strength is its tower count.
        var label = marker.GetComponentInChildren<TMP_Text>();
        if (label != null) label.text = string.Empty;

        // Altars and Refineries: the badge says what they add (a Refinery's
        // luxury is no more visible from its cauldron than an Altar's resource).
        if (tile.Building == BuildingKind.CommonFarm || tile.Building == BuildingKind.Market
            || tile.Building == BuildingKind.SpecialFarm)
            AddResourceBadge(marker, tile);

        _buildingMarkers[tile.coord] = (marker, tile.Building);
    }

    [Header("Altar Badge")]
    [Tooltip("Size of the resource icon beside an Altar, as a fraction of the cell.")]
    [SerializeField] private float badgeFraction = 0.46f;
    [Tooltip("Where the badge sits, from the tile centre, in cells.")]
    [SerializeField] private Vector2 badgeOffset = new Vector2(0.25f, -0.24f);

    /// <summary>
    /// An Altar looks the same whatever it conjured, and it stands on barren
    /// ground, so the board alone could not tell what it adds. A small resource
    /// icon in the tile's corner says it (the any-resource Altar shows the
    /// three-colour wheel: what it becomes depends on the domain).
    /// </summary>
    private void AddResourceBadge(GameObject marker, TileData tile)
    {
        var icon = UI.UIIconSet.Instance != null ? UI.UIIconSet.Instance.Resource(tile.AddedResource) : null;
        if (icon == null) return;

        var badge = new GameObject("ResourceBadge", typeof(SpriteRenderer));
        badge.transform.SetParent(marker.transform, false);
        badge.transform.position = tile.transform.position + (Vector3)badgeOffset;

        var sr = badge.GetComponent<SpriteRenderer>();
        sr.sprite = icon;
        sr.sortingOrder = sortingOrder + 1;

        float size = Mathf.Max(icon.bounds.size.x, icon.bounds.size.y);
        float parentScale = marker.transform.lossyScale.x;
        if (size > 0f && parentScale > 0f)
        {
            float k = badgeFraction / size / parentScale;
            badge.transform.localScale = new Vector3(k, k, 1f);
        }
    }

    /// <summary>One tower per point of strength, so the art alone says what a citadel is worth.</summary>
    private Sprite CitadelSprite(CityStrength strength)
    {
        Sprite sprite = (int)strength switch
        {
            1 => citadelStrength1Sprite,
            2 => citadelStrength2Sprite,
            _ => citadelSprite
        };
        return sprite != null ? sprite : citadelSprite;
    }

    private Sprite SpriteForBuilding(TileData tile) => tile.Building switch
    {
        BuildingKind.City => CitadelSprite(tile.BuildingStrength),
        BuildingKind.CommonFarm => altarSprite != null ? altarSprite : farmSprite,
        BuildingKind.SpecialFarm => refinerySprite != null ? refinerySprite : farmSprite,
        BuildingKind.Market => altarSprite != null ? altarSprite : bazaarSprite,
        BuildingKind.Camp => warcampSprite,
        _ => null
    };

    // ==========================================
    // HELLGATES
    // ==========================================

    private void SyncGateMarker(TileData tile)
    {
        _gateMarkers.TryGetValue(tile.coord, out var current);

        if (!tile.HasSkyLink)
        {
            if (current != null) Destroy(current);
            _gateMarkers.Remove(tile.coord);
            return;
        }

        if (current != null) return; // already shown

        if (markerPrefab == null || hellgateSprite == null) return;

        var marker = SpawnMarker(tile, hellgateSprite, gateOffset, gateCellFraction);
        marker.name = $"Hellgate_{tile.coord}";

        var label = marker.GetComponentInChildren<TMP_Text>();
        if (label != null) label.text = string.Empty;

        _gateMarkers[tile.coord] = marker;
    }

    /// <summary>Removes gate markers whose tile lost its link. We can't know the
    /// partner after a link is already cleared, so reconcile the whole set.</summary>
    private void SweepStaleGates()
    {
        List<string> stale = null;
        foreach (var kvp in _gateMarkers)
        {
            var tile = _gridService.GetTileByCoord(kvp.Key);
            if (tile == null || !tile.HasSkyLink)
                (stale ??= new List<string>()).Add(kvp.Key);
        }
        if (stale == null) return;

        foreach (var coord in stale)
        {
            if (_gateMarkers[coord] != null) Destroy(_gateMarkers[coord]);
            _gateMarkers.Remove(coord);
        }
    }

    // ==========================================
    // SHARED
    // ==========================================

    private GameObject SpawnMarker(TileData tile, Sprite sprite, Vector2 offset, float fraction)
    {
        var marker = Instantiate(
            markerPrefab,
            tile.transform.position + (Vector3)offset,
            Quaternion.identity);

        foreach (var sr in marker.GetComponentsInChildren<SpriteRenderer>())
        {
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
        }

        // Normalize to a fraction of the cell, whatever the art's pixel size
        // (same art-proofing rule as TileData.FitToCell).
        var size = sprite.bounds.size;
        if (size.x > 0f && size.y > 0f)
        {
            float k = fraction / Mathf.Max(size.x, size.y);
            marker.transform.localScale = new Vector3(k, k, 1f);
        }

        AddContactShadow(marker, sprite);
        return marker;
    }

    [Header("Contact Shadow")]
    [Tooltip("Shadow width as a fraction of the building sprite's width.")]
    [SerializeField] private float shadowWidth = 1.1f;
    [Tooltip("Shadow height as a fraction of its width (flat = lying on the ground).")]
    [SerializeField] private float shadowFlatness = 0.40f;
    [Tooltip("How far up from the sprite's bottom edge the shadow centre sits, as a fraction of the sprite's height.")]
    [SerializeField] private float shadowLift = -0.04f;
    [Range(0f, 1f)]
    [SerializeField] private float shadowOpacity = 0.9f;

    /// <summary>
    /// A soft blob at the building's base, sized from the sprite's own bounds: without
    /// it a building reads as a sticker on the tile rather than standing on it.
    /// Local units of the marker, so it scales with the marker.
    /// </summary>
    private void AddContactShadow(GameObject marker, Sprite sprite)
    {
        var b = sprite.bounds;
        var go = new GameObject("Shadow", typeof(SpriteRenderer));
        go.transform.SetParent(marker.transform, false);
        float w = b.size.x * shadowWidth;
        go.transform.localPosition = new Vector3(b.center.x, b.min.y + b.size.y * shadowLift, 0f);
        go.transform.localScale = new Vector3(w, w * shadowFlatness, 1f);

        var sr = go.GetComponent<SpriteRenderer>();
        sr.sprite = _Project.Scripts.Visuals.SoftShapes.Blob();
        sr.color = new Color(0f, 0f, 0f, shadowOpacity);
        sr.sortingOrder = sortingOrder - 1;
    }
}
