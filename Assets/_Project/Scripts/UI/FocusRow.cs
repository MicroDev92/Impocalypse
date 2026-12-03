using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Makes a sidebar row a board-focus target: tapping it lights up its tiles
    /// (see <see cref="BoardFocus"/>), and the row is tinted while it is the
    /// active focus. Rows are rebuilt often, so each one carries its own key and
    /// looks up its own state instead of the list tracking which row is "on".
    /// </summary>
    public class FocusRow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        // Hovering a row previews its tiles; clicking pins them until clicked
        // again. Only one row can be pinned, and a pinned focus is never
        // replaced by a hover.
        private static string _pinned;
        private Func<IEnumerable<TileData>> _tiles;
        private bool _hovering;
        private static readonly Color ActiveTint = new(1f, 0.83f, 0.42f, 0.20f);

        private string _key;
        private Image _background;

        public static void Attach(RectTransform row, string key, Func<IEnumerable<TileData>> tiles)
        {
            if (row == null || string.IsNullOrEmpty(key) || tiles == null) return;

            // Invisible until active, but always a raycast target so the row can be tapped.
            var background = row.gameObject.AddComponent<Image>();
            background.color = Color.clear;

            var button = row.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var focus = row.gameObject.AddComponent<FocusRow>();
            button.onClick.AddListener(focus.OnClick);
            focus._key = key;
            focus._tiles = tiles;
            focus._background = background;
            focus.Refresh();
        }

        private void OnEnable() => BoardFocus.Changed += Refresh;

        private void OnDisable()
        {
            BoardFocus.Changed -= Refresh;
            if (_hovering && _pinned != _key && BoardFocus.IsActive(_key)) BoardFocus.Clear(sound: false);
            _hovering = false;
        }

        private void OnClick()
        {
            if (_pinned == _key && BoardFocus.IsActive(_key))
            {
                _pinned = null;
                BoardFocus.Clear();
                return;
            }
            _pinned = _key;
            BoardFocus.Show(_key, _tiles);
        }

        public void OnPointerEnter(PointerEventData _)
        {
            _hovering = true;
            bool pinnedElsewhere = _pinned != null && BoardFocus.IsActive(_pinned) && _pinned != _key;
            if (!pinnedElsewhere && !BoardFocus.IsActive(_key)) BoardFocus.Show(_key, _tiles, sound: false);
        }

        public void OnPointerExit(PointerEventData _)
        {
            _hovering = false;
            if (_pinned != _key && BoardFocus.IsActive(_key)) BoardFocus.Clear(sound: false);
        }

        private void Refresh()
        {
            if (_background != null)
                _background.color = BoardFocus.IsActive(_key) ? ActiveTint : Color.clear;
        }
    }
}
