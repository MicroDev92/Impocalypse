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
        // again. A hover always previews, even over a pinned row, and leaving
        // the row brings the pinned focus back. (It used to ignore hovers while
        // something was pinned, which read as the list locking up.)
        private static string _pinned;
        private static Func<IEnumerable<TileData>> _pinnedTiles;
        private static string _hoverKey;
        private static bool _watching;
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

        private void OnEnable()
        {
            BoardFocus.Changed += Refresh;
            if (!_watching)
            {
                // A focus started elsewhere (a player chip, a card) replaces the
                // pin, so leaving a row must not bring an old pin back.
                _watching = true;
                BoardFocus.Changed += () =>
                {
                    if (_pinned != null && !BoardFocus.IsActive(_pinned) && !BoardFocus.IsActive(_hoverKey))
                    {
                        _pinned = null;
                        _pinnedTiles = null;
                    }
                };
            }
        }

        private void OnDisable()
        {
            BoardFocus.Changed -= Refresh;
            if (_hovering) EndHover();
            _hovering = false;
        }

        private void OnClick()
        {
            if (_pinned == _key)
            {
                _pinned = null;
                _pinnedTiles = null;
                BoardFocus.Clear();
                return;
            }
            _pinned = _key;
            _pinnedTiles = _tiles;
            BoardFocus.Show(_key, _tiles);
        }

        public void OnPointerEnter(PointerEventData _)
        {
            _hovering = true;
            _hoverKey = _key;
            if (!BoardFocus.IsActive(_key)) BoardFocus.Show(_key, _tiles, sound: false);
        }

        public void OnPointerExit(PointerEventData _)
        {
            _hovering = false;
            EndHover();
        }

        /// <summary>Back to the pinned focus if there is one, otherwise to none.</summary>
        private void EndHover()
        {
            if (_hoverKey == _key) _hoverKey = null;
            if (_pinned == _key) return;
            if (_pinned != null && _pinnedTiles != null) BoardFocus.Show(_pinned, _pinnedTiles, sound: false);
            else if (BoardFocus.IsActive(_key)) BoardFocus.Clear(sound: false);
        }

        private void Refresh()
        {
            if (_background != null)
                _background.color = BoardFocus.IsActive(_key) ? ActiveTint : Color.clear;
        }
    }
}
