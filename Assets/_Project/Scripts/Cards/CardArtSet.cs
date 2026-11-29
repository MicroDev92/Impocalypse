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
        public Sprite farm;
        public Sprite bazaar;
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
            if (card.IsFarm) return card.Farm == FarmKind.Market ? bazaar : farm;
            if (card.IsCamp) return warcamp;
            if (card.IsSkyTower) return hellgate;
            // Treasures are not pacts and must not look like one: each has its own
            // item picture from the UI icon set.
            if (card.IsTreasure)
            {
                var item = UI.UIIconSet.Instance != null ? UI.UIIconSet.Instance.Treasure(card.Amount) : null;
                if (item != null) return item;
            }
            if (card.IsParchment) return pact;
            if (card.IsProvisions) return provisions;
            if (card.IsBlight) return blight != null ? blight : UI.UIIconSet.Instance?.blight;
            return null;
        }
    }
}
