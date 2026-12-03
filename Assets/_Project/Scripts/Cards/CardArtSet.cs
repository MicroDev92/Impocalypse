using UnityEngine;

namespace Cards
{
    /// <summary>
    /// The art used to illustrate a card face. Shared by the draft hand and the
    /// construction buttons so the mapping from card type to sprite lives in one
    /// place - a Hellgate must not look like one thing in hand and another while
    /// building.
    ///
    /// Territory cards are deliberately absent: they draw their own tile's terrain
    /// sprite, so board and card can never disagree.
    /// </summary>
    [System.Serializable]
    public class CardArtSet
    {
        [Tooltip("Strength 3: the full keep. Also the fallback for the two below.")]
        public Sprite citadel;
        [Tooltip("Strength 1: a lone tower.")]
        public Sprite citadel1;
        [Tooltip("Strength 2: two towers.")]
        public Sprite citadel2;
        [Tooltip("Old common-farm art; fallback when Altar is empty.")]
        public Sprite farm;
        [Tooltip("Old bazaar art; no longer used (the bazaar is an Altar of any resource).")]
        public Sprite bazaar;
        [Tooltip("Altar: the common farm and the any-resource one (playtest 3).")]
        public Sprite altar;
        [Tooltip("Refinery: the luxury farm.")]
        public Sprite refinery;
        public Sprite warcamp;
        public Sprite hellgate;
        public Sprite pact;
        public Sprite provisions;
        [Tooltip("Optional: when empty, the Blight icon from the UI icon set is used.")]
        public Sprite blight;

        /// <summary>Art for a card, or null when the card has none (e.g. territories).</summary>
        public Sprite SpriteFor(CardData card)
        {
            if (card == null) return null;
            if (card.IsCity)
            {
                // Same rule as the board marker: one tower per point of strength.
                Sprite byStrength = (int)card.Strength switch { 1 => citadel1, 2 => citadel2, _ => citadel };
                return byStrength != null ? byStrength : citadel;
            }
            if (card.IsFarm)
            {
                if (card.Farm == FarmKind.Special && refinery != null) return refinery;
                return altar != null ? altar : farm;
            }
            if (card.IsCamp) return warcamp;
            if (card.IsSkyTower) return hellgate;
            // Treasures are not pacts and must not look like one: each has its own
            // item picture from the UI icon set.
            if (card.IsTreasure)
            {
                var item = UI.UIIconSet.Instance != null ? UI.UIIconSet.Instance.Treasure(card.Amount) : null;
                if (item != null) return item;
            }
            // Every pact keeps the same, recognisable pact art; what it counts
            // is in the formula under it ("+2 / [icon]", see Card).
            if (card.IsParchment) return pact;
            if (card.IsProvisions) return provisions;
            if (card.IsBlight) return blight != null ? blight : UI.UIIconSet.Instance?.blight;
            return null;
        }

        /// <summary>The icon of what a pact counts: a resource, a domain, a tile or a citadel.</summary>
        public static Sprite PactSubject(CardData card)
        {
            var icons = UI.UIIconSet.Instance;
            if (icons == null || card == null) return null;
            return card.Rule switch
            {
                ParchmentRule.PerResource => icons.Resource(card.Resource),
                ParchmentRule.PerFief => icons.domain,
                ParchmentRule.LargestFief => icons.tile,
                ParchmentRule.PerCity => icons.strength,
                _ => null
            };
        }

        // ---- Resource colours ----
        // One colour per resource, used on card bands so a player can tell at a
        // glance which cards feed the same thing. A luxury takes the colour of the
        // terrain it is refined on (Hellfire on a Cinder Mine, and so on).
        public static readonly Color Cinders = new(0xF0 / 255f, 0x7A / 255f, 0x2A / 255f);
        public static readonly Color Souls = new(0x3F / 255f, 0xB7 / 255f, 0x9F / 255f);
        public static readonly Color Heartbeets = new(0xA8 / 255f, 0x26 / 255f, 0x4A / 255f);

        public static Color? ResourceColor(ResourceType r) => r switch
        {
            ResourceType.Wood or ResourceType.Special_A => Cinders,
            ResourceType.Fish or ResourceType.Special_C => Souls,
            ResourceType.Carrot or ResourceType.Special_B => Heartbeets,
            _ => null
        };

        /// <summary>
        /// The band colour for a card, or null for cards that are not about one
        /// resource. Territories use their tile's resource.
        /// </summary>
        public static Color? BandColor(CardData card, TileData tile)
        {
            if (card == null) return null;
            if (card.IsTerritory) return tile != null ? ResourceColor(tile.BaseResource) : null;
            if (card.IsFarm && card.Farm != FarmKind.Market) return ResourceColor(card.Resource);
            if (card.IsParchment && card.Rule == ParchmentRule.PerResource) return ResourceColor(card.Resource);
            return null;
        }
    }
}
