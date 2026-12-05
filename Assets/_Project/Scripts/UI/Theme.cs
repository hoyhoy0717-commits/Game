using System.Collections.Generic;
using UnityEngine;

namespace MagicalGirlDefense.UI
{
    /// <summary>파스텔 핑크 테마: 색상, 둥근 사각형, 텍스트, 이미지 그리기 도우미 (IMGUI).</summary>
    public static class Theme
    {
        public static readonly Color Text = new Color(0.30f, 0.22f, 0.32f);
        public static readonly Color SubText = new Color(0.58f, 0.50f, 0.62f);
        public static readonly Color Accent = new Color(0.94f, 0.42f, 0.64f);
        public static readonly Color AccentSoft = new Color(1f, 0.86f, 0.92f);
        public static readonly Color Panel = new Color(1f, 1f, 1f, 0.78f);
        public static readonly Color PanelBorder = new Color(0.96f, 0.80f, 0.88f);
        public static readonly Color Slot = new Color(1f, 0.93f, 0.96f, 0.9f);
        public static readonly Color SlotBorder = new Color(0.95f, 0.78f, 0.86f);
        public static readonly Color Coin = new Color(1f, 0.76f, 0.25f);
        public static readonly Color Battle = new Color(1f, 0.55f, 0.65f);
        public static readonly Color Prep = new Color(0.45f, 0.82f, 0.68f);
        public static readonly Color TagColor = new Color(0.96f, 0.58f, 0.74f);
        public static readonly Color BondColor = new Color(0.68f, 0.58f, 0.95f);
        public static readonly Color Dim = new Color(0.25f, 0.15f, 0.25f, 0.45f);

        public static Font Font;

        // ---------- 도형 ----------

        public static void Round(Rect r, Color c, float radius = 16f)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, c, 0f, radius);
        }

        public static void Border(Rect r, Color c, float width = 2f, float radius = 16f)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, c, width, radius);
        }

        public static void PanelBox(Rect r, float radius = 18f) => PanelBox(r, Panel, PanelBorder, radius);

        public static void PanelBox(Rect r, Color fill, Color border, float radius = 18f, float bw = 2f)
        {
            Round(r, fill, radius);
            Border(r, border, bw, radius);
        }

        public static void Bar(Rect r, float t, Color fill, Color back)
        {
            Round(r, back, r.height / 2f);
            if (t > 0f) Round(new Rect(r.x, r.y, Mathf.Max(r.height, r.width * Mathf.Clamp01(t)), r.height), fill, r.height / 2f);
        }

        public static void Circle(Rect r, Color c) => Round(r, c, Mathf.Min(r.width, r.height) / 2f);

        // ---------- 텍스트 ----------

        static readonly Dictionary<int, GUIStyle> Styles = new Dictionary<int, GUIStyle>();

        public static GUIStyle Style(int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, bool bold = false, bool wrap = false)
        {
            int key = size * 1000 + (int)align * 10 + (bold ? 2 : 0) + (wrap ? 1 : 0);
            if (!Styles.TryGetValue(key, out var st))
            {
                st = new GUIStyle
                {
                    fontSize = size,
                    alignment = align,
                    fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                    wordWrap = wrap,
                    richText = true,
                    clipping = TextClipping.Clip,
                };
                Styles[key] = st;
            }
            st.font = Font;
            st.normal.textColor = color;
            return st;
        }

        public static void Label(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, bool bold = false, bool wrap = false) =>
            GUI.Label(r, text, Style(size, color, align, bold, wrap));

        public static float Height(string text, float width, int size, bool bold = false) =>
            Style(size, Text, TextAnchor.UpperLeft, bold, true).CalcHeight(new GUIContent(text), width);

        // ---------- 버튼 ----------

        /// <summary>둥근 버튼. 클릭 시 true.</summary>
        public static bool Button(Rect r, string text, Color fill, Color textColor, int size = 22, float radius = 14f, bool bold = true)
        {
            bool hover = r.Contains(Event.current.mousePosition) && GUI.enabled;
            Round(r, hover ? Color.Lerp(fill, Color.white, 0.25f) : fill, radius);
            Border(r, Color.Lerp(fill, Text, 0.15f), 1.5f, radius);
            Label(r, text, size, textColor, TextAnchor.MiddleCenter, bold);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        public static bool SoftButton(Rect r, string text, int size = 20) =>
            Button(r, text, new Color(1f, 1f, 1f, 0.9f), Text, size);

        public static bool AccentButton(Rect r, string text, int size = 22) =>
            Button(r, text, Accent, Color.white, size);

        // ---------- 이미지 ----------

        /// <summary>
        /// 스프라이트를 rect에 꽉 차게(cover) 그림. focusY: 잘라낼 때 기준 높이 (1 = 위쪽, 얼굴 위주).
        /// </summary>
        public static void SpriteCover(Rect r, Sprite sp, float focusY = 0.5f, float zoom = 1f)
        {
            if (sp == null || Event.current.type != EventType.Repaint) return;
            var tex = sp.texture;
            Rect tr = sp.textureRect;
            float spriteAspect = tr.width / tr.height;
            float rectAspect = r.width / r.height;

            float w = tr.width, h = tr.height;
            if (spriteAspect > rectAspect) w = h * rectAspect; else h = w / rectAspect;
            w /= zoom; h /= zoom;

            float x = tr.x + (tr.width - w) / 2f;
            float y = tr.y + (tr.height - h) * focusY;
            var uv = new Rect(x / tex.width, y / tex.height, w / tex.width, h / tex.height);
            GUI.DrawTextureWithTexCoords(r, tex, uv, true);
        }

        /// <summary>스프라이트를 비율 유지하며 rect 안에 맞춤(contain).</summary>
        public static void SpriteFit(Rect r, Sprite sp)
        {
            if (sp == null || Event.current.type != EventType.Repaint) return;
            var tex = sp.texture;
            Rect tr = sp.textureRect;
            float scale = Mathf.Min(r.width / tr.width, r.height / tr.height);
            var dst = new Rect(0, 0, tr.width * scale, tr.height * scale) { center = r.center };
            var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            GUI.DrawTextureWithTexCoords(dst, tex, uv, true);
        }

        public static string Num(double v)
        {
            if (v >= 1e9) return (v / 1e9).ToString("0.#") + "B";
            if (v >= 1e6) return (v / 1e6).ToString("0.#") + "M";
            if (v >= 1e4) return (v / 1e3).ToString("0.#") + "k";
            return v.ToString("0");
        }

        public static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
