using System.Collections.Generic;
using UnityEngine;

namespace Cards
{
    /// <summary>The sin a pact belongs to (2026-12-04): its family on the card face.</summary>
    public enum Sin { None, Greed, Gluttony, Pride, Sloth, Wrath, Envy, Lust, Bargain, Resource }

    /// <summary>
    /// Everything a player reads about a pact: its name, a line of flavour, the
    /// rule in words, its seal (card art) and its word-free formula.
    ///
    /// Playtest 3: 28 mostly duplicate pacts stacked into 182 points. The set is
    /// now unique pacts grouped under the Seven Sins (plus resource pacts and the
    /// devil's bargains), each worth up to about 20. Scoring lives in
    /// Scoring.ParchmentEvaluator; this class only describes.
    /// </summary>
    public static class PactInfo
    {
        // Thresholds, here so the text and the scoring cannot disagree.
        public const int InsatiableTiles = 25;
        public const int VanityStrength = 6;
        public const int BloodContractPrice = 3;
        public const int SoulMortgagePrice = 2;
        public const int InfernalLeasePrice = 1;

        public static Sin SinOf(CardData p)
        {
            if (p == null || !p.IsParchment) return Sin.None;
            return p.Rule switch
            {
                ParchmentRule.DistinctResources or ParchmentRule.PerLuxury => Sin.Greed,
                ParchmentRule.LargestFief or ParchmentRule.TileThreshold => Sin.Gluttony,
                ParchmentRule.PerStrongCity or ParchmentRule.StrengthThreshold or ParchmentRule.PerCity => Sin.Pride,
                ParchmentRule.PerBarren or ParchmentRule.SingleTileDomains => Sin.Sloth,
                ParchmentRule.BlightedOpponents or ParchmentRule.PerCamp => Sin.Wrath,
                ParchmentRule.Borders or ParchmentRule.OutTile => Sin.Envy,
                ParchmentRule.PerHellgate or ParchmentRule.StyxDomains or ParchmentRule.PerFief => Sin.Lust,
                ParchmentRule.BloodContract or ParchmentRule.SoulMortgage or ParchmentRule.InfernalLease => Sin.Bargain,
                ParchmentRule.PerResource => Sin.Resource,
                _ => Sin.None
            };
        }

        public static string Name(CardData p)
        {
            if (p == null) return "";
            return p.Rule switch
            {
                ParchmentRule.DistinctResources => "Greed",
                ParchmentRule.PerLuxury => "Hoard",
                ParchmentRule.LargestFief => "Gluttony",
                ParchmentRule.TileThreshold => "Insatiable",
                ParchmentRule.PerStrongCity => "Pride",
                ParchmentRule.StrengthThreshold => "Vanity",
                ParchmentRule.PerBarren => "Sloth",
                ParchmentRule.SingleTileDomains => "Lethargy",
                ParchmentRule.BlightedOpponents => "Wrath",
                ParchmentRule.PerCamp => "Raider",
                ParchmentRule.Borders => "Envy",
                ParchmentRule.OutTile => "Covet",
                ParchmentRule.PerHellgate => "Lust",
                ParchmentRule.StyxDomains => "Temptation",
                ParchmentRule.BloodContract => "Blood Contract",
                ParchmentRule.SoulMortgage => "Soul Mortgage",
                ParchmentRule.InfernalLease => "Infernal Lease",
                ParchmentRule.PerResource => p.Resource switch
                {
                    ResourceType.Wood => "Ash Eater",
                    ResourceType.Fish => "Soul Collector",
                    ResourceType.Carrot => "Heart Harvester",
                    _ => $"{GameLexicon.Resource(p.Resource)} Pact"
                },
                ParchmentRule.PerFief => "Domains",
                ParchmentRule.PerCity => "Citadels",
                _ => GameLexicon.ParchmentName
            };
        }

        public static string Flavor(CardData p)
        {
            if (p == null) return "";
            return p.Rule switch
            {
                ParchmentRule.DistinctResources => "More. Always more.",
                ParchmentRule.PerLuxury => "Hell's finest, locked away.",
                ParchmentRule.LargestFief => "One domain, fed without end.",
                ParchmentRule.TileThreshold => "There is never enough land.",
                ParchmentRule.PerStrongCity => "Towers taller than heaven.",
                ParchmentRule.StrengthThreshold => "Look upon my might and despair.",
                ParchmentRule.PerBarren => "Why build anything at all?",
                ParchmentRule.SingleTileDomains => "Too tired to join things up.",
                ParchmentRule.BlightedOpponents => "Let their fields wither.",
                ParchmentRule.PerCamp => "Take what isn't yours. Keep it.",
                ParchmentRule.Borders => "What they have, you want.",
                ParchmentRule.OutTile => "More than them. That is all.",
                ParchmentRule.PerHellgate => "A gate to every desire.",
                ParchmentRule.StyxDomains => "The river calls. Answer it.",
                ParchmentRule.BloodContract => "The devil always collects.",
                ParchmentRule.SoulMortgage => "Your souls, on credit.",
                ParchmentRule.InfernalLease => "Everything outside is rented.",
                ParchmentRule.PerResource => ResourceTypes.IsSpecial(p.Resource) ? "A rare thing, hoarded." : "A taste you can't give up.",
                _ => ""
            };
        }

        /// <summary>The rule in one sentence, for the info panel.</summary>
        public static string Rule(CardData p)
        {
            if (p == null) return "";
            string n = p.Amount.ToString();
            string res = GameLexicon.Resource(p.Resource);
            return p.Rule switch
            {
                ParchmentRule.DistinctResources => $"+{n} for every different resource your land produces (luxuries count, an Altar of any resource does not).",
                ParchmentRule.PerLuxury => $"+{n} for every luxury you own (each Refinery makes one).",
                ParchmentRule.LargestFief => $"+{n} for every tile in your biggest {GameLexicon.FiefName}.",
                ParchmentRule.TileThreshold => $"+{n} if you own {InsatiableTiles} tiles or more.",
                ParchmentRule.PerStrongCity => $"+{n} for every Strength 3 {GameLexicon.CityName}.",
                ParchmentRule.StrengthThreshold => $"+{n} if one of your {GameLexicon.FiefName}s has Strength {VanityStrength} or more.",
                ParchmentRule.PerBarren => $"+{n} for every tile you own that has no resource and no building.",
                ParchmentRule.SingleTileDomains => $"+{n} for every {GameLexicon.FiefName} of exactly one tile.",
                ParchmentRule.BlightedOpponents => $"+{n} for every opponent's tile you hit with a {GameLexicon.BlightName}.",
                ParchmentRule.PerCamp => $"+{n} for every {GameLexicon.CampName} tile you still hold.",
                ParchmentRule.Borders => $"+{n} for every tile you own that touches an opponent's tile.",
                ParchmentRule.OutTile => $"+{n} for every opponent who owns fewer tiles than you.",
                ParchmentRule.PerHellgate => $"+{n} for every {GameLexicon.SkyTowerName} you built.",
                ParchmentRule.StyxDomains => $"+{n} for every {GameLexicon.FiefName} on or beside the Styx.",
                ParchmentRule.BloodContract => $"+{n}, minus {BloodContractPrice} for every {GameLexicon.FiefName} without a {GameLexicon.CityName}.",
                ParchmentRule.SoulMortgage => $"+{n}, minus {SoulMortgagePrice} for every {GameLexicon.Resource(ResourceType.Fish)} tile you own.",
                ParchmentRule.InfernalLease => $"+{n}, minus {InfernalLeasePrice} for every tile outside your biggest {GameLexicon.FiefName}.",
                ParchmentRule.PerResource => ResourceTypes.IsSpecial(p.Resource)
                    ? $"+{n} for every {res} you own (each Refinery makes one)."
                    : $"+{n} for every {res} tile you own ({GameLexicon.AltarName}s of {res} count too).",
                ParchmentRule.PerFief => $"+{n} for every {GameLexicon.FiefName} you control.",
                ParchmentRule.PerCity => $"+{n} for every {GameLexicon.CityName} you build.",
                _ => ""
            };
        }

        /// <summary>Resources/Pacts sprite name of the pact's seal.</summary>
        public static string ArtKey(CardData p)
        {
            var sin = SinOf(p);
            if (sin == Sin.Resource)
            {
                return p.Resource switch
                {
                    ResourceType.Wood => "pact_cinders",
                    ResourceType.Fish => "pact_souls",
                    ResourceType.Carrot => "pact_heartbeets",
                    ResourceType.Special_A => "pact_hellfire",
                    ResourceType.Special_B => "pact_bloodwine",
                    ResourceType.Special_C => "pact_ectoplasm",
                    _ => "pact_bargain"
                };
            }
            return sin == Sin.None ? null : "pact_" + sin.ToString().ToLowerInvariant();
        }

        /// <summary>
        /// The formula under the seal, as parts: text, or an icon key (see
        /// PactArt.Icon). "+3 / [any]", "25+ [tile] =12", "+18 -3 [domain]".
        /// </summary>
        public static List<(string text, string icon)> Formula(CardData p)
        {
            var f = new List<(string, string)>();
            if (p == null) return f;
            string n = $"+{p.Amount}";
            void Per(string icon) { f.Add((n, null)); f.Add(("/", null)); f.Add((null, icon)); }
            switch (p.Rule)
            {
                case ParchmentRule.DistinctResources: Per("any"); break;
                case ParchmentRule.PerLuxury: Per("luxury"); break;
                case ParchmentRule.LargestFief: Per("tile"); break;
                case ParchmentRule.TileThreshold: f.Add(($"{InsatiableTiles}+", null)); f.Add((null, "tile")); f.Add(($"={p.Amount}", null)); break;
                case ParchmentRule.PerStrongCity: Per("strength"); break;
                case ParchmentRule.StrengthThreshold: f.Add(($"{VanityStrength}+", null)); f.Add((null, "strength")); f.Add(($"={p.Amount}", null)); break;
                case ParchmentRule.PerBarren: Per("tile"); break;
                case ParchmentRule.SingleTileDomains: Per("domain"); break;
                case ParchmentRule.BlightedOpponents: Per("blight"); break;
                case ParchmentRule.PerCamp: Per("warcamp"); break;
                case ParchmentRule.Borders: Per("border"); break;
                case ParchmentRule.OutTile: Per("rival"); break;
                case ParchmentRule.PerHellgate: Per("hellgate"); break;
                case ParchmentRule.StyxDomains: Per("souls"); break;
                case ParchmentRule.BloodContract: f.Add((n, null)); f.Add(($"-{BloodContractPrice}", null)); f.Add((null, "domain")); break;
                case ParchmentRule.SoulMortgage: f.Add((n, null)); f.Add(($"-{SoulMortgagePrice}", null)); f.Add((null, "souls")); break;
                case ParchmentRule.InfernalLease: f.Add((n, null)); f.Add(($"-{InfernalLeasePrice}", null)); f.Add((null, "tile")); break;
                case ParchmentRule.PerResource: Per("res:" + (int)p.Resource); break;
                case ParchmentRule.PerFief: Per("domain"); break;
                case ParchmentRule.PerCity: Per("strength"); break;
            }
            return f;
        }
    }

    /// <summary>Loads pact seals and the formula icons that are not in the UI icon set.</summary>
    public static class PactArt
    {
        private static readonly Dictionary<string, Sprite> Cache = new();

        public static Sprite Seal(CardData p)
        {
            string key = PactInfo.ArtKey(p);
            return key != null ? Load(key) : null;
        }

        public static Sprite Icon(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            var icons = UI.UIIconSet.Instance;
            if (key.StartsWith("res:") && int.TryParse(key.Substring(4), out int r))
                return icons != null ? icons.Resource((ResourceType)r) : null;
            switch (key)
            {
                case "any": return icons?.anyResource;
                case "tile": return icons?.tile;
                case "domain": return icons?.domain;
                case "strength": return icons?.strength;
                case "souls": return icons?.souls;
                case "blight": return icons?.blight;
                case "luxury": return Load("icon_luxury");
                case "border": return Load("icon_border");
                case "rival": return Load("icon_rival");
                case "warcamp":
                case "hellgate":
                {
                    var art = Object.FindAnyObjectByType<Construction.ConstructionUIHandler>()?.CardArt;
                    if (art == null) return null;
                    return key == "warcamp" ? art.warcamp : art.hellgate;
                }
            }
            return null;
        }

        private static Sprite Load(string name)
        {
            if (Cache.TryGetValue(name, out var s) && s != null) return s;
            s = Resources.Load<Sprite>("Pacts/" + name);
            Cache[name] = s;
            return s;
        }
    }
}
