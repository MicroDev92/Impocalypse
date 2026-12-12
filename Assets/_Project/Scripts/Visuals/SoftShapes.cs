using UnityEngine;

namespace _Project.Scripts.Visuals
{
    /// <summary>
    /// Ground sprites built in code (no art, no import settings): a soft shadow blob
    /// and a soft ring. Both are one world unit across (64 px at 64 PPU), so a scale
    /// reads straight as world units.
    /// </summary>
    public static class SoftShapes
    {
        private const int Size = 64;
        private static Sprite _blob;
        private static Sprite _ring;
        private static Sprite _glow;

        /// <summary>A radial blob with squared falloff (linear leaves a visible rim).</summary>
        public static Sprite Blob()
        {
            if (_blob != null) return _blob;
            _blob = Build("SoftBlob", d =>
            {
                float a = Mathf.Clamp01(1f - d);
                return a * a;
            });
            return _blob;
        }

        /// <summary>The blob's falloff in white, so a SpriteRenderer colour tints it (glows, souls).</summary>
        public static Sprite Glow()
        {
            if (_glow != null) return _glow;
            _glow = Build("SoftGlow", d =>
            {
                float a = Mathf.Clamp01(1f - d);
                return a * a;
            }, white: true);
            return _glow;
        }

        /// <summary>
        /// A ring with soft edges, white so a SpriteRenderer colour tints it. Peaks at
        /// 80% of the radius; drawn squashed it reads as a disc lying on the ground.
        /// </summary>
        public static Sprite Ring()
        {
            if (_ring != null) return _ring;
            _ring = Build("SoftRing", d =>
            {
                const float centre = 0.78f, halfWidth = 0.20f;
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - centre) / halfWidth);
                return Mathf.SmoothStep(0f, 1f, a);
            }, white: true);
            return _ring;
        }

        private static Sprite Build(string name, System.Func<float, float> alphaAt, bool white = false)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = name
            };
            byte c = white ? (byte)255 : (byte)0;
            var px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float dx = (x + 0.5f) / Size * 2f - 1f;
                float dy = (y + 0.5f) / Size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                px[y * Size + x] = new Color32(c, c, c, (byte)(alphaAt(d) * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
        }
    }
}
