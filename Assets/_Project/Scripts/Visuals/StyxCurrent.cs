using System.Collections.Generic;
using UnityEngine;
using _Project.Scripts.Utility;

namespace _Project.Scripts.Visuals
{
    /// <summary>
    /// Makes the Styx look alive: pale souls drift slowly over its tiles and now and
    /// then one surfaces as a widening ripple. Purely visual, built in code (SoftShapes),
    /// no art and no scene edits - GridGenerator adds it at start.
    ///
    /// Uses its own System.Random on purpose: the board is generated from the shared
    /// seed through UnityEngine.Random, and a decoration must never draw from that
    /// stream.
    ///
    /// Sorting: above the tile art (0), below the owner wash (3), so ownership and
    /// highlights read exactly as before.
    /// </summary>
    public class StyxCurrent : MonoBehaviour
    {
        [Header("Souls")]
        [Tooltip("One drifting soul per this many Styx tiles.")]
        [SerializeField] private float tilesPerSoul = 2.5f;
        [SerializeField] private Vector2 soulLife = new(4f, 7f);
        [SerializeField] private float soulSize = 0.32f;
        [SerializeField] private float soulDrift = 0.30f;
        [Range(0f, 1f)] [SerializeField] private float soulOpacity = 0.95f;
        [SerializeField] private Color soulColor = new(0.85f, 1f, 0.97f);

        [Header("Ripples")]
        [Tooltip("Average seconds between ripples across the whole Styx.")]
        [SerializeField] private float rippleEvery = 0.9f;
        [SerializeField] private float rippleLife = 2.2f;
        [SerializeField] private float rippleMaxSize = 0.75f;
        [Range(0f, 1f)] [SerializeField] private float rippleOpacity = 0.7f;
        [SerializeField] private Color rippleColor = new(0.80f, 1f, 0.95f);

        private const int SortingOrder = 2;
        private const float Inset = 0.18f; // keep effects inside their tile (cell = 1 unit)

        private readonly System.Random _rng = new();
        private readonly List<Vector3> _styx = new();
        private readonly List<Soul> _souls = new();
        private readonly List<Ripple> _ripples = new();
        private float _nextScan;
        private float _nextRipple;
        private int _tileCount = -1;

        private class Soul
        {
            public SpriteRenderer Sr;
            public Vector3 From, Dir;
            public float Age, Life, Phase;
        }

        private class Ripple
        {
            public SpriteRenderer Sr;
            public float Age = float.MaxValue;
        }

        private void Update()
        {
            if (Time.time >= _nextScan) Scan();
            if (_styx.Count == 0) return;

            float dt = Time.deltaTime;
            foreach (var s in _souls) TickSoul(s, dt);
            TickRipples(dt);
        }

        /// <summary>Finds the Styx tiles; repeats now and then in case the board is regenerated.</summary>
        private void Scan()
        {
            _nextScan = Time.time + 2f;
            if (!ServiceLocator.TryGetService(out IGridService grid)) return;
            var tiles = grid.GetAllTiles();
            if (tiles == null || tiles.Count == _tileCount && _styx.Count > 0) return;
            _tileCount = tiles.Count;

            _styx.Clear();
            foreach (var t in tiles)
                if (t != null && t.type == TileData.TileType.Water)
                    _styx.Add(t.transform.position);

            int want = _styx.Count == 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(_styx.Count / tilesPerSoul));
            while (_souls.Count < want) _souls.Add(NewSoul());
            while (_souls.Count > want)
            {
                Destroy(_souls[^1].Sr.gameObject);
                _souls.RemoveAt(_souls.Count - 1);
            }
            while (_ripples.Count < 3) _ripples.Add(new Ripple { Sr = Renderer("StyxRipple", SoftShapes.Ring()) });
        }

        // ---------------------------------------------------------------- souls

        private Soul NewSoul()
        {
            var s = new Soul { Sr = Renderer("StyxSoul", SoftShapes.Glow()) };
            Respawn(s);
            s.Age = (float)_rng.NextDouble() * s.Life; // start staggered, not all at once
            return s;
        }

        private void Respawn(Soul s)
        {
            s.From = RandomPointOnStyx();
            float a = (float)(_rng.NextDouble() * Mathf.PI * 2f);
            s.Dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.5f, 0f);
            s.Life = Mathf.Lerp(soulLife.x, soulLife.y, (float)_rng.NextDouble());
            s.Phase = (float)(_rng.NextDouble() * 10.0);
            s.Age = 0f;
        }

        private void TickSoul(Soul s, float dt)
        {
            s.Age += dt;
            if (s.Age >= s.Life) Respawn(s);

            float u = s.Age / s.Life;
            // Fade in, hold, fade out - a soul never pops.
            float alpha = Mathf.Sin(u * Mathf.PI);
            alpha *= alpha;

            float wobble = Mathf.Sin(Time.time * 1.7f + s.Phase) * 0.04f;
            s.Sr.transform.position = s.From + s.Dir * (soulDrift * u) + new Vector3(0f, wobble, 0f);

            float pulse = 1f + 0.12f * Mathf.Sin(Time.time * 2.3f + s.Phase);
            float size = soulSize * pulse;
            s.Sr.transform.localScale = new Vector3(size, size, 1f);

            var c = soulColor;
            c.a = soulOpacity * alpha;
            s.Sr.color = c;
        }

        // ---------------------------------------------------------------- ripples

        private void TickRipples(float dt)
        {
            if (Time.time >= _nextRipple)
            {
                _nextRipple = Time.time + rippleEvery * Mathf.Lerp(0.5f, 1.5f, (float)_rng.NextDouble());
                foreach (var r in _ripples)
                {
                    if (r.Age < rippleLife) continue;
                    r.Age = 0f;
                    r.Sr.transform.position = RandomPointOnStyx();
                    break;
                }
            }

            foreach (var r in _ripples)
            {
                if (r.Age >= rippleLife)
                {
                    r.Sr.enabled = false;
                    continue;
                }
                r.Age += dt;
                float u = Mathf.Clamp01(r.Age / rippleLife);
                float ease = 1f - (1f - u) * (1f - u);
                float w = Mathf.Lerp(0.15f, rippleMaxSize, ease);
                r.Sr.transform.localScale = new Vector3(w, w * 0.45f, 1f); // lying flat on the water
                var c = rippleColor;
                c.a = rippleOpacity * (1f - u);
                r.Sr.color = c;
                r.Sr.enabled = true;
            }
        }

        // ---------------------------------------------------------------- shared

        private Vector3 RandomPointOnStyx()
        {
            var centre = _styx[_rng.Next(_styx.Count)];
            float half = 0.5f - Inset;
            return centre + new Vector3(
                Mathf.Lerp(-half, half, (float)_rng.NextDouble()),
                Mathf.Lerp(-half, half, (float)_rng.NextDouble()),
                0f);
        }

        private SpriteRenderer Renderer(string name, Sprite sprite)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = SortingOrder;
            sr.color = Color.clear;
            return sr;
        }
    }
}
