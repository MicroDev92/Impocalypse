using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// A row of tabs built in code, in the sidebar style (chip sprite, display
    /// font). Used by both sidebars: playtest 3 found them cluttered, so each now
    /// shows one list at a time with the others a tap away.
    /// </summary>
    public sealed class TabStrip
    {
        private static readonly Color IdleBody = new(0.24f, 0.17f, 0.14f, 1f);
        private static readonly Color ActiveBody = new(0.62f, 0.30f, 0.11f, 1f);

        private readonly List<Image> _bodies = new();
        private readonly List<TMP_Text> _labels = new();

        public RectTransform Rect { get; private set; }
        public int Selected { get; private set; } = -1;

        public static TabStrip Create(RectTransform parent, string name, string[] labels, Action<int> onClick)
        {
            var strip = new TabStrip();
            var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            strip.Rect = (RectTransform)go.transform;
            strip.Rect.SetParent(parent, false);

            var layout = go.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 4f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            var icons = UIIconSet.Instance;
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                var tab = new GameObject("Tab", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                tab.transform.SetParent(go.transform, false);
                tab.GetComponent<LayoutElement>().flexibleWidth = 1f;

                var body = tab.GetComponent<Image>();
                if (icons != null && icons.chip != null)
                {
                    body.sprite = icons.chip;
                    body.type = Image.Type.Sliced;
                }
                body.color = IdleBody;

                var button = tab.GetComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() =>
                {
                    if (strip.Selected != index) Audio.Sfx.Play("hover");
                    onClick(index);
                });

                var textGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                var textRect = (RectTransform)textGo.transform;
                textRect.SetParent(tab.transform, false);
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = new Vector2(4f, 2f);
                textRect.offsetMax = new Vector2(-4f, -2f);

                var label = textGo.GetComponent<TextMeshProUGUI>();
                if (icons != null && icons.displayFont != null) label.font = icons.displayFont;
                label.text = labels[i];
                label.enableAutoSizing = true;
                label.fontSizeMax = 18f;
                label.fontSizeMin = 11f;
                label.alignment = TextAlignmentOptions.Center;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.raycastTarget = false;

                strip._bodies.Add(body);
                strip._labels.Add(label);
            }
            return strip;
        }

        /// <summary>Paints tab <paramref name="index"/> as the open one. Showing the panel is the caller's job.</summary>
        public void Select(int index)
        {
            Selected = index;
            for (int i = 0; i < _bodies.Count; i++)
            {
                bool on = i == index;
                _bodies[i].color = on ? ActiveBody : IdleBody;
                _labels[i].color = on ? IconRow.Bright : IconRow.Soft;
            }
        }

        public void SetLabel(int index, string text)
        {
            if (index >= 0 && index < _labels.Count && _labels[index].text != text)
                _labels[index].text = text;
        }
    }
}
