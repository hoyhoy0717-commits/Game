using System.Collections.Generic;
using UnityEngine;

namespace MagicalGirlDefense.Data
{
    [CreateAssetMenu(menuName = "MagicalGirl/Character", fileName = "Character")]
    public class CharacterData : ScriptableObject
    {
        public const int MaxStar = 3;
        public const int MergeCount = 3;

        [Header("기본")]
        public string id;
        public string displayName;
        public string magicalName;
        public Tier tier;
        public List<Lineage> lineages = new List<Lineage>();
        public List<string> tags = new List<string>();   // MagicalGirl, DarkConsort, Class2A, FirstGen, Rookie ...
        public Role role;
        [TextArea] public string description;
        public Sprite portrait;   // {id}_card.png  카드 일러스트
        public Sprite sprite;     // {id}_sd.png    SD 한 장 (코드 모션)
        public Sprite sheet;      // {id}_sheet.png 4열×3줄 모션 시트 (있으면 우선)
        [Tooltip("모습이 바뀌는 캐릭터(세이라)용: 계열 enum 순서대로 {id}_{계열}_sd.png")]
        public Sprite[] formSprites;

        public Sprite FormSprite(Lineage l)
        {
            int i = (int)l;
            return formSprites != null && i > 0 && i < formSprites.Length && formSprites[i] != null ? formSprites[i] : null;
        }

        [System.NonSerialized] Sprite[] _frames;

        /// <summary>시트를 자른 12프레임 (0~3 대기, 4~7 공격, 8~11 스킬). 시트가 없으면 null.</summary>
        public Sprite[] Frames => sheet == null ? null : (_frames ??= SpriteSheet.Slice(sheet, id));

        /// <summary>필드에 서 있는 모습: SD 한 장 → 시트 첫 프레임 → null.</summary>
        public Sprite FieldSprite => sprite != null ? sprite : Frames?[0];

        /// <summary>UI 얼굴/카드용: 카드 일러스트 → SD → 시트 첫 프레임.</summary>
        public Sprite CardArt => portrait != null ? portrait : FieldSprite;

        [Header("1성 기준 공격")]
        public float attack = 10f;
        public float attackSpeed = 1f;   // 초당 공격 횟수
        public float range = 2.5f;       // 월드 유닛

        [Header("스킬")]
        public SkillType skillType;
        [Range(0f, 1f)] public float skillChance;
        public float skillValue;         // 타입별 의미: 데미지 배율 / 둔화율 / 버프량 / 즉사 기준 등
        public float skillRadius;
        public float skillDuration;

        /// <summary>성급별 공격력 배율. 1★ → 2★ → 3★</summary>
        public static float StarMultiplier(int star) => star switch
        {
            1 => 1f,
            2 => 2.2f,
            3 => 5f,
            _ => 1f
        };

        public float AttackAt(int star) => attack * StarMultiplier(star);
        public float DpsAt(int star) => AttackAt(star) * attackSpeed;

        /// <summary>상점 구매 비용 (1~5 코인)</summary>
        public int Cost => (int)tier + 1;

        /// <summary>판매 시 환급: 투입한 1성 개수 × 비용</summary>
        public int SellValue(int star) => Cost * (int)Mathf.Pow(MergeCount, star - 1);

        public bool HasLineage(Lineage l) => lineages.Contains(l);
        public bool HasTag(string t) => tags.Contains(t);
    }
}
