using UnityEngine;

namespace MagicalGirlDefense.Data
{
    [CreateAssetMenu(menuName = "MagicalGirl/Character", fileName = "Character")]
    public class CharacterData : ScriptableObject
    {
        [Header("기본")]
        public string id;
        public string displayName;
        public Grade grade;
        public Element element;
        public Role role;
        [TextArea] public string description;
        public Sprite sprite;

        [Header("공격")]
        public float attack = 10f;
        public float attackSpeed = 1f;   // 초당 공격 횟수
        public float range = 2.5f;       // 월드 유닛

        [Header("스킬")]
        public SkillType skillType;
        [Range(0f, 1f)] public float skillChance;
        public float skillValue;         // 데미지 배율 / 둔화율 / 버프량 등 타입별 의미
        public float skillRadius;
        public float skillDuration;

        public float Dps => attack * attackSpeed;
    }
}
