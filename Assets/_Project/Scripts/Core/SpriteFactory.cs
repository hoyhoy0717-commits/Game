using UnityEngine;

namespace MagicalGirlDefense
{
    /// <summary>아트가 들어오기 전 임시 도형 스프라이트.</summary>
    public static class SpriteFactory
    {
        static Sprite _circle, _square;

        public static Sprite Circle => _circle != null ? _circle : (_circle = Make(true));
        public static Sprite Square => _square != null ? _square : (_square = Make(false));

        static Sprite Make(bool circle)
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            float r = size / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                byte a = 255;
                if (circle)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    a = (byte)(Mathf.Clamp01(r - d) * 255);
                }
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
