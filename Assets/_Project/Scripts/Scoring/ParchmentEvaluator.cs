using System.Collections.Generic;
using System.Linq;
using Cards;
using _Project.Scripts.Utility;

namespace Scoring
{
    /// <summary>
    /// Scores a single Parchment card against the end-game board. Every client
    /// runs this on the same synced board (and the same blight history), so a
    /// rule may only use what every client knows: tiles, owners, buildings,
    /// hellgates and the blights cast. Never a player's hidden hand.
    /// Bargains can score below zero: that is their price.
    /// </summary>
    public static class ParchmentEvaluator
    {
        public static int Evaluate(CardData p, int actor, IGridService grid)
        {
            if (p == null || !p.IsParchment || grid == null) return 0;
            int a = p.Amount;
            var owned = grid.GetOwnedTiles(actor);

            switch (p.Rule)
            {
                case ParchmentRule.Treasure: return a;
                case ParchmentRule.PerResource: return a * CountResourceTiles(actor, p.Resource, grid);
                case ParchmentRule.PerFief: return a * Fiefs(actor, grid).Count;
                case ParchmentRule.LargestFief: return a * Largest(actor, grid);
                case ParchmentRule.PerCity: return a * owned.Count(t => t.Building == BuildingKind.City);

                case ParchmentRule.DistinctResources: return a * DistinctResources(owned);
                case ParchmentRule.PerLuxury: return a * owned.Count(t => ResourceTypes.IsSpecial(t.AddedResource));
                case ParchmentRule.TileThreshold: return owned.Count >= PactInfo.InsatiableTiles ? a : 0;
                case ParchmentRule.PerStrongCity: return a * StrongCities(owned).Count();
                case ParchmentRule.StrengthThreshold:
                    return Fiefs(actor, grid).Any(f => f.Strength >= PactInfo.VanityStrength) ? a : 0;
                case ParchmentRule.PerBarren: return a * Barren(owned).Count();
                case ParchmentRule.SingleTileDomains: return a * Fiefs(actor, grid).Count(f => f.Tiles.Count == 1);
                case ParchmentRule.BlightedOpponents: return a * BlightBoard.OpponentTilesHit(actor);
                case ParchmentRule.PerCamp: return a * owned.Count(t => t.IsCampClaim);
                case ParchmentRule.Borders: return a * BorderTiles(actor, grid).Count();
                case ParchmentRule.OutTile: return a * Outtiled(actor, grid);
                case ParchmentRule.PerHellgate: return a * Hellgates(owned);
                case ParchmentRule.StyxDomains: return a * StyxFiefs(actor, grid).Count();
                case ParchmentRule.BloodContract:
                    return a - PactInfo.BloodContractPrice * Fiefs(actor, grid).Count(f => f.Strength == 0);
                case ParchmentRule.SoulMortgage:
                    return a - PactInfo.SoulMortgagePrice * CountResourceTiles(actor, ResourceType.Fish, grid);
                case ParchmentRule.InfernalLease:
                    return a - PactInfo.InfernalLeasePrice * (owned.Count - Largest(actor, grid));
                default: return 0;
            }
        }

        /// <summary>
        /// What a pact is worth on the board as it stands ("Right now: ... = +8.").
        /// Null for Treasures. Shown in the info panel; the board can still change.
        /// </summary>
        public static string Progress(CardData p, int actor, IGridService grid)
        {
            if (p == null || !p.IsParchment || grid == null || p.Rule == ParchmentRule.Treasure) return null;
            int value = Evaluate(p, actor, grid);
            var owned = grid.GetOwnedTiles(actor);
            string v = value >= 0 ? $"+{value}" : value.ToString();
            string Of(int n, string one, string many) => n == 1 ? $"1 {one}" : $"{n} {many}";
            string domain = GameLexicon.FiefName.ToLower();

            string what = p.Rule switch
            {
                ParchmentRule.PerResource => ResourceTypes.IsSpecial(p.Resource)
                    ? $"{CountResourceTiles(actor, p.Resource, grid)} {GameLexicon.Resource(p.Resource)}"
                    : Of(CountResourceTiles(actor, p.Resource, grid), $"{GameLexicon.Resource(p.Resource)} tile", $"{GameLexicon.Resource(p.Resource)} tiles"),
                ParchmentRule.PerFief => Of(Fiefs(actor, grid).Count, domain, domain + "s"),
                ParchmentRule.LargestFief => $"biggest {domain}: " + Of(Largest(actor, grid), "tile", "tiles"),
                ParchmentRule.PerCity => Of(owned.Count(t => t.Building == BuildingKind.City), "citadel", "citadels"),
                ParchmentRule.DistinctResources => Of(DistinctResources(owned), "resource", "different resources"),
                ParchmentRule.PerLuxury => Of(owned.Count(t => ResourceTypes.IsSpecial(t.AddedResource)), "luxury", "luxuries"),
                ParchmentRule.TileThreshold => $"{owned.Count} of {PactInfo.InsatiableTiles} tiles",
                ParchmentRule.PerStrongCity => Of(StrongCities(owned).Count(), "Strength 3 citadel", "Strength 3 citadels"),
                ParchmentRule.StrengthThreshold => $"strongest {domain}: Strength {MaxStrength(actor, grid)} of {PactInfo.VanityStrength}",
                ParchmentRule.PerBarren => Of(Barren(owned).Count(), "bare tile", "bare tiles"),
                ParchmentRule.SingleTileDomains => Of(Fiefs(actor, grid).Count(f => f.Tiles.Count == 1), $"one-tile {domain}", $"one-tile {domain}s"),
                ParchmentRule.BlightedOpponents => Of(BlightBoard.OpponentTilesHit(actor), "opponent tile blighted", "opponent tiles blighted"),
                ParchmentRule.PerCamp => Of(owned.Count(t => t.IsCampClaim), "warcamp tile", "warcamp tiles"),
                ParchmentRule.Borders => Of(BorderTiles(actor, grid).Count(), "border tile", "border tiles"),
                ParchmentRule.OutTile => Of(Outtiled(actor, grid), "opponent behind you", "opponents behind you"),
                ParchmentRule.PerHellgate => Of(Hellgates(owned), "hellgate", "hellgates"),
                ParchmentRule.StyxDomains => Of(StyxFiefs(actor, grid).Count(), $"{domain} by the Styx", $"{domain}s by the Styx"),
                ParchmentRule.BloodContract => Of(Fiefs(actor, grid).Count(f => f.Strength == 0), $"{domain} without a citadel", $"{domain}s without a citadel"),
                ParchmentRule.SoulMortgage => Of(CountResourceTiles(actor, ResourceType.Fish, grid), "Souls tile", "Souls tiles"),
                ParchmentRule.InfernalLease => Of(owned.Count - Largest(actor, grid), "tile outside", "tiles outside"),
                _ => null
            };
            return what == null ? null : $"Right now: {what} = {v}.";
        }

        /// <summary>The tiles a pact counts, lit up when the pact is hovered.</summary>
        public static IEnumerable<TileData> CountedTiles(CardData p, int actor, IGridService grid)
        {
            if (p == null || grid == null) return Enumerable.Empty<TileData>();
            var owned = grid.GetOwnedTiles(actor);
            switch (p.Rule)
            {
                case ParchmentRule.PerResource: return owned.Where(t => t.BaseResource == p.Resource || t.AddedResource == p.Resource);
                case ParchmentRule.SoulMortgage: return owned.Where(t => t.BaseResource == ResourceType.Fish || t.AddedResource == ResourceType.Fish);
                case ParchmentRule.PerCity: return owned.Where(t => t.Building == BuildingKind.City);
                case ParchmentRule.PerStrongCity: return StrongCities(owned);
                case ParchmentRule.LargestFief:
                case ParchmentRule.TileThreshold: return LargestFief(actor, grid);
                case ParchmentRule.StrengthThreshold:
                    return Fiefs(actor, grid).OrderByDescending(f => f.Strength).FirstOrDefault()?.Tiles ?? Enumerable.Empty<TileData>();
                case ParchmentRule.DistinctResources: return owned.Where(t => t.BaseResource != ResourceType.None || (t.AddedResource != ResourceType.None && t.AddedResource != ResourceType.WildcardCommon));
                case ParchmentRule.PerLuxury: return owned.Where(t => ResourceTypes.IsSpecial(t.AddedResource));
                case ParchmentRule.PerBarren: return Barren(owned);
                case ParchmentRule.SingleTileDomains: return Fiefs(actor, grid).Where(f => f.Tiles.Count == 1).SelectMany(f => f.Tiles);
                case ParchmentRule.BlightedOpponents: return BlightBoard.OpponentTilesHitBy(actor, grid);
                case ParchmentRule.PerCamp: return owned.Where(t => t.IsCampClaim);
                case ParchmentRule.Borders: return BorderTiles(actor, grid);
                case ParchmentRule.PerHellgate: return owned.Where(t => t.HasSkyLink);
                case ParchmentRule.StyxDomains: return StyxFiefs(actor, grid).SelectMany(f => f.Tiles);
                case ParchmentRule.BloodContract: return Fiefs(actor, grid).Where(f => f.Strength == 0).SelectMany(f => f.Tiles);
                case ParchmentRule.InfernalLease:
                {
                    var big = new HashSet<TileData>(LargestFief(actor, grid));
                    return owned.Where(t => !big.Contains(t));
                }
                default: return owned;   // PerFief, OutTile: all of your land
            }
        }

        // ---------------------------------------------------------------- helpers

        private static List<Fief> Fiefs(int actor, IGridService grid) => FiefCalculator.CalculateFiefs(actor, grid);

        private static int Largest(int actor, IGridService grid)
        {
            var f = Fiefs(actor, grid);
            return f.Count == 0 ? 0 : f.Max(x => x.Tiles.Count);
        }

        private static IEnumerable<TileData> LargestFief(int actor, IGridService grid) =>
            Fiefs(actor, grid).OrderByDescending(f => f.Tiles.Count).FirstOrDefault()?.Tiles ?? Enumerable.Empty<TileData>();

        private static int MaxStrength(int actor, IGridService grid)
        {
            var f = Fiefs(actor, grid);
            return f.Count == 0 ? 0 : f.Max(x => x.Strength);
        }

        private static int CountResourceTiles(int actor, ResourceType resource, IGridService grid)
        {
            if (resource == ResourceType.None) return 0;
            return grid.GetOwnedTiles(actor).Count(t => t.BaseResource == resource || t.AddedResource == resource);
        }

        /// <summary>Distinct real resources on the player's land. The any-resource Altar only fills Wealth, so it does not count.</summary>
        private static int DistinctResources(IEnumerable<TileData> owned)
        {
            var set = new HashSet<ResourceType>();
            foreach (var t in owned)
            {
                if (t.BaseResource != ResourceType.None) set.Add(t.BaseResource);
                if (t.AddedResource != ResourceType.None && t.AddedResource != ResourceType.WildcardCommon) set.Add(t.AddedResource);
            }
            return set.Count;
        }

        private static IEnumerable<TileData> StrongCities(IEnumerable<TileData> owned) =>
            owned.Where(t => t.Building == BuildingKind.City && t.BuildingStrength == CityStrength.Strength3);

        private static IEnumerable<TileData> Barren(IEnumerable<TileData> owned) =>
            owned.Where(t => t.BaseResource == ResourceType.None && !t.HasBuilding && !t.HasSkyLink);

        /// <summary>A Hellgate links two of its builder's tiles.</summary>
        private static int Hellgates(IEnumerable<TileData> owned) => owned.Count(t => t.HasSkyLink) / 2;

        private static IEnumerable<TileData> BorderTiles(int actor, IGridService grid) =>
            grid.GetOwnedTiles(actor).Where(t => grid.GetOrthogonalNeighbors(t.coord)
                .Any(n => n != null && n.IsOwned && n.OwnerActorNumber != actor));

        private static int Outtiled(int actor, IGridService grid)
        {
            var network = ServiceLocator.GetService<INetworkService>();
            if (network == null) return 0;
            int mine = grid.GetOwnedTiles(actor).Count;
            return network.GetPlayerIds().Count(id => id != actor && grid.GetOwnedTiles(id).Count < mine);
        }

        private static bool IsStyx(TileData t) => t != null && (t.type == TileData.TileType.Water || t.type == TileData.TileType.Fish);

        private static IEnumerable<Fief> StyxFiefs(int actor, IGridService grid) =>
            Fiefs(actor, grid).Where(f => f.Tiles.Any(t => IsStyx(t) || grid.GetOrthogonalNeighbors(t.coord).Any(IsStyx)));
    }
}
