using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Core.Events;
using _Project.Scripts.Utility;

namespace Scoring
{
    /// <summary>
    /// Blight, the take-that card (ROADMAP step 11). The rules, all enforced here:
    ///
    ///  - Played in the build phase on a 2x2 block of tiles, anyone's.
    ///  - Blighted tiles produce no resource at this round's scoring, then recover.
    ///    Only Wealth is hit: strength, ownership and buildings stay. Pacts count the
    ///    board as it is, so they are not affected.
    ///  - It hits the caster's own tiles in the block too (friendly fire).
    ///  - A citadel protects its own tile and the four next to it.
    ///  - A tile cannot be blighted twice in one round.
    ///  - The price, paid at scoring: half of what the hardest-hit OPPONENT lost,
    ///    rounded up. The caster's own losses are on top of that.
    ///
    /// Every client holds the same blights (placements are broadcast like buildings),
    /// so every client computes the same scores.
    /// </summary>
    public static class BlightBoard
    {
        private static readonly Dictionary<string, (int caster, TileData tile)> Blighted = new();

        public static bool Any => Blighted.Count > 0;
        public static bool IsBlighted(TileData tile) => tile != null && Blighted.ContainsKey(tile.coord);
        public static int CasterOf(TileData tile) =>
            tile != null && Blighted.TryGetValue(tile.coord, out var b) ? b.caster : -1;
        public static IEnumerable<TileData> Tiles => Blighted.Values.Select(b => b.tile);
        public static IEnumerable<int> Casters => Blighted.Values.Select(b => b.caster).Distinct();

        /// <summary>The prices worked out by the last scoring (caster -> infamy lost), for the reveal.</summary>
        public static IReadOnlyDictionary<int, int> LastPrices => _lastPrices;
        private static Dictionary<int, int> _lastPrices = new();

        // ---- Wrath's tally: opponent tiles each player has blighted, all game ----
        // Blights are lifted after every scoring, so the pact needs its own record.
        // Kept on every client from the same broadcast placements, so it agrees.
        private static readonly Dictionary<int, List<string>> OpponentHits = new();

        public static int OpponentTilesHit(int caster) =>
            OpponentHits.TryGetValue(caster, out var l) ? l.Count : 0;

        public static IEnumerable<TileData> OpponentTilesHitBy(int caster, IGridService grid) =>
            OpponentHits.TryGetValue(caster, out var l) && grid != null
                ? l.Distinct().Select(grid.GetTileByCoord).Where(t => t != null)
                : Enumerable.Empty<TileData>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            Blighted.Clear();
            OpponentHits.Clear();
            _lastPrices = new Dictionary<int, int>();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // A new game scene starts with a clean board; the old tiles are gone anyway.
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Blighted.Clear();
            OpponentHits.Clear();
            _lastPrices = new Dictionary<int, int>();
        }

        // ==========================================
        // PLACEMENT RULES
        // ==========================================

        /// <summary>A citadel shields its own tile and the tiles orthogonally next to it.</summary>
        public static bool IsProtected(TileData tile, IGridService grid)
        {
            if (tile.Building == BuildingKind.City) return true;
            foreach (var n in grid.GetOrthogonalNeighbors(tile.coord))
                if (n != null && n.Building == BuildingKind.City) return true;
            return false;
        }

        public static bool CanBlight(TileData tile, IGridService grid) =>
            tile != null && !IsBlighted(tile) && !IsProtected(tile, grid);

        /// <summary>
        /// The 2x2 block with <paramref name="tapped"/> at its top-left, shifted back
        /// onto the board at the right and bottom edges. <paramref name="anchor"/> is
        /// the block's real top-left tile: sending that over the network names the
        /// same block on every client.
        /// </summary>
        public static List<TileData> BlockAt(TileData tapped, IGridService grid, out TileData anchor)
        {
            var block = new List<TileData>();
            anchor = null;
            if (tapped == null || grid == null) return block;

            var p = tapped.gridPosition;
            int dx = Playable(grid, p + Vector2Int.right) ? 1 : -1;
            int dy = Playable(grid, p + Vector2Int.down) ? -1 : 1;   // board y grows upwards on screen

            for (int y = 0; y < 2; y++)
                for (int x = 0; x < 2; x++)
                {
                    var t = grid.GetTileByPosition(new Vector2Int(p.x + x * dx, p.y + y * dy));
                    if (t != null && Playable(t)) block.Add(t);
                }

            int left = Mathf.Min(p.x, p.x + dx), top = Mathf.Max(p.y, p.y + dy);
            anchor = grid.GetTileByPosition(new Vector2Int(left, top));
            return block;
        }

        /// <summary>The tiles of a block that the blight would actually take.</summary>
        public static List<TileData> Targets(IEnumerable<TileData> block, IGridService grid) =>
            block.Where(t => CanBlight(t, grid)).ToList();

        private static bool Playable(IGridService grid, Vector2Int position) =>
            Playable(grid.GetTileByPosition(position));

        private static bool Playable(TileData t) =>
            t != null && t.type != TileData.TileType.Coordinate && t.type != TileData.TileType.EmptyCorner;

        // ==========================================
        // STATE
        // ==========================================

        /// <summary>Blights the given tiles for <paramref name="caster"/>. Tiles already blighted are left alone.</summary>
        public static List<TileData> Apply(int caster, IEnumerable<TileData> tiles)
        {
            var applied = new List<TileData>();
            Color tint = CasterColor(caster);
            foreach (var t in tiles)
            {
                if (t == null || Blighted.ContainsKey(t.coord)) continue;
                Blighted[t.coord] = (caster, t);
                t.SetBlighted(true, tint);
                applied.Add(t);
                if (t.IsOwned && t.OwnerActorNumber != caster)
                {
                    if (!OpponentHits.TryGetValue(caster, out var hits)) OpponentHits[caster] = hits = new List<string>();
                    hits.Add(t.coord);
                }
            }
            if (applied.Count > 0)
            {
                BoardChanged(applied[0]);
                if (ServiceLocator.TryGetService(out IEventBus bus) && bus != null)
                    bus.Publish(new BlightCastEvent(caster, applied.Select(t => t.coord).ToArray()));
            }
            return applied;
        }

        /// <summary>Lifts every blight: called once the round's scoring is over.</summary>
        public static void Clear()
        {
            foreach (var b in Blighted.Values)
                if (b.tile != null) b.tile.SetBlighted(false, Color.clear);
            var any = Blighted.Values.Select(b => b.tile).FirstOrDefault(t => t != null);
            Blighted.Clear();
            if (any != null) BoardChanged(any);
        }

        /// <summary>Domain lists, outlines and the info panel refresh on this event; wealth just changed.</summary>
        private static void BoardChanged(TileData tile)
        {
            if (ServiceLocator.TryGetService(out IEventBus bus) && bus != null)
                bus.Publish(new TileOwnerChangedEvent(tile.coord, tile.OwnerActorNumber));
        }

        private static Color CasterColor(int caster) =>
            ServiceLocator.TryGetService(out Players.IPlayerService players) && players != null
                ? players.GetPlayerColor(caster)
                : new Color(0.6f, 0.2f, 0.6f);

        // ==========================================
        // PRICE
        // ==========================================

        /// <summary>A player's round score with the given tiles treated as blighted.</summary>
        public static int ScoreWith(int actor, IGridService grid, Func<TileData, bool> blighted) =>
            FiefCalculator.CalculateFiefs(actor, grid, null, blighted).Sum(f => f.Score);

        /// <summary>
        /// What <paramref name="caster"/> pays at scoring: half the largest loss their
        /// blights cause any one opponent, rounded up. <paramref name="extra"/> adds a
        /// block not placed yet (for the preview while placing).
        /// </summary>
        public static int PriceFor(int caster, IGridService grid, IEnumerable<int> players, ICollection<TileData> extra = null)
        {
            bool All(TileData t) => IsBlighted(t) || (extra != null && extra.Contains(t));
            bool Others(TileData t) => IsBlighted(t) && CasterOf(t) != caster;

            int worst = 0;
            foreach (int victim in players)
            {
                if (victim == caster) continue;
                worst = Mathf.Max(worst, ScoreWith(victim, grid, Others) - ScoreWith(victim, grid, All));
            }
            return worst > 0 ? (worst + 1) / 2 : 0;
        }

        /// <summary>Works out every caster's price for this scoring and remembers it for the reveal.</summary>
        public static IReadOnlyDictionary<int, int> SettlePrices(IGridService grid, IReadOnlyCollection<int> players)
        {
            _lastPrices = new Dictionary<int, int>();
            foreach (int caster in Casters.ToList())
            {
                int price = PriceFor(caster, grid, players);
                if (price > 0) _lastPrices[caster] = price;
            }
            return _lastPrices;
        }

        /// <summary>
        /// The effect of blighting <paramref name="targets"/> right now: each player's
        /// loss (the caster's own included) and the caster's resulting price. The
        /// board can still change before scoring, so this is an estimate.
        /// </summary>
        public static (Dictionary<int, int> losses, int price) Preview(
            int caster, ICollection<TileData> targets, IGridService grid, IReadOnlyCollection<int> players)
        {
            bool Now(TileData t) => IsBlighted(t);
            bool After(TileData t) => IsBlighted(t) || targets.Contains(t);

            var losses = new Dictionary<int, int>();
            foreach (int p in players)
            {
                int loss = ScoreWith(p, grid, Now) - ScoreWith(p, grid, After);
                if (loss > 0) losses[p] = loss;
            }
            return (losses, PriceFor(caster, grid, players, targets));
        }
    }
}
