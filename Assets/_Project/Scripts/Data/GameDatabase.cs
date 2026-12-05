using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MagicalGirlDefense.Data
{
    /// <summary>id로 찾는 이미지 묶음 (배경, 적, UI 아이콘).</summary>
    [Serializable]
    public class ArtEntry
    {
        public string id;
        public string displayName;
        public Sprite sprite;
        public Sprite portrait;
    }

    /// <summary>
    /// 런타임에서 쓰는 모든 데이터 묶음. Resources/GameDatabase.asset 으로 로드.
    /// Tools > MagicalGirl > Import All 이 자동 생성.
    /// </summary>
    [CreateAssetMenu(menuName = "MagicalGirl/GameDatabase", fileName = "GameDatabase")]
    public class GameDatabase : ScriptableObject
    {
        public const string ResourcePath = "GameDatabase";

        public List<CharacterData> characters = new List<CharacterData>();
        public List<SynergyData> synergies = new List<SynergyData>();
        public WaveTable waveTable;
        public ShopConfig shop;

        [Header("이미지 (없으면 코드가 도형으로 대체)")]
        public List<ArtEntry> backgrounds = new List<ArtEntry>();
        public List<ArtEntry> enemies = new List<ArtEntry>();
        public List<ArtEntry> ui = new List<ArtEntry>();
        public List<ArtEntry> fx = new List<ArtEntry>();
        public Font font;

        Dictionary<Tier, List<CharacterData>> _byTier;

        public List<CharacterData> ByTier(Tier tier)
        {
            if (_byTier == null)
            {
                _byTier = new Dictionary<Tier, List<CharacterData>>();
                foreach (Tier t in Enum.GetValues(typeof(Tier)))
                    _byTier[t] = characters.Where(c => c != null && c.tier == t).ToList();
            }
            return _byTier[tier];
        }

        public CharacterData Get(string id) => characters.FirstOrDefault(c => c != null && c.id == id);

        public static ArtEntry Find(List<ArtEntry> list, string id) =>
            list?.FirstOrDefault(e => e != null && e.id == id);

        public Sprite UiIcon(string id) => Find(ui, id)?.sprite;
        public Sprite FxSprite(string id)
        {
            var sp = Find(fx, id)?.sprite;
            return sp != null ? sp : null;   // Unity의 '가짜 null'을 진짜 null로 (?? 연산용)
        }

        /// <summary>공용 이펙트 이미지 (Art/FX/{id}.png, 흰색으로 그리면 코드가 계열색으로 물들임).</summary>
        public static readonly string[] FxIds = { "fx_glow", "fx_spark", "fx_ring", "fx_circle", "fx_beam" };

        // ---------- 기본 목록 (임포터가 이 id로 Art 폴더를 찾음) ----------

        public static readonly (string id, string name)[] BackgroundIds =
        {
            ("city", "도시"), ("school", "학교"), ("park", "공원"), ("barrier", "결계"),
        };

        public static readonly string[] UiIds =
        {
            "coin", "star", "reroll", "role_singledps", "role_aoedps", "role_debuffer", "role_buffer",
        };
    }
}
