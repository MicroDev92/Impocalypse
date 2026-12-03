using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UI;

namespace Cards
{
    /// <summary>
    /// The word-free line under a card's art (playtest 3: too many names).
    ///   Pact      "+2 / [what it counts]"
    ///   Altar     "+ [resource]"   or "+ [any]" for the wildcard one
    ///   Refinery  "+ [luxury]"
    /// Shared by hand cards and the build bar, so both say the same thing. It
    /// replaces the card's text label; cards without a formula keep the label.
    /// </summary>
    public static class CardFormula
    {
        private const string RowName = "Formula";

        /// <summary>The icon a card's formula ends with, or null when the card has no formula.</summary>
        public static Sprite Subject(CardData card, out string lead)
        {
            lead = "+";
            var icons = UIIconSet.Instance;
            if (card == null || icons == null) return null;

            if (card.IsParchment && card.Rule != ParchmentRule.Treasure)
            {
                lead = $"+{card.Amount}";
                return CardArtSet.PactSubject(card);
            }
            if (card.IsFarm) return icons.Resource(card.Resource);   // WildcardCommon -> the any icon
            return null;
        }

        /// <summary>
        /// Shows the formula in place of <paramref name="label"/>, or restores the
        /// label when the card has none. <paramref name="suffix"/> (e.g. "x2") is
        /// appended for stacked build-bar buttons.
        /// </summary>
        public static void Apply(TMP_Text label, CardData card, string suffix = null)
        {
            if (label == null) return;
            // The row lives INSIDE the label, stretched over it: at deal time the
            // label is not laid out yet, so copying its position put the row in
            // the wrong place. As a child it follows the label wherever it goes.
            var parent = label.transform;
            var old = parent.Find(RowName);
            if (old != null) Object.Destroy(old.gameObject);

            var subject = Subject(card, out string lead);
            if (subject == null)
            {
                label.enabled = true;
                return;
            }

            var row = IconRow.Create(parent, 0f, 0f);
            row.name = RowName;
            row.anchorMin = Vector2.zero;
            row.anchorMax = Vector2.one;
            row.pivot = new Vector2(0.5f, 0.5f);
            // A little wider than the label: there are no words to wrap, and the
            // icon is what has to stay readable.
            row.offsetMin = new Vector2(-2f, 0f);
            row.offsetMax = new Vector2(2f, 0f);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            row.GetComponent<LayoutElement>().ignoreLayout = true;

            var color = label.color;
            bool pact = card.IsParchment;
            IconRow.Number(row, lead, color, pact ? 25f : 30f);
            if (pact) IconRow.Number(row, "/", color, 17f);
            IconRow.Icon(row, subject, pact ? 29f : 32f);
            if (!string.IsNullOrEmpty(suffix)) IconRow.Number(row, " " + suffix, color, 18f);

            label.enabled = false;
        }
    }
}
