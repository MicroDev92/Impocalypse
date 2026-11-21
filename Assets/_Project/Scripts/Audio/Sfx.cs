using System.Collections.Generic;
using Core.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using _Project.Scripts.Utility;

namespace Audio
{
    /// <summary>
    /// Plays the game's sound effects. The clips are synthesised by
    /// Tools/SoundGen/synth.py into Resources/Sfx and loaded here by name, so
    /// nothing needs wiring in a scene.
    ///
    ///   Sfx.Play("pick");
    ///
    /// Some sounds are triggered from game events here (buildings placed, phase
    /// changes, button clicks); the rest are called from the code where the moment
    /// happens (an imp landing, a card picked, the scoring reveal).
    ///
    /// Each sound has its own loudness in <see cref="Levels"/>, so the files can
    /// all be normalised the same. Every play varies the pitch a little, which
    /// keeps a sound heard fifty times in a game from grating.
    /// </summary>
    public static class Sfx
    {
        private const string VolumeKey = "impocalypse.volume";
        private const int Voices = 10;

        /// <summary>Volume steps the sound button cycles through.</summary>
        public static readonly float[] Steps = { 1f, 0.6f, 0.3f, 0f };

        /// <summary>Per-sound loudness (0..1) and how much its pitch may wander.</summary>
        private static readonly Dictionary<string, (float volume, float vary)> Levels = new()
        {
            { "click", (0.45f, 0.06f) },
            { "hover", (0.18f, 0.08f) },
            { "pick", (0.55f, 0.03f) },
            { "unpick", (0.45f, 0.03f) },
            { "deny", (0.55f, 0.04f) },
            { "imp_land", (0.60f, 0.10f) },
            { "build", (0.75f, 0.06f) },
            { "timer_tick", (0.45f, 0.00f) },
            { "timer_last", (0.60f, 0.00f) },
            { "score_tick", (0.35f, 0.00f) },
            { "domain", (0.50f, 0.00f) },
            { "total", (0.60f, 0.00f) },
            { "phase", (0.55f, 0.00f) },
            { "focus", (0.40f, 0.04f) },
            { "unfocus", (0.30f, 0.04f) },
        };

        private static SfxHost _host;
        private static readonly Dictionary<string, AudioClip> Clips = new();
        private static readonly Dictionary<string, float> LastPlayed = new();
        private static int _step = -1;

        /// <summary>Current step in <see cref="Steps"/> (saved between sessions).</summary>
        public static int VolumeStep
        {
            get
            {
                if (_step < 0) _step = Mathf.Clamp(PlayerPrefs.GetInt(VolumeKey, 0), 0, Steps.Length - 1);
                return _step;
            }
        }

        public static float MasterVolume => Steps[VolumeStep];

        public static void CycleVolume()
        {
            _step = (VolumeStep + 1) % Steps.Length;
            PlayerPrefs.SetInt(VolumeKey, _step);
            PlayerPrefs.Save();
            Play("click");
        }

        public static string VolumeLabel(bool longForm)
        {
            float v = MasterVolume;
            if (v <= 0f) return longForm ? "SOUND: OFF" : "MUTED";
            return longForm ? $"SOUND: {Mathf.RoundToInt(v * 100)}%" : $"VOL {Mathf.RoundToInt(v * 100)}";
        }

        /// <summary>
        /// Plays a sound once. <paramref name="pitch"/> multiplies the natural pitch;
        /// <paramref name="volume"/> multiplies the sound's own level. A sound asked
        /// for again within a few milliseconds is dropped, so ten imps landing in
        /// the same frame make one landing, not a roar.
        /// </summary>
        public static void Play(string name, float pitch = 1f, float volume = 1f)
        {
            if (MasterVolume <= 0f || string.IsNullOrEmpty(name)) return;

            var clip = Clip(name);
            if (clip == null) return;

            float now = Time.unscaledTime;
            if (LastPlayed.TryGetValue(name, out float last) && now - last < 0.035f) return;
            LastPlayed[name] = now;

            var level = Levels.TryGetValue(name, out var l) ? l : (0.5f, 0.03f);
            float vary = level.Item2 > 0f ? Random.Range(-level.Item2, level.Item2) : 0f;

            EnsureHost();
            _host.Play(clip, MasterVolume * level.Item1 * volume, pitch * (1f + vary));
        }

        private static AudioClip Clip(string name)
        {
            if (Clips.TryGetValue(name, out var clip)) return clip;
            clip = Resources.Load<AudioClip>("Sfx/" + name);
            if (clip == null) Debug.LogWarning($"[Sfx] No sound named '{name}' in Resources/Sfx.");
            Clips[name] = clip;
            return clip;
        }

        private static void EnsureHost()
        {
            if (_host != null) return;
            var go = new GameObject("Sfx");
            Object.DontDestroyOnLoad(go);
            _host = go.AddComponent<SfxHost>();
            _host.Init(Voices);
        }

        // ==========================================
        // LIFETIME + EVENT HOOKS
        // ==========================================

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            _host = null;
            _step = -1;
            Clips.Clear();
            LastPlayed.Clear();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureHost();
            _host.HookScene();
        }

        /// <summary>Runs on the persistent host: per-scene event subscriptions and UI clicks.</summary>
        internal sealed class SfxHost : MonoBehaviour
        {
            private AudioSource[] _voices;
            private int _next;
            private IEventBus _bus;
            private readonly List<RaycastResult> _hits = new();

            public void Init(int voices)
            {
                _voices = new AudioSource[voices];
                for (int i = 0; i < voices; i++)
                {
                    var source = gameObject.AddComponent<AudioSource>();
                    source.playOnAwake = false;
                    source.spatialBlend = 0f;
                    _voices[i] = source;
                }
            }

            public void Play(AudioClip clip, float volume, float pitch)
            {
                // Round-robin; a voice still playing is simply cut, which for sounds
                // this short is never heard.
                var source = _voices[_next];
                _next = (_next + 1) % _voices.Length;
                source.pitch = pitch;
                source.PlayOneShot(clip, volume);
            }

            public void HookScene()
            {
                Unhook();
                if (!ServiceLocator.TryGetService(out _bus) || _bus == null) return;
                _bus.Subscribe<CityPlacedEvent>(OnBuilt);
                _bus.Subscribe<GamePhaseChangedEvent>(OnPhase);
            }

            private void Unhook()
            {
                if (_bus == null) return;
                _bus.Unsubscribe<CityPlacedEvent>(OnBuilt);
                _bus.Unsubscribe<GamePhaseChangedEvent>(OnPhase);
                _bus = null;
            }

            private void OnDestroy() => Unhook();

            private static void OnBuilt(CityPlacedEvent evt) => Sfx.Play("build");
            private static void OnPhase(GamePhaseChangedEvent evt) => Sfx.Play("phase");

            /// <summary>
            /// A click on any UI button. Done here, from the pointer, rather than by
            /// adding a listener to every Button: many buttons are created at
            /// runtime, long after a scene loads. Hand cards are skipped - they
            /// have their own pick sounds.
            /// </summary>
            private void Update()
            {
                Vector2 position;
                var mouse = Mouse.current;
                var touch = Touchscreen.current;
                if (mouse != null && mouse.leftButton.wasPressedThisFrame) position = mouse.position.ReadValue();
                else if (touch != null && touch.primaryTouch.press.wasPressedThisFrame) position = touch.primaryTouch.position.ReadValue();
                else return;

                var events = EventSystem.current;
                if (events == null) return;

                _hits.Clear();
                events.RaycastAll(new PointerEventData(events) { position = position }, _hits);
                if (_hits.Count == 0) return;

                var button = _hits[0].gameObject.GetComponentInParent<Button>();
                if (button == null || !button.IsInteractable()) return;
                if (button.GetComponent<Card>() != null) return;
                if (button.GetComponent<SoundToggle>() != null) return;   // clicks at the new volume itself

                Sfx.Play("click");
            }
        }
    }
}
