using System.Collections.Generic;
using UnityEngine;
using _Project.Scripts.Utility;

namespace _Project.Scripts.Visuals
{
    /// <summary>
    /// Milestone D2: small props (bones, a broken horn, a dead shrub, embers) strewn on
    /// empty Ashlands so the board is never bare. Art from Tools/ArtGen/props.js in
    /// Resources/Props. Purely visual; GridGenerator adds it at start.
    ///
    /// Seeded from the room's map seed through its own System.Random: every player
    /// sees the same bones on the same tile (so "the tile with the horn" means the
    /// same thing to everyone), and the shared UnityEngine.Random stream that builds
    /// the board is never touched.
    ///
    /// A prop sits somewhere in the tile's top half (the bottom corners belong to a
    /// tucked imp, the Altar badge and the Hellgate), small and tinted into the
    /// ground, and hides while the tile holds a building.
    /// </summary>
    public class BoardProps : MonoBehaviour
    {
        [Tooltip("Chance that an Ashlands tile gets a prop.")]
        [Range(0f, 1f)] [SerializeField] private float chance = 0.4f;
        [Tooltip("Prop size as a fraction of a cell.")]
        [SerializeField] private float size = 0.21f;
        [Tooltip("Multiplies the prop's colour: a little darker so it sits IN the ground and never " +
                 "reads like a corner badge (the Altar's resource badge is a game signal).")]
        [SerializeField] private Color groundTint = new(0.80f, 0.74f, 0.70f, 1f);
        [Range(0f, 1f)] [SerializeField] private float shadowOpacity = 0.35f;

        private const int SortingOrder = 2; // tile art 0 < props 2 < owner wash 3 < imps 10

        private readonly List<(TileData tile, GameObject go)> _props = new();
        private int _tileCount = -1;
        private float _nextCheck;

        private void Update()
        {
            if (Time.time < _nextCheck) return;
            _nextCheck = Time.time + 0.4f;

            if (!ServiceLocator.TryGetService(out IGridService grid)) return;
            var tiles = grid.GetAllTiles();
            if (tiles != null && tiles.Count > 0 && tiles.Count != _tileCount)
            {
                _tileCount = tiles.Count;
                Build(tiles);
            }

            // A building covers the middle of its tile: the prop steps out of the way.
            foreach (var (tile, go) in _props)
                if (tile != null && go != null)
                    go.SetActive(!tile.HasBuilding);
        }

        private void Build(List<TileData> tiles)
        {
            foreach (var (_, go) in _props) if (go != null) Destroy(go);
            _props.Clear();

            var sprites = Resources.LoadAll<Sprite>("Props");
            if (sprites == null || sprites.Length == 0) return;
            System.Array.Sort(sprites, (a, b) => string.CompareOrdinal(a.name, b.name)); // same order everywhere

            var rng = new System.Random(Seed());
            foreach (var tile in tiles)
            {
                // Roll for every tile, kept or not, so the sequence never depends on
                // anything but the board.
                double roll = rng.NextDouble();
                int pick = rng.Next(sprites.Length);
                float px = (float)rng.NextDouble() * 0.60f - 0.30f; // anywhere across the top half
                float py = 0.16f + (float)rng.NextDouble() * 0.16f;
                bool flip = rng.Next(2) == 1;

                if (tile == null || tile.type != TileData.TileType.Plains || roll >= chance) continue;

                var offset = new Vector3(px, py, 0f);
                _props.Add((tile, Spawn(sprites[pick], tile.transform.position + offset, flip)));
            }
        }

        private GameObject Spawn(Sprite sprite, Vector3 at, bool flip)
        {
            var go = new GameObject("Prop_" + sprite.name);
            go.transform.SetParent(transform, false);
            go.transform.position = at;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.flipX = flip;
            // Embers glow: darkening them turns the coals into a smudge.
            sr.color = sprite.name.Contains("embers") ? Color.white : groundTint;
            sr.sortingOrder = SortingOrder;
            float k = size / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
            go.transform.localScale = new Vector3(k, k, 1f);

            // Contact shadow under its base (local units of the prop).
            var b = sprite.bounds;
            var sh = new GameObject("Shadow");
            sh.transform.SetParent(go.transform, false);
            sh.transform.localPosition = new Vector3(b.center.x, b.min.y + b.size.y * 0.12f, 0f);
            sh.transform.localScale = new Vector3(b.size.x * 0.8f, b.size.x * 0.22f, 1f);
            var ssr = sh.AddComponent<SpriteRenderer>();
            ssr.sprite = SoftShapes.Blob();
            ssr.color = new Color(0f, 0f, 0f, shadowOpacity);
            ssr.sortingOrder = SortingOrder - 1;
            return go;
        }

        private static int Seed()
        {
            ServiceLocator.TryGetService(out INetworkService network);
            object seed = network?.GetRoomProperty("mapSeed");
            return seed is int s ? s ^ 0x5EED : 0x5EED;
        }
    }
}
