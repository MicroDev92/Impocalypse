using System.Collections.Generic;
using System.Linq;
using Cards;
using UnityEngine;

namespace Scoring
{
    /// <summary>
    /// Represents a connected group of owned tiles (a fief).
    /// </summary>
    public class Fief
    {
        public List<TileData> Tiles { get; } = new();
        public int Strength { get; set; }
        public int Wealth { get; set; }
        public int Score => Strength * Wealth;
    }

    /// <summary>
    /// Calculates fiefs (connected territory groups) and their scores.
    /// Score = Strength (sum of city tower values) x Wealth (count of unique resource types).
    /// </summary>
    public static class FiefCalculator
    {
        /// <summary>
        /// Finds all fiefs for a player and calculates their scores.
        /// </summary>
        public static List<Fief> CalculateFiefs(int actorNumber, IGridService gridService)
            => CalculateFiefs(actorNumber, gridService, null);

        /// <summary>
        /// Same, but as if <paramref name="pretendOwned"/> already belonged to the
        /// player. Nothing on the board changes; used to preview a claim.
        /// </summary>
        public static List<Fief> CalculateFiefs(int actorNumber, IGridService gridService, TileData pretendOwned)
            => CalculateFiefs(actorNumber, gridService, pretendOwned, null);

        /// <summary>
        /// Full form. <paramref name="blighted"/> says which tiles produce nothing this
        /// round; null means the real blights on the board (see BlightBoard). Blight
        /// only touches Wealth - a blighted tile still joins its domain and keeps its
        /// citadel's strength.
        /// </summary>
        public static List<Fief> CalculateFiefs(int actorNumber, IGridService gridService, TileData pretendOwned,
                                                System.Func<TileData, bool> blighted)
        {
            blighted ??= BlightBoard.IsBlighted;
            var fiefs = new List<Fief>();
            var ownedTiles = new List<TileData>(gridService.GetOwnedTiles(actorNumber));
            if (pretendOwned != null && !ownedTiles.Contains(pretendOwned)) ownedTiles.Add(pretendOwned);
            bool Mine(TileData t) => t != null && (t == pretendOwned || t.IsOwnedBy(actorNumber));
            var visited = new HashSet<string>();

            foreach (var tile in ownedTiles)
            {
                if (visited.Contains(tile.coord)) continue;

                // Flood-fill to find connected group
                var fief = new Fief();
                var queue = new Queue<TileData>();
                queue.Enqueue(tile);
                visited.Add(tile.coord);

                while (queue.Count > 0)
                {
                    var current = queue.Dequeue();
                    fief.Tiles.Add(current);

                    var neighbors = gridService.GetOrthogonalNeighbors(current.coord);
                    foreach (var neighbor in neighbors)
                    {
                        if (Mine(neighbor) && !visited.Contains(neighbor.coord))
                        {
                            visited.Add(neighbor.coord);
                            queue.Enqueue(neighbor);
                        }
                    }

                    // Sky-tower-linked tiles count as adjacent (merges distant fiefs).
                    if (current.HasSkyLink)
                    {
                        var linked = gridService.GetTileByCoord(current.SkyLinkCoord);
                        if (Mine(linked) && !visited.Contains(linked.coord))
                        {
                            visited.Add(linked.coord);
                            queue.Enqueue(linked);
                        }
                    }
                }

                // Calculate Strength: sum of city building values in this fief
                fief.Strength = fief.Tiles
                    .Where(t => t.HasBuilding)
                    .Sum(t => (int)t.BuildingStrength);

                // Calculate Wealth: number of DISTINCT resources produced in the fief.
                // Counts terrain base resources + farm/special resources, then resolves each
                // Market (wildcard) to a common resource the fief is still missing.
                var resources = new HashSet<ResourceType>();
                int markets = 0;
                foreach (var t in fief.Tiles)
                {
                    if (blighted(t)) continue;   // produces nothing this round
                    var baseRes = t.BaseResource;
                    if (baseRes != ResourceType.None) resources.Add(baseRes);

                    if (t.ProducesWildcard) markets++;
                    else if (t.AddedResource != ResourceType.None) resources.Add(t.AddedResource);
                }
                foreach (var common in ResourceTypes.Commons)
                {
                    if (markets <= 0) break;
                    if (!resources.Contains(common)) { resources.Add(common); markets--; }
                }
                fief.Wealth = resources.Count;

                fiefs.Add(fief);
            }

            return fiefs;
        }

        /// <summary>
        /// Calculates total score across all fiefs for a player.
        /// </summary>
        public static int CalculateTotalScore(int actorNumber, IGridService gridService)
        {
            var fiefs = CalculateFiefs(actorNumber, gridService);
            return fiefs.Sum(f => f.Score);
        }
    }
}
