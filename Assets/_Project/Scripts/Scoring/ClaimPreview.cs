using System.Collections.Generic;
using System.Linq;

namespace Scoring
{
    /// <summary>
    /// "What would claiming this tile do for me?" - answered without touching the
    /// board, for the draft preview on territory cards.
    ///
    /// The number shown is this round's domain score with the tile against without
    /// it, using the citadels already standing. Early in a round that is often +0,
    /// because a domain scores strength x wealth and strength only comes from
    /// citadels; the preview says so instead of pretending the tile is worthless.
    /// </summary>
    public sealed class ClaimPreview
    {
        /// <summary>The domain the tile would end up in.</summary>
        public Fief Domain { get; private set; }

        /// <summary>How many of the player's existing domains the tile touches (2+ = it joins them).</summary>
        public int DomainsJoined { get; private set; }

        /// <summary>Change in this round's domain score.</summary>
        public int Gain { get; private set; }

        /// <summary>Wealth the resulting domain gains over the best domain it grows from.</summary>
        public int WealthGain { get; private set; }

        /// <summary>The tile already belongs to someone else (a warcamp it would evict).</summary>
        public int EvictsActor { get; private set; }

        public static ClaimPreview For(int actorNumber, string coord, IGridService grid)
        {
            var tile = grid?.GetTileByCoord(coord);
            if (tile == null) return null;
            if (tile.IsOwnedBy(actorNumber)) return null;   // nothing to gain, it is already yours

            var before = FiefCalculator.CalculateFiefs(actorNumber, grid);
            var after = FiefCalculator.CalculateFiefs(actorNumber, grid, tile);

            var domain = after.FirstOrDefault(f => f.Tiles.Contains(tile));
            var touched = before.Where(f => domain != null && f.Tiles.Any(domain.Tiles.Contains)).ToList();

            return new ClaimPreview
            {
                Domain = domain,
                DomainsJoined = touched.Count,
                Gain = after.Sum(f => f.Score) - before.Sum(f => f.Score),
                WealthGain = domain == null ? 0 : domain.Wealth - (touched.Count > 0 ? touched.Max(f => f.Wealth) : 0),
                EvictsActor = tile.IsOwned ? tile.OwnerActorNumber : 0,
            };
        }

        /// <summary>One or two short lines for the info panel, in TMP rich text.</summary>
        public string Describe()
        {
            if (Domain == null) return string.Empty;

            string where = DomainsJoined switch
            {
                0 => "Starts a new domain",
                1 => "Grows a domain",
                _ => $"Joins {DomainsJoined} domains"
            };

            int size = Domain.Tiles.Count;
            string sum = $"{size} tile{(size == 1 ? "" : "s")}, {Domain.Strength} x {Domain.Wealth} = {Domain.Score}";
            string gain = Gain > 0 ? $"<color=#F28C26>+{Gain}</color> this round" : "+0 this round";

            string note = "";
            if (Domain.Strength == 0)
                note = WealthGain > 0
                    ? $"\nAdds a resource (wealth {Domain.Wealth}). Scores once a citadel stands here."
                    : "\nScores nothing until a citadel stands in this domain.";
            else if (Gain == 0 && WealthGain == 0)
                note = "\nNo new resource for this domain.";

            return $"<b>If you claim it:</b> {where}\n{sum}  ({gain}){note}";
        }
    }
}
