using System.Collections.Generic;
using UnityEngine;

namespace MagicalGirlDefense.Data
{
    /// <summary>
    /// {id}_sheet.png 한 장을 런타임에 칸으로 자름 (임포트 설정 불필요).
    /// 규격: 4열 × 3줄, 1줄 대기 / 2줄 공격 / 3줄 스킬, 발끝은 칸 아래에서 10/256 지점.
    /// Tools/normalize_sheets.py 로 만든 시트가 이 규격.
    /// </summary>
    public static class SpriteSheet
    {
        public const int Cols = 4, Rows = 3;
        public const int Idle = 0, Attack = 1, Skill = 2;
        public const float FootPivot = 10f / 256f;

        static readonly Dictionary<string, Sprite[]> Cache = new Dictionary<string, Sprite[]>();

        public static Sprite[] Slice(Sprite sheet, string key)
        {
            if (sheet == null) return null;
            key = key + "#" + sheet.GetInstanceID();
            if (Cache.TryGetValue(key, out var cached)) return cached;

            var tex = sheet.texture;
            Rect r = sheet.textureRect;
            float w = r.width / Cols, h = r.height / Rows;
            var frames = new Sprite[Cols * Rows];
            for (int row = 0; row < Rows; row++)
            for (int col = 0; col < Cols; col++)
            {
                // 텍스처 좌표는 아래가 0 → 1줄(대기)이 맨 위
                var rect = new Rect(r.x + col * w, r.y + r.height - (row + 1) * h, w, h);
                var sp = Sprite.Create(tex, rect, new Vector2(0.5f, FootPivot), w, 0, SpriteMeshType.FullRect);
                sp.name = $"{sheet.name}_{row}_{col}";
                frames[row * Cols + col] = sp;
            }
            return Cache[key] = frames;
        }

        public static Sprite Frame(Sprite[] frames, int row, int col) =>
            frames == null ? null : frames[Mathf.Clamp(row, 0, Rows - 1) * Cols + Mathf.Clamp(col, 0, Cols - 1)];
    }
}
