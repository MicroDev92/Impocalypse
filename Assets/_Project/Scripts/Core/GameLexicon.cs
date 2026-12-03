using Cards;

/// <summary>
/// Single source of truth for every player-facing name in Impocalypse.
/// Code keeps its internal (greybox/Bunny-Kingdom-era) identifiers - enums and fields
/// never rename, because that breaks scene serialization and buys players nothing.
/// All UI reads display names from here, which also makes future localization trivial.
/// </summary>
public static class GameLexicon
{
    // ---- Meta terms ----
    public const string ScoreName = "Infamy";       // victory points
    public const string FiefName = "Domain";        // a connected group of owned tiles
    public const string ParchmentName = "Pact";     // secret end-game scoring card

    // ---- Resources (internal id -> display name) ----
    public static string Resource(ResourceType r) => r switch
    {
        ResourceType.Wood => "Cinders",
        ResourceType.Carrot => "Heartbeets",
        ResourceType.Fish => "Souls",
        ResourceType.Special_A => "Hellfire",
        ResourceType.Special_B => "Bloodwine",
        ResourceType.Special_C => "Ectoplasm",
        ResourceType.WildcardCommon => "Any resource",
        _ => ""
    };

    /// <summary>
    /// Resource name for a card face, where the budget is roughly ten characters.
    /// Only the wildcard needs shortening; the inspector panel still says it in full.
    /// </summary>
    public static string ResourceShort(ResourceType r) =>
        r == ResourceType.WildcardCommon ? "Any" : Resource(r);

    // ---- Terrains ----
    public static string Terrain(TileData.TileType t) => t switch
    {
        TileData.TileType.Plains => "Ashlands",
        TileData.TileType.Grass => "Ashlands",
        TileData.TileType.Water => "The Styx",
        TileData.TileType.Fish => "The Styx",
        TileData.TileType.Wood => "Cinder Mine",
        TileData.TileType.Carrot => "Heartbeet Patch",
        TileData.TileType.Mountain => "Brimstone Peaks",
        _ => t.ToString()
    };

    /// <summary>Short terrain names for tight spaces (card labels, buttons).</summary>
    public static string TerrainShort(TileData.TileType t) => t switch
    {
        TileData.TileType.Plains => "Ashlands",
        TileData.TileType.Grass => "Ashlands",
        TileData.TileType.Water => "Styx",
        TileData.TileType.Fish => "Styx",
        TileData.TileType.Wood => "Mine",
        TileData.TileType.Carrot => "Patch",
        TileData.TileType.Mountain => "Peaks",
        _ => t.ToString()
    };

    // ---- Buildings ----
    public static string Building(BuildingKind b) => b switch
    {
        BuildingKind.City => "Citadel",
        BuildingKind.CommonFarm => AltarName,
        BuildingKind.SpecialFarm => "Refinery",
        BuildingKind.Market => AltarName,
        BuildingKind.Camp => "Warcamp",
        _ => ""
    };

    // ---- Card rules text ----

    /// <summary>
    /// The card's display name for the inspector panel.
    /// </summary>
    public static string CardName(CardData card)
    {
        if (card == null) return "";
        if (card.IsTerritory) return $"Territory {card.Coordinate}";
        if (card.IsCity) return $"{CityName} (Strength {(int)card.Strength})";
        if (card.IsCamp) return $"{CampName} #{card.Amount}";
        if (card.IsSkyTower) return SkyTowerName;
        if (card.IsProvisions) return "Provisions";
        if (card.IsBlight) return BlightName;
        if (card.IsParchment)
        {
            // The same thing the card in hand says, written out in full.
            return card.Rule switch
            {
                ParchmentRule.Treasure => $"{TreasureName(card.Amount)}: +{card.Amount}",
                ParchmentRule.PerResource => $"{ParchmentName}: +{card.Amount} per {Resource(card.Resource)}",
                ParchmentRule.PerFief => $"{ParchmentName}: +{card.Amount} per {FiefName}",
                ParchmentRule.LargestFief => $"{ParchmentName}: +{card.Amount} per tile, biggest {FiefName}",
                ParchmentRule.PerCity => $"{ParchmentName}: +{card.Amount} per {CityName}",
                _ => ParchmentName
            };
        }
        if (card.IsFarm)
        {
            return card.Farm switch
            {
                FarmKind.Market => $"{AltarName}: any resource",
                FarmKind.Special => $"Refinery: {Resource(card.Resource)}",
                _ => $"{AltarName}: {Resource(card.Resource)}"
            };
        }
        return card.ToString();
    }

    /// <summary>
    /// Full rules text for a card. Cards in hand are far too small to carry this,
    /// so it lives in the inspector panel (hover a card to read it) - that's where
    /// a new player finds out what a Hellgate is or where a Refinery may go.
    /// </summary>
    public static string CardDescription(CardData card)
    {
        if (card == null) return "";

        if (card.IsTerritory)
            return "Claim this tile. Connected tiles you own form a Domain, which scores Strength x Wealth at the end of each round.";

        if (card.IsCity)
        {
            string extra = card.Strength == CityStrength.Strength3
                ? $" Strength 3 citadels can only be built on {TerrainShort(TileData.TileType.Mountain)}."
                : "";
            return $"Build on a tile you own. Adds {(int)card.Strength} Strength to that Domain.{extra}";
        }

        if (card.IsCamp)
            return $"Claim any empty tile, even one you have no card for. The claim is provisional: whoever plays that tile's real Territory card evicts you. Lower numbers resolve first (#{card.Amount}).";

        if (card.IsSkyTower)
            return "Build on two tiles you own in different Domains. The two Domains merge into one, however far apart they are.";

        if (card.IsProvisions)
            return "Resolves immediately when picked: draw 2 cards from the deck and play them at once.";

        if (card.IsBlight)
            return $"Play in the build phase on any 2x2 block of tiles, yours included. Those tiles produce no resource at this round's scoring, then recover. A {CityName} shields its own tile and the tiles next to it. Price: you lose half of what the hardest-hit opponent loses, rounded up. Can be kept for a later round."; 

        if (card.IsFarm)
        {
            return card.Farm switch
            {
                FarmKind.Market => $"Build on an owned tile that produces nothing. Conjures whichever common resource ({Resource(ResourceType.Wood)}, {Resource(ResourceType.Fish)} or {Resource(ResourceType.Carrot)}) its Domain is missing - nothing, if it already has all three.",
                FarmKind.Special => $"Build on an owned {TerrainShort(card.AllowedTerrain)} tile. Refines it into {Resource(card.Resource)}, a luxury, added to that Domain. Luxuries count toward Wealth like any other resource.",
                _ => $"Build on an owned tile that produces nothing. Conjures {Resource(card.Resource)} there, adding it to that Domain."
            };
        }

        if (card.IsParchment)
        {
            // What it does first, when second. (It used to lead with "Kept secret
            // until the end of the game", the least useful part.) The info panel adds
            // what a pact is worth right now - see ParchmentEvaluator.Progress.
            const string when = "Scored once, at the end of the game. The other players can't see it.";
            return card.Rule switch
            {
                ParchmentRule.Treasure => $"+{card.Amount} {ScoreName} at the end of the game. {TreasureFlavor(card.Amount)}\nThe other players can't see it.",
                // A luxury only ever comes from a Refinery, so "tiles (farms count too)" was wrong for it.
                ParchmentRule.PerResource => ResourceTypes.IsSpecial(card.Resource)
                    ? $"+{card.Amount} {ScoreName} for every {Resource(card.Resource)} you own (each {Building(BuildingKind.SpecialFarm)} makes one).\n{when}"
                    : $"+{card.Amount} {ScoreName} for every {Resource(card.Resource)} tile you own ({AltarName}s count too).\n{when}",
                ParchmentRule.PerFief => $"+{card.Amount} {ScoreName} for every {FiefName} you control.\n{when}",
                ParchmentRule.LargestFief => $"+{card.Amount} {ScoreName} for every tile in your biggest {FiefName}.\n{when}",
                ParchmentRule.PerCity => $"+{card.Amount} {ScoreName} for every {CityName} you build.\n{when}",
                _ => $"A secret pact. {when}"
            };
        }

        return "";
    }

    public const string CityName = "Citadel";
    public const string SkyTowerName = "Hellgate";
    public const string CampName = "Warcamp";
    // The bazaar became an Altar of any resource (playtest 3: one name fewer).
    public const string AltarName = "Altar";
    public const string MarketName = AltarName;
    public const string BlightName = "Blight";

    // ---- Treasures ----
    // Each Treasure value is its own item, rarer the more it is worth (DeckBuilder).

    public static string TreasureName(int amount) => amount switch
    {
        1 => "Gold Teeth",
        2 => "Spare Ribs",
        3 => "Charon's Coin",
        4 => "Sin Tax",
        5 => "Bone China",
        6 => "Precious Bane",
        _ => "Treasure"
    };

    /// <summary>One line of flavour for the info panel.</summary>
    public static string TreasureFlavor(int amount) => amount switch
    {
        1 => "Pried loose from the grins of the damned.",
        2 => "Found all over Hell. There is always another rib to spare.",
        3 => "The ferryman's fare across the Styx - kept instead of paid.",
        4 => "Every sin is taxed. This is a refund.",
        5 => "Delicate, priceless, and made of someone.",
        6 => "Hell's own gold, dug from its soil. Everyone wants it; it ruins them all.",
        _ => ""
    };
}
