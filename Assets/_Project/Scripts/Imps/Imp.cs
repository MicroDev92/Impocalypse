using UnityEngine;

namespace Imps
{
    /// <summary>
    /// Represents an imp entity on the grid.
    /// </summary>
    public class Imp : MonoBehaviour
    {
        [Header("Components")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Grounding")]
        [Tooltip("Size of the contact shadow in world units. Without one an imp reads " +
                 "as a sticker laid over the board - nothing says it sits ON a tile.")]
        [SerializeField] private Vector2 shadowSize = new(0.70f, 0.22f);

        [Tooltip("How far below the imp's origin the shadow sits. The imp sprite is " +
                 "0.78 tall and centred, so its feet are near -0.39; a shadow much above " +
                 "that is simply hidden behind the imp's own body.")]
        [SerializeField] private float shadowOffsetY = -0.38f;

        [Tooltip("Opacity of the shadow once the imp has landed.")]
        [Range(0f, 1f)]
        [SerializeField] private float shadowOpacity = 0.40f;

        [Tooltip("Height at which the shadow is widest and faintest. Matches " +
                 "ImpSpawner.dropHeight so a falling imp's shadow tightens as it nears.")]
        [SerializeField] private float shadowSpreadHeight = 2.2f;

        [Header("Owner Ring")]
        [Tooltip("Size of the player-coloured ring under the imp, in world units. With " +
                 "four imps of similar shape, the ring is what says whose tile this is at a glance.")]
        [SerializeField] private Vector2 ringSize = new(0.86f, 0.30f);

        [Tooltip("Opacity of the ring once the imp has landed.")]
        [Range(0f, 1f)]
        [SerializeField] private float ringOpacity = 0.95f;

        private SpriteRenderer _shadow;
        private SpriteRenderer _ring;
        private Color _ringColor = Color.white;
        private Vector3 _baseScale = Vector3.one * 0.9f;
        private static Config.PlayerColorPalette _palette;

        private string _coordinate;
        private int _ownerActorNumber;
        private string _colorId;

        public string Coordinate => _coordinate;
        public int OwnerActorNumber => _ownerActorNumber;
        public string ColorId => _colorId;

        private void Awake()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
                if (spriteRenderer == null)
                {
                    spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
                }
            }

            EnsureShadow();
        }

        /// <summary>
        /// Builds the contact shadow once per imp. It is a child so it follows the imp
        /// around the board for free; the drop animation then pins it to the ground via
        /// <see cref="SetAirborneOffset"/>.
        /// </summary>
        private void EnsureShadow()
        {
            if (_shadow != null) return;

            // The pool's template is a live GameObject whose Awake has already run, so
            // every clone arrives with a shadow baked in. _shadow is not serialized and
            // cannot see it, so adopt the existing child rather than adding a second.
            var existing = transform.Find("Shadow");
            if (existing != null)
            {
                _shadow = existing.GetComponent<SpriteRenderer>();
                if (_shadow != null)
                {
                    if (_shadow.sprite == null) _shadow.sprite = ShadowSprite();
                    SetAirborneOffset(Vector3.zero);
                    return;
                }
            }

            var go = new GameObject("Shadow");
            go.transform.SetParent(transform, false);
            _shadow = go.AddComponent<SpriteRenderer>();
            _shadow.sprite = ShadowSprite();
            SetAirborneOffset(Vector3.zero);
        }

        /// <summary>The owner ring: same adoption rule as the shadow (pooled clones carry one).</summary>
        private void EnsureRing()
        {
            if (_ring != null) return;
            var existing = transform.Find("OwnerRing");
            if (existing != null) _ring = existing.GetComponent<SpriteRenderer>();
            if (_ring == null)
            {
                var go = new GameObject("OwnerRing");
                go.transform.SetParent(transform, false);
                _ring = go.AddComponent<SpriteRenderer>();
            }
            _ring.sprite = _Project.Scripts.Visuals.SoftShapes.Ring();
        }

        private static Color OwnerColor(string colorId)
        {
            if (_palette == null) _palette = Resources.Load<Config.PlayerColorPalette>("PlayerColorPalette");
            return _palette != null && !string.IsNullOrEmpty(colorId) ? _palette.GetPrimaryColor(colorId) : Color.white;
        }

        private static Sprite ShadowSprite() => _Project.Scripts.Visuals.SoftShapes.Blob();

        /// <summary>
        /// Positions the shadow for an imp currently <paramref name="worldOffset"/> away
        /// from where it will land. The shadow stays put on the ground and tightens as
        /// the imp drops onto it; a shadow that rides along with a falling imp reads as
        /// the imp sliding down glass.
        /// </summary>
        public void SetAirborneOffset(Vector3 worldOffset)
        {
            if (_shadow == null) return;

            // The shadow is a child of a scaled imp, so undo the imp's base scale to keep
            // the shadow measured in world units. The BASE scale, not the current one: a
            // tucked imp (beside a building) shrinks, and its shadow and ring should
            // shrink and move with it whenever the tuck happens - even mid-drop.
            float sx = Mathf.Approximately(_baseScale.x, 0f) ? 1f : _baseScale.x;
            float sy = Mathf.Approximately(_baseScale.y, 0f) ? 1f : _baseScale.y;

            _shadow.transform.localPosition = new Vector3(
                -worldOffset.x / sx,
                (shadowOffsetY - worldOffset.y) / sy,
                0f);

            float height = Mathf.Max(0f, worldOffset.y);
            float closeness = 1f - Mathf.Clamp01(height / Mathf.Max(0.01f, shadowSpreadHeight));

            // High up: wide and faint. Underfoot: tight and dark.
            float spread = Mathf.Lerp(1.45f, 1f, closeness);
            _shadow.transform.localScale = new Vector3(
                shadowSize.x * spread / sx,
                shadowSize.y * spread / sy,
                1f);

            var c = Color.black;
            c.a = shadowOpacity * Mathf.Lerp(0.3f, 1f, closeness);
            _shadow.color = c;

            if (_ring != null)
            {
                _ring.transform.localPosition = _shadow.transform.localPosition;
                _ring.transform.localScale = new Vector3(ringSize.x / sx, ringSize.y / sy, 1f);
                var rc = _ringColor;
                rc.a = ringOpacity * closeness * closeness;
                _ring.color = rc;
            }
        }

        /// <summary>
        /// Initializes the imp with spawn data.
        /// </summary>
        /// <param name="coordinate">Grid coordinate</param>
        /// <param name="ownerActorNumber">Owner's actor number</param>
        /// <param name="colorId">Color identifier</param>
        /// <param name="sprite">Sprite to display</param>
        /// <param name="position">World position</param>
        public void Initialize(string coordinate, int ownerActorNumber, string colorId, Sprite sprite, Vector3 position)
        {
            _coordinate = coordinate;
            _ownerActorNumber = ownerActorNumber;
            _colorId = colorId;

            transform.position = position;
            transform.localScale = Vector3.one * 0.9f;
            _baseScale = transform.localScale;

            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = sprite;
                spriteRenderer.sortingOrder = 10;
            }

            EnsureShadow();
            EnsureRing();
            _ringColor = OwnerColor(colorId);
            if (spriteRenderer != null)
            {
                _shadow.sortingLayerID = spriteRenderer.sortingLayerID;
                _ring.sortingLayerID = spriteRenderer.sortingLayerID;
                SetSortingOrder(spriteRenderer.sortingOrder);
            }
            // Imps are pooled, so a reused one can still carry the last drop's offset.
            SetAirborneOffset(Vector3.zero);

            gameObject.SetActive(true);
        }

        /// <summary>
        /// Resets the imp for pooling.
        /// </summary>
        public void Reset()
        {
            _coordinate = "";
            _ownerActorNumber = -1;
            _colorId = "";

            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = null;
            }

            gameObject.SetActive(false);
        }

        /// <summary>
        /// Sets the sprite.
        /// </summary>
        public void SetSprite(Sprite sprite)
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = sprite;
            }
        }

        /// <summary>
        /// Sets the sorting order.
        /// </summary>
        public void SetSortingOrder(int order)
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.sortingOrder = order;
            }

            // The shadow travels with the imp through tucking, or a tucked imp leaves
            // its shadow drawing over the building it ducked behind.
            // Ground first, then the ring on it, then the imp.
            if (_shadow != null) _shadow.sortingOrder = order - 2;
            if (_ring != null) _ring.sortingOrder = order - 1;
        }
    }
}
