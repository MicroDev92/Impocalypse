namespace Cards
{
    /// <summary>
    /// How a Parchment scores at the end of the game.
    ///  - Treasure: flat Amount points, unconditional.
    ///  - The Mission rules score conditionally against the player's final board.
    ///
    /// Greybox set — extend with more mission types (and cross-player "most of X"
    /// comparisons) later. Each rule uses CardData.Amount as its points/per-unit value
    /// and CardData.Resource where a resource is relevant.
    /// </summary>
    public enum ParchmentRule
    {
        None = 0,
        Treasure,        // Amount points, flat
        PerResource,     // Amount points per owned tile producing Resource
        PerFief,         // Amount points per fief you own
        LargestFief,     // Amount points per tile in your largest fief
        PerCity,         // Amount points per city you own

        // ---- The Seven Sins (2026-12-04). Appended, never reordered: the int
        // value travels in the serialized card ("P:rule:amount:resource").
        DistinctResources,   // Greed:      Amount per distinct resource you produce
        PerLuxury,           // Hoard:      Amount per luxury you own
        TileThreshold,       // Insatiable: Amount if you own 25+ tiles
        PerStrongCity,       // Pride:      Amount per Strength-3 citadel
        StrengthThreshold,   // Vanity:     Amount if one domain has Strength 6+
        PerBarren,           // Sloth:      Amount per own tile with no resource and no building
        SingleTileDomains,   // Lethargy:   Amount per domain of exactly one tile
        BlightedOpponents,   // Wrath:      Amount per opponent tile you blighted
        PerCamp,             // Raider:     Amount per Warcamp tile held at the end
        Borders,             // Envy:       Amount per own tile next to an opponent's
        OutTile,             // Covet:      Amount per opponent you own more tiles than
        PerHellgate,         // Lust:       Amount per Hellgate you built
        StyxDomains,         // Temptation: Amount per domain on or beside the Styx
        BloodContract,       // Amount, minus 3 per domain without a citadel
        SoulMortgage,        // Amount, minus 2 per Souls tile
        InfernalLease        // Amount, minus 1 per tile outside your biggest domain
    }
}
