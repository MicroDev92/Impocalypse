using System.Collections.Generic;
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

        /// <summary>The formula parts for a card (text or icon), or none when it has no formula.</summary>
        public static List<(string text, Sprite icon)> Parts(CardData card)
        {
            var parts = new List<(string, Sprite)>();
            if (card == null || UIIconSet.Instance == null) return parts;
            if (card.IsParchment && card.Rule != ParchmentRule.Treasure)
            {
                foreach (var (text, icon) in PactInfo.Formula(card))
                    parts.Add((text, icon != null ? PactArt.Icon(icon) : null));
            }
            else if (card.IsFarm)
            {
                parts.Add(("+", null));
                parts.Add((null, UIIconSet.Instance.Resource(card.Resource)));   // WildcardCommon -> the any icon
            }
            // A missing icon means the formula cannot be shown: fall back to the label.
            foreach (var p in parts) if (p.Item1 == null && p.Item2 == null) return new List<(string, Sprite)>();
            return parts;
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

            var parts = Parts(card);
            if (parts.Count == 0)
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
            if (pact)
            {
                // A cream strip behind the formula: pact cards are tinted, and the
                // numbers must stay as readable as on any other card.
                var strip = row.gameObject.AddComponent<Image>();
                var icons = UIIconSet.Instance;
                if (icons != null && icons.chip != null) { strip.sprite = icons.chip; strip.type = Image.Type.Sliced; }
                strip.color = new Color(0.97f, 0.91f, 0.77f, 1f);
                strip.raycastTarget = false;
                row.offsetMin = new Vector2(-4f, 2f);
                row.offsetMax = new Vector2(4f, -2f);
            }
            // Long formulas (bargains, thresholds) shrink to fit the card.
            int words = 0, iconsCount = 0;
            foreach (var p in parts) { if (p.text != null) words += p.text.Length; else iconsCount++; }
            int weight = words + iconsCount * 2;
            float k = weight > 6 ? 0.62f : weight > 5 ? 0.85f : 1f;
            foreach (var (text, icon) in parts)
            {
                if (icon != null) IconRow.Icon(row, icon, (pact ? 28f : 32f) * k);
                else IconRow.Number(row, text, color, (text == "/" ? 17f : (pact ? 24f : 30f)) * k);
            }
            if (!string.IsNullOrEmpty(suffix)) IconRow.Number(row, " " + suffix, color, 18f);

            label.enabled = false;
        }
    }
}
