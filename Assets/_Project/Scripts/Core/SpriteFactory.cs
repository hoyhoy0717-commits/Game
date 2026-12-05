using UnityEngine;

namespace MagicalGirlDefense
{
    /// <summary>아트가 들어오기 전 임시 도형 스프라이트.</summary>
    public static class SpriteFactory
    {
        static Sprite _circle, _square, _rounded, _triangle, _glow, _ring, _spark, _magic;
        static readonly Sprite[] _gradients = new Sprite[8];

        public static Sprite Circle => _circle != null ? _circle : (_circle = Make("Circle", (x, y, r) => r - Vector2.Distance(new Vector2(x, y), new Vector2(r, r))));
        public static Sprite Square => _square != null ? _square : (_square = Make("Square", (x, y, r) => 1f));
        public static Sprite RoundedSquare => _rounded != null ? _rounded : (_rounded = Make("Rounded", RoundedAlpha));
        public static Sprite Triangle => _triangle != null ? _triangle : (_triangle = Make("Triangle", TriangleAlpha));

        // ---------- 이펙트용 (흰색, 코드가 색을 입힘) ----------

        /// <summary>가운데가 밝고 바깥으로 부드럽게 사라지는 빛 덩어리.</summary>
        public static Sprite Glow => _glow != null ? _glow : (_glow = Make("Glow", (x, y, r) =>
        {
            float t = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), new Vector2(r, r)) / r);
            return t * t;
        }));

        /// <summary>얇은 고리 (폭발·둔화 파동).</summary>
        public static Sprite Ring => _ring != null ? _ring : (_ring = Make("Ring", (x, y, r) =>
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(r, r));
            return 1f - Mathf.Abs(d - (r - 5f)) / 3.5f;
        }));

        /// <summary>네 갈래 반짝임 (타격).</summary>
        public static Sprite Spark => _spark != null ? _spark : (_spark = Make("Spark", (x, y, r) =>
        {
            float dx = Mathf.Abs(x - r) / r, dy = Mathf.Abs(y - r) / r;
            float star = 1f - (Mathf.Sqrt(dx) + Mathf.Sqrt(dy));   // 아스트로이드 모양
            float core = 1f - Mathf.Sqrt(dx * dx + dy * dy) * 2.2f;
            return Mathf.Max(star * 3f, core);
        }));

        /// <summary>이중 고리 + 별 모양 마법진 (스킬·장판).</summary>
        public static Sprite MagicCircle => _magic != null ? _magic : (_magic = Make("MagicCircle", (x, y, r) =>
        {
            var p = new Vector2(x - r, y - r);
            float d = p.magnitude;
            float a = Mathf.Max(1f - Mathf.Abs(d - (r - 3f)) / 1.8f, 1f - Mathf.Abs(d - (r - 9f)) / 1.2f);
            // 오각별: 꼭짓점 5개를 잇는 선
            float best = 0f;
            for (int i = 0; i < 5; i++)
            {
                Vector2 A = Dir(i) * (r - 9f), B = Dir(i + 2) * (r - 9f);
                Vector2 ab = B - A;
                float t = Mathf.Clamp01(Vector2.Dot(p - A, ab) / ab.sqrMagnitude);
                best = Mathf.Max(best, 1f - Vector2.Distance(p, A + ab * t) / 1.2f);
            }
            float fill = d < r - 3f ? 0.12f : 0f;
            return Mathf.Max(Mathf.Max(a, best), fill);
        }, 128));

        /// <summary>오각형 꼭짓점 방향 (위에서 시작, 72°씩).</summary>
        static Vector2 Dir(int k)
        {
            float ang = Mathf.PI / 2f + k * (Mathf.PI * 2f / 5f);
            return new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
        }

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

        static Sprite Make(string name, AlphaFn alpha, int size = 64)
        {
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
