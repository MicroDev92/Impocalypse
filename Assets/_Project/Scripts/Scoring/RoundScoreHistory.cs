using System.Collections.Generic;
using UnityEngine;

namespace Scoring
{
    /// <summary>
    /// Every player's score for each round of the current game (after any Blight
    /// price), so the final screen can show how the game was won, not only the
    /// totals. Each client records its own copy: every client scores the same board.
    /// </summary>
    public static class RoundScoreHistory
    {
        private static readonly Dictionary<int, List<int>> Rounds = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Rounds.Clear();

        /// <summary>Records one round. Round 1 starts a new game, so it clears the old one.</summary>
        public static void Record(int round, IReadOnlyDictionary<int, int> scores)
        {
            if (round <= 1) Rounds.Clear();
            foreach (var kv in scores)
            {
                if (!Rounds.TryGetValue(kv.Key, out var list)) Rounds[kv.Key] = list = new List<int>();
                while (list.Count < round - 1) list.Add(0);   // a player missing a round scored nothing in it
                if (list.Count >= round) list[round - 1] = kv.Value;
                else list.Add(kv.Value);
            }
        }

        /// <summary>The player's score per round so far (index 0 = round 1); empty if unknown.</summary>
        public static IReadOnlyList<int> For(int actor) =>
            Rounds.TryGetValue(actor, out var list) ? list : (IReadOnlyList<int>)System.Array.Empty<int>();
    }
}
