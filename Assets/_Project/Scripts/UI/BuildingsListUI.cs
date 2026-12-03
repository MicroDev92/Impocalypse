using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using _Project.Scripts.Utility;
using Cards;
using Core.Events;
using Draft.Services;
using Construction;

namespace UI
{
    /// <summary>
    /// The buildings the local player has drafted and not yet placed: citadels,
    /// farms, refineries, bazaars, warcamps, hellgates, blights.
    ///
    /// Playtest 3: once picked, these vanished until the build phase, so players
    /// forgot what they had and drafted blind. Now they wait here, and hovering a
    /// row shows its rules in the right sidebar like a card in hand.
    ///
    /// Built at runtime by <see cref="LeftSidebarTabs"/> as a copy of the pacts
    /// panel, so it matches its look without a scene change.
    /// </summary>
    public class BuildingsListUI : MonoBehaviour
    {
        private TMP_Text _header;
        private TMP_Text _empty;
        private Transform _rows;
        private string _shown;
        private float _nextPoll;

        /// <summary>Clones <paramref name="template"/> (the pacts panel) into a buildings panel.</summary>
        public static BuildingsListUI CreateFrom(Transform template, Transform parent)
        {
            var go = Instantiate(template.gameObject, parent);
            go.name = "BuildingsPanel";

            // The copy must not run the pacts logic.
            foreach (var pacts in go.GetComponents<ParchmentHandUI>())
                DestroyImmediate(pacts);

            var ui = go.AddComponent<BuildingsListUI>();
            ui._header = go.transform.Find("PactsHeader")?.GetComponent<TMP_Text>();
            ui._empty = go.transform.Find("PactsList")?.GetComponent<TMP_Text>();
            ui._rows = go.transform.Find("Viewport/PactsRows") ?? go.transform.Find("PactsRows");
            if (ui._header != null) ui._header.name = "BuildingsHeader";
            if (ui._empty != null) ui._empty.name = "BuildingsEmpty";
            if (ui._rows != null)
            {
                ui._rows.name = "BuildingsRows";
                for (int i = ui._rows.childCount - 1; i >= 0; i--)
                    DestroyImmediate(ui._rows.GetChild(i).gameObject);
            }
            return ui;
        }

        /// <summary>The local player's held building cards.</summary>
        public static IReadOnlyList<CardData> Held()
        {
            var draft = ServiceLocator.GetService<IDraftService>();
            var network = ServiceLocator.GetService<INetworkService>();
            if (draft == null || network == null) return System.Array.Empty<CardData>();
            return draft.GetPlayerCityCards(network.LocalPlayerId).Where(c => c.IsBuildable).ToList();
        }

        private void OnEnable() => Refresh(true);

        // Held cards change on picks, grants, placements and network messages;
        // polling the list is simpler than following all of them, and it is short.
        private void Update()
        {
            if (Time.unscaledTime < _nextPoll) return;
            _nextPoll = Time.unscaledTime + 0.5f;
            Refresh(false);
        }

        private void Refresh(bool force)
        {
            var held = Held();
            string signature = string.Join("|", held.Select(c => c.Serialize()).OrderBy(s => s));
            if (!force && signature == _shown) return;
            _shown = signature;

            if (_header != null) _header.text = "Your Buildings";
            if (_empty != null)
            {
                _empty.text = "none yet - the buildings you draft wait here until the build phase";
                _empty.gameObject.SetActive(held.Count == 0);
            }
            if (_rows == null) return;

            for (int i = _rows.childCount - 1; i >= 0; i--)
                Destroy(_rows.GetChild(i).gameObject);

            var art = FindAnyObjectByType<ConstructionUIHandler>()?.CardArt;
            var groups = held.GroupBy(c => c.Serialize())
                             .OrderBy(g => Order(g.First()))
                             .ThenBy(g => g.Key);
            foreach (var group in groups)
                AddRow(group.First(), group.Count(), art);
        }

        private static int Order(CardData c) =>
            c.IsCity ? 0 : c.IsFarm ? (c.Farm == FarmKind.Market ? 2 : 1) : c.IsSkyTower ? 3 : c.IsCamp ? 4 : 5;

        private void AddRow(CardData card, int copies, CardArtSet art)
        {
            var row = IconRow.Create(_rows, 40f);
            var sprite = art != null ? art.SpriteFor(card) : null;
            IconRow.Icon(row, sprite, 36f);

            if (copies > 1) IconRow.Number(row, $"{copies}x", IconRow.Soft, 18f);
            IconRow.Number(row, Label(card), IconRow.Bright, 18f);

            // Farms and refineries end with the resource they add.
            if (card.IsFarm && card.Farm != FarmKind.Market && UIIconSet.Instance != null)
                IconRow.Icon(row, UIIconSet.Instance.Resource(card.Resource), 24f);

            var hit = row.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var inspect = row.gameObject.AddComponent<InspectOnHover>();
            inspect.Card = card;
            inspect.Art = sprite;
        }

        private static string Label(CardData card)
        {
            if (card.IsCity) return $"{GameLexicon.CityName} - Str {(int)card.Strength}";
            if (card.IsFarm)
            {
                return card.Farm switch
                {
                    FarmKind.Market => GameLexicon.MarketName,
                    FarmKind.Special => $"{GameLexicon.Building(BuildingKind.SpecialFarm)}: {GameLexicon.Resource(card.Resource)}",
                    _ => $"Farm: {GameLexicon.Resource(card.Resource)}"
                };
            }
            if (card.IsCamp) return $"{GameLexicon.CampName} #{card.Amount}";
            if (card.IsSkyTower) return GameLexicon.SkyTowerName;
            if (card.IsBlight) return GameLexicon.BlightName;
            return GameLexicon.CardName(card);
        }

        /// <summary>Hover (or tap) a row to read the card's rules in the right sidebar.</summary>
        private class InspectOnHover : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
        {
            public CardData Card;
            public Sprite Art;

            public void OnPointerEnter(PointerEventData _) => Publish();
            public void OnPointerClick(PointerEventData _) => Publish();

            private void Publish()
            {
                if (Card != null && ServiceLocator.TryGetService<IEventBus>(out var bus))
                    bus.Publish(new CardInspectedEvent(Card, Art));
            }
        }
    }
}
