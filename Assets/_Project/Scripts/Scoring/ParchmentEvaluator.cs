using System.Linq;
using Cards;

namespace Scoring
{
    /// <summary>
    /// Scores a single Parchment card against a player's end-game board.
    /// Self-contained: only needs the grid service (no cross-player comparison yet).
    /// </summary>
    public static class ParchmentEvaluator
    {
        public static int Evaluate(CardData parchment, int actorNumber, IGridService grid)
        {
            if (parchment == null || !parchment.IsParchment || grid == null) return 0;

            switch (parchment.Rule)
            {
                case ParchmentRule.Treasure:
                    return parchment.Amount;

                case ParchmentRule.PerResource:
                    return parchment.Amount * CountResourceTiles(actorNumber, parchment.Resource, grid);

                case ParchmentRule.PerFief:
                    return parchment.Amount * FiefCalculator.CalculateFiefs(actorNumber, grid).Count;

                case ParchmentRule.LargestFief:
                {
                    var fiefs = FiefCalculator.CalculateFiefs(actorNumber, grid);
                    int largest = fiefs.Count == 0 ? 0 : fiefs.Max(f => f.Tiles.Count);
                    return parchment.Amount * largest;
                }

                case ParchmentRule.PerCity:
                    return parchment.Amount *
                           grid.GetOwnedTiles(actorNumber).Count(t => t.Building == BuildingKind.City);

                default:
                    return 0;
            }
        }

        /// <summary>
        /// What a pact is worth on the board as it stands, e.g.
        /// "Right now: 4 Cinders tiles = +8." Null for Treasures, which are always
        /// worth their number. Shown in the info panel; the board can still change.
        /// </summary>
        public static string Progress(CardData parchment, int actorNumber, IGridService grid)
        {
            if (parchment == null || !parchment.IsParchment || grid == null) return null;

            int value = Evaluate(parchment, actorNumber, grid);
            string Plural(int n, string word) => n == 1 ? $"{n} {word}" : $"{n} {word}s";

            switch (parchment.Rule)
            {
                case ParchmentRule.PerResource:
                {
                    int n = CountResourceTiles(actorNumber, parchment.Resource, grid);
                    return Cards.ResourceTypes.IsSpecial(parchment.Resource)
                        ? $"Right now: {n} {GameLexicon.Resource(parchment.Resource)} = +{value}."
                        : $"Right now: {Plural(n, GameLexicon.Resource(parchment.Resource) + " tile")} = +{value}.";
                }
                case ParchmentRule.PerFief:
                {
                    int n = FiefCalculator.CalculateFiefs(actorNumber, grid).Count;
                    return $"Right now: {Plural(n, GameLexicon.FiefName.ToLower())} = +{value}.";
                }
                case ParchmentRule.LargestFief:
                {
                    var fiefs = FiefCalculator.CalculateFiefs(actorNumber, grid);
                    int n = fiefs.Count == 0 ? 0 : fiefs.Max(f => f.Tiles.Count);
                    return n == 0
                        ? "Right now: no domain yet = +0."
                        : $"Right now: your biggest domain is {Plural(n, "tile")} = +{value}.";
                }
                case ParchmentRule.PerCity:
                {
                    int n = grid.GetOwnedTiles(actorNumber).Count(t => t.Building == BuildingKind.City);
                    return $"Right now: {Plural(n, GameLexicon.CityName.ToLower())} = +{value}.";
                }
                default:
                    return null;
            }
        }

        private static int CountResourceTiles(int actorNumber, ResourceType resource, IGridService grid)
        {
            if (resource == ResourceType.None) return 0;
            return grid.GetOwnedTiles(actorNumber)
                       .Count(t => t.BaseResource == resource || t.AddedResource == resource);
        }
    }
}
