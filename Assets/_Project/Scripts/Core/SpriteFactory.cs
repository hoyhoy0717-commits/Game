using UnityEngine;

namespace MagicalGirlDefense
{
    /// <summary>아트가 들어오기 전 임시 도형 스프라이트.</summary>
    public static class SpriteFactory
    {
        static Sprite _circle, _square, _rounded, _triangle;
        static readonly Sprite[] _gradients = new Sprite[8];

        public static Sprite Circle => _circle != null ? _circle : (_circle = Make("Circle", (x, y, r) => r - Vector2.Distance(new Vector2(x, y), new Vector2(r, r))));
        public static Sprite Square => _square != null ? _square : (_square = Make("Square", (x, y, r) => 1f));
        public static Sprite RoundedSquare => _rounded != null ? _rounded : (_rounded = Make("Rounded", RoundedAlpha));
        public static Sprite Triangle => _triangle != null ? _triangle : (_triangle = Make("Triangle", TriangleAlpha));

        // 배경 이미지가 없을 때 쓰는 세로 그라데이션 (위 → 아래)
        static readonly (Color top, Color bottom)[] GradientColors =
        {
            (new Color(0.78f, 0.86f, 1f), new Color(0.97f, 0.86f, 0.95f)),   // 도시: 하늘 → 연분홍
            (new Color(1f, 0.88f, 0.82f), new Color(1f, 0.93f, 0.96f)),      // 학교: 노을 → 크림
            (new Color(0.80f, 0.95f, 0.85f), new Color(0.95f, 0.98f, 0.88f)), // 공원: 민트 → 연두
            (new Color(0.42f, 0.30f, 0.58f), new Color(0.75f, 0.55f, 0.80f)), // 결계: 보라 → 라벤더
        };

        public static Sprite Gradient(int index)
        {
            int i = Mathf.Abs(index) % GradientColors.Length;
            if (_gradients[i] != null) return _gradients[i];
            var (top, bottom) = GradientColors[i];
            const int h = 64;
            var tex = new Texture2D(2, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
            {
                var c = Color.Lerp(bottom, top, y / (h - 1f));
                tex.SetPixel(0, y, c);
                tex.SetPixel(1, y, c);
            }
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, 2, h), new Vector2(0.5f, 0.5f), h);
            sp.name = "Gradient" + i;
            return _gradients[i] = sp;
        }

        static float RoundedAlpha(float x, float y, float r)
        {
            const float radius = 14f;
            float size = r * 2f;
            float cx = Mathf.Clamp(x, radius, size - radius);
            float cy = Mathf.Clamp(y, radius, size - radius);
            return radius - Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) + 0.5f;
        }

        static float TriangleAlpha(float x, float y, float r)
        {
            // 위쪽을 가리키는 삼각형
            float size = r * 2f;
            float t = y / size;                 // 0 아래 → 1 위
            float half = (1f - t) * r;          // 높이에 따라 폭이 줄어듦
            return Mathf.Min(half - Mathf.Abs(x - r), y, size - y) + 0.5f;
        }

        delegate float AlphaFn(float x, float y, float r);

        static Sprite Make(string name, AlphaFn alpha)
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            float r = size / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                byte a = (byte)(Mathf.Clamp01(alpha(x + 0.5f, y + 0.5f, r)) * 255);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px);
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            sp.name = name;
            return sp;
        }
    }
}
