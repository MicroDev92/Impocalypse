using System.Collections.Generic;
using UnityEngine;

namespace Cards
{
    /// <summary>
    /// Builds a shuffled deck of territory and city cards for the game.
    /// Territory: one card per playable tile (100 tiles).
    /// City: 12x Str1 + 6x Str2 + 3x Str3 = 21 city cards.
    /// Total: 188 cards (100 territory + 88 non-territory).
    /// </summary>
    public static class DeckBuilder
    {
        public static List<CardData> BuildDeck(IGridService gridService, int playerCount = 4)
        {
            var deck = new List<CardData>();

            // Territory cards: one per playable tile
            var coords = gridService.GetAllPlayableCoords();
            foreach (var coord in coords)
            {
                deck.Add(CardData.Territory(coord));
            }

            // City cards
            for (int i = 0; i < 12; i++)
                deck.Add(CardData.City(CityStrength.Strength1));
            for (int i = 0; i < 6; i++)
                deck.Add(CardData.City(CityStrength.Strength2));
            for (int i = 0; i < 3; i++)
                deck.Add(CardData.City(CityStrength.Strength3));

            // Farm family
            // Common Farms: add a basic resource to a resource-LESS tile
            for (int i = 0; i < 4; i++) deck.Add(CardData.CommonFarm(ResourceType.Wood));
            for (int i = 0; i < 4; i++) deck.Add(CardData.CommonFarm(ResourceType.Carrot));
            for (int i = 0; i < 4; i++) deck.Add(CardData.CommonFarm(ResourceType.Fish));
            // Special Farms: add a luxury resource on a matching RESOURCE tile
            deck.Add(CardData.SpecialFarm(ResourceType.Special_A, TileData.TileType.Wood));
            deck.Add(CardData.SpecialFarm(ResourceType.Special_B, TileData.TileType.Carrot));
            deck.Add(CardData.SpecialFarm(ResourceType.Special_C, TileData.TileType.Water)); // Ectoplasm farm sits on the Styx
            // Markets: wildcard common (player's choice at scoring)
            for (int i = 0; i < 3; i++) deck.Add(CardData.Market());

            // Camps: claim any empty territory. Priority 1 (highest) to 6 (lowest)
            // breaks ties when several players camp in the same build phase.
            for (int p = 1; p <= 6; p++) deck.Add(CardData.Camp(p));

            // Sky Towers: link two territories in different fiefs as adjacent
            for (int i = 0; i < 3; i++) deck.Add(CardData.SkyTower());

            // Provisions: draw 2 cards from the deck and play them immediately
            for (int i = 0; i < 3; i++) deck.Add(CardData.Provisions());

            // Parchments: secret end-game scoring, revealed only at the end.
            //
            // The COUNT matters as much as the contents. Hand size is derived from the
            // deck (deckSize / players / rounds, floored to a multiple of picksPerRound),
            // so a short deck silently deals short hands: with the old greybox set of 8
            // the deck came to 159, and four-player games were dealt 8 cards instead of
            // the 10 the config asks for. At 37 - Bunny Kingdom's parchment count, the
            // only category where this deck was short of it - the deck reaches 188 and
            // the formula lands exactly on 10 / 12 / 12 for 4 / 3 / 2 players.
            //
            // PerFief and LargestFief deliberately pull against each other: one rewards
            // spreading into many domains, the other pouring everything into one.

            // ---- Parchments: the Seven Sins (2026-12-04) ----
            // Playtest 3: 28 pacts, mostly duplicates that stacked (+2,+2,+3 Cinders on
            // 15 tiles = 105; one player scored 182 from pacts). Now every pact is
            // unique and none is worth much more than ~20 (PactInfo describes them,
            // ParchmentEvaluator scores them). Still 37 parchments in all: hand size
            // is derived from the deck.

            // Treasures: flat points, rarer the more they are worth. 14 cards.
            foreach (int amount in new[] { 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 4, 4, 5, 6 })
                deck.Add(CardData.Parchment(ParchmentRule.Treasure, amount));

            // The sins, two each (14).
            deck.Add(CardData.Parchment(ParchmentRule.DistinctResources, 3));   // Greed
            deck.Add(CardData.Parchment(ParchmentRule.PerLuxury, 6));           // Hoard
            deck.Add(CardData.Parchment(ParchmentRule.LargestFief, 1));         // Gluttony
            deck.Add(CardData.Parchment(ParchmentRule.TileThreshold, 12));      // Insatiable
            deck.Add(CardData.Parchment(ParchmentRule.PerStrongCity, 4));       // Pride
            deck.Add(CardData.Parchment(ParchmentRule.StrengthThreshold, 12));  // Vanity
            deck.Add(CardData.Parchment(ParchmentRule.PerBarren, 1));           // Sloth
            deck.Add(CardData.Parchment(ParchmentRule.SingleTileDomains, 3));   // Lethargy
            deck.Add(CardData.Parchment(ParchmentRule.BlightedOpponents, 3));   // Wrath
            deck.Add(CardData.Parchment(ParchmentRule.PerCamp, 4));             // Raider
            deck.Add(CardData.Parchment(ParchmentRule.Borders, 1));             // Envy
            deck.Add(CardData.Parchment(ParchmentRule.OutTile, 6));             // Covet
            deck.Add(CardData.Parchment(ParchmentRule.PerHellgate, 5));         // Lust
            deck.Add(CardData.Parchment(ParchmentRule.StyxDomains, 3));         // Temptation

            // Resource pacts, one each (6): +1 per common tile, +4 per luxury
            // (exactly one Refinery exists per luxury: 0 or 4, a gamble).
            deck.Add(CardData.Parchment(ParchmentRule.PerResource, 1, ResourceType.Wood));
            deck.Add(CardData.Parchment(ParchmentRule.PerResource, 1, ResourceType.Fish));
            deck.Add(CardData.Parchment(ParchmentRule.PerResource, 1, ResourceType.Carrot));
            deck.Add(CardData.Parchment(ParchmentRule.PerResource, 4, ResourceType.Special_A));
            deck.Add(CardData.Parchment(ParchmentRule.PerResource, 4, ResourceType.Special_B));
            deck.Add(CardData.Parchment(ParchmentRule.PerResource, 4, ResourceType.Special_C));

            // Devil's bargains (3): big, with a price that can take them below zero.
            deck.Add(CardData.Parchment(ParchmentRule.BloodContract, 18));
            deck.Add(CardData.Parchment(ParchmentRule.SoulMortgage, 20));
            deck.Add(CardData.Parchment(ParchmentRule.InfernalLease, 15));

            // Blight, the take-that card: 2 copies for two or three players, 3 for
            // four. Hands are derived from the deck, but two or three more cards
            // change no hand size (it floors to a multiple of the picks per round).
            int blights = playerCount >= 4 ? 3 : 2;
            for (int i = 0; i < blights; i++) deck.Add(CardData.Blight());

            Shuffle(deck);

            Debug.Log($"[DeckBuilder] Built deck: {coords.Length} territory + 21 city + 18 farm + 6 camp + 3 skytower + 3 provisions + 37 parchment + {blights} blight = {deck.Count} total");
            return deck;
        }

        /// <summary>
        /// Fisher-Yates shuffle.
        /// </summary>
        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
