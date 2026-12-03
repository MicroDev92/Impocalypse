using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using _Project.Scripts.Utility;
using Draft.Services;
using Scoring;

namespace UI
{
    /// <summary>
    /// Left sidebar: the players stay on top, always visible; under them one
    /// list at a time - Pacts | Domains | Buildings - each tab carrying its count
    /// so nothing is out of sight entirely (playtest 3: the stacked lists had
    /// become a wall, and buildings were not shown at all).
    ///
    /// Added at runtime by <see cref="PlayerSidebar"/>; it rearranges the
    /// existing panels instead of needing a scene change.
    /// </summary>
    public class LeftSidebarTabs : MonoBehaviour
    {
        private const float StripHeight = 38f;
        private const int Pacts = 0, Domains = 1, Buildings = 2;

        private readonly GameObject[] _panels = new GameObject[3];
        private TabStrip _strip;
        private int _open = Domains;
        private float _nextCount;

        private void Start()
        {
            var pacts = transform.Find("PactsPanel");
            var domains = transform.Find("DomainsPanel");
            if (pacts == null || domains == null)
            {
                Debug.LogWarning("[LeftSidebarTabs] Pacts or domains panel missing - tabs not built.");
                enabled = false;
                return;
            }

            var buildings = BuildingsListUI.CreateFrom(pacts, transform);
            buildings.transform.SetSiblingIndex(domains.GetSiblingIndex() + 1);

            _panels[Pacts] = pacts.gameObject;
            _panels[Domains] = domains.gameObject;
            _panels[Buildings] = buildings.gameObject;

            // Whichever panel is open fills the space under the players.
            foreach (var panel in _panels)
            {
                var element = panel.GetComponent<LayoutElement>();
                if (element == null) element = panel.AddComponent<LayoutElement>();
                element.flexibleHeight = 1f;
            }

            _strip = TabStrip.Create((RectTransform)transform, "SidebarTabs",
                new[] { "Pacts", "Domains", "Buildings" }, Open);
            _strip.Rect.SetSiblingIndex(pacts.GetSiblingIndex());
            var stripElement = _strip.Rect.gameObject.AddComponent<LayoutElement>();
            stripElement.minHeight = stripElement.preferredHeight = StripHeight;
            stripElement.flexibleHeight = 0f;

            Open(_open);
            RefreshCounts();
        }

        private void Open(int index)
        {
            _open = index;
            for (int i = 0; i < _panels.Length; i++)
                if (_panels[i] != null) _panels[i].SetActive(i == index);
            _strip.Select(index);
        }

        private void Update()
        {
            if (Time.unscaledTime < _nextCount) return;
            _nextCount = Time.unscaledTime + 0.5f;
            RefreshCounts();
        }

        private void RefreshCounts()
        {
            if (_strip == null) return;
            var draft = ServiceLocator.GetService<IDraftService>();
            var network = ServiceLocator.GetService<INetworkService>();
            var grid = ServiceLocator.GetService<IGridService>();
            if (network == null) return;
            int me = network.LocalPlayerId;

            int pacts = draft != null ? draft.GetPlayerParchments(me).Count : 0;
            int domains = grid != null ? FiefCalculator.CalculateFiefs(me, grid).Count() : 0;
            int buildings = BuildingsListUI.Held().Count;

            _strip.SetLabel(Pacts, Label("Pacts", pacts));
            _strip.SetLabel(Domains, Label("Domains", domains));
            _strip.SetLabel(Buildings, Label("Buildings", buildings));
        }

        private static string Label(string name, int count) => count > 0 ? $"{name} {count}" : name;
    }
}
