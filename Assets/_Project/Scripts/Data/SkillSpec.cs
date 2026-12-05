using System.Collections.Generic;

namespace MagicalGirlDefense.Data
{
    /// <summary>
    /// 유닛이 실제로 쓰는 공격·스킬 수치. 보통은 CharacterData 그대로,
    /// 모습이 바뀌는 캐릭터(세이라)는 모습마다 다른 값을 씀.
    /// </summary>
    public class SkillSpec
    {
        public string formName;          // 모습 이름 (기본이면 null)
        public string description;
        public Lineage color = Lineage.None;   // 이펙트 색 (None이면 캐릭터 계열색)
        public float attackMul = 1f, speedMul = 1f, range;
        public SkillType type;
        public float chance, value, radius, duration;

        public static SkillSpec From(CharacterData d) => new SkillSpec
        {
            description = d.description,
            range = d.range,
            type = d.skillType,
            chance = d.skillChance,
            value = d.skillValue,
            radius = d.skillRadius,
            duration = d.skillDuration,
        };
    }

    /// <summary>
    /// 아야세 세이라 (Spectral Opal): 붙어 있는 아군의 계열에 공명해 모습·무기·속성이 바뀜.
    /// 인접 아군 중 가장 많은 계열의 모습이 됨 (동률이면 enum 순서가 앞인 계열). 혼자면 오팔(기본).
    /// 그림: Art/Characters/ayase_seira_{계열 소문자}_sd.png (화이트는 실버(gray) 그림 공유)
    /// </summary>
    public static class SeiraForms
    {
        public const string Id = "ayase_seira";

        static readonly Dictionary<Lineage, SkillSpec> Table = new Dictionary<Lineage, SkillSpec>
        {
            [Lineage.None] = new SkillSpec
            {
                formName = "오팔", description = "빈 그릇: 옆에 아군이 없으면 약한 프리즘 탄만 쏨",
                range = 2.5f, type = SkillType.Projectile, chance = 0.15f, value = 1.5f,
            },
            [Lineage.Pink] = new SkillSpec
            {
                formName = "하트 공명", description = "영혼 공명: 주변 아군 공격력 +15%",
                color = Lineage.Pink, range = 2.5f, attackMul = 0.8f,
                type = SkillType.AttackBuff, chance = 0.2f, value = 0.15f, radius = 1.5f,
            },
            [Lineage.Blue] = new SkillSpec
            {
                formName = "사파이어 공명", description = "얼음 화살: 주변 적 35% 둔화 1.5초",
                color = Lineage.Blue, range = 2.8f,
                type = SkillType.Slow, chance = 0.3f, value = 0.35f, radius = 1f, duration = 1.5f,
            },
            [Lineage.Red] = new SkillSpec
            {
                formName = "스칼렛 공명", description = "불꽃 장판: 3초간 공격력 120% 화상",
                color = Lineage.Red, range = 2.3f, attackMul = 1.1f,
                type = SkillType.Field, chance = 0.25f, value = 1.2f, radius = 0.9f, duration = 3f,
            },
            [Lineage.Yellow] = new SkillSpec
            {
                formName = "라이트닝 공명", description = "번개 주먹: 빠른 공격 + 4명 연쇄 번개",
                color = Lineage.Yellow, range = 2.2f, speedMul = 1.35f,
                type = SkillType.Chain, chance = 0.3f, value = 1.2f,
            },
            [Lineage.Green] = new SkillSpec
            {
                formName = "에메랄드 공명", description = "바람의 망토: 주변 아군 공속 +12%",
                color = Lineage.Green, range = 2.5f, attackMul = 0.8f,
                type = SkillType.AttackSpeedBuff, chance = 0.2f, value = 0.12f, radius = 1.5f,
            },
            [Lineage.White] = new SkillSpec
            {
                formName = "플래티넘 공명", description = "백은의 칼날: 근거리 강타 + 방어력 25% 감소 3초",
                color = Lineage.White, range = 1.8f, attackMul = 1.4f,
                type = SkillType.ArmorBreak, chance = 0.3f, value = 0.25f, duration = 3f,
            },
            [Lineage.Purple] = new SkillSpec
            {
                formName = "문스톤 공명", description = "달빛 창: 적 3명 관통 180%",
                color = Lineage.Purple, range = 3.2f,
                type = SkillType.Pierce, chance = 0.25f, value = 1.8f,
            },
            [Lineage.Boundary] = new SkillSpec
            {
                formName = "인디고 공명", description = "경계의 문: 적을 1.5칸 뒤로 보냄",
                color = Lineage.Boundary, range = 3f, attackMul = 0.9f,
                type = SkillType.PathRewind, chance = 0.15f, value = 1.5f,
            },
            [Lineage.Star] = new SkillSpec
            {
                formName = "스타라이트 공명", description = "별자리 포격: 먼 사거리, 범위 220% 폭발",
                color = Lineage.Star, range = 3.6f, speedMul = 0.8f,
                type = SkillType.Explosion, chance = 0.2f, value = 2.2f, radius = 1f,
            },
            [Lineage.Black] = new SkillSpec
            {
                formName = "미드나잇 공명", description = "그림자 낫: 체력 15% 이하 일반 적 즉사",
                color = Lineage.Black, range = 2f, speedMul = 1.2f,
                type = SkillType.Execute, chance = 0f, value = 0.15f,
            },
            [Lineage.Gray] = new SkillSpec
            {
                formName = "헤마타이트 공명", description = "단련의 강철: 근거리 강타 + 방어력 25% 감소 3초",
                color = Lineage.Gray, range = 1.8f, attackMul = 1.4f,
                type = SkillType.ArmorBreak, chance = 0.3f, value = 0.25f, duration = 3f,
            },
            [Lineage.Jasper] = new SkillSpec
            {
                formName = "재스퍼 공명", description = "덩굴 올가미: 주변 적 0.8초 묶음",
                color = Lineage.Jasper, range = 2.2f,
                type = SkillType.Stun, chance = 0.2f, value = 1.2f, radius = 0.6f, duration = 0.8f,
            },
        };

        /// <summary>계열 → 그림 파일 이름 조각 (화이트는 실버 그림 공유).</summary>
        public static string SpriteKey(Lineage l) => l == Lineage.White ? "gray" : l.ToString().ToLowerInvariant();

        public static bool Has(Lineage l) => Table.ContainsKey(l);

        public static SkillSpec Get(Lineage form) => Table.TryGetValue(form, out var s) ? s : Table[Lineage.None];

        public static IEnumerable<KeyValuePair<Lineage, SkillSpec>> All => Table;

        /// <summary>인접 아군 계열 목록에서 모습 결정.</summary>
        public static Lineage Pick(IEnumerable<CharacterData> neighbors)
        {
            var count = new Dictionary<Lineage, int>();
            foreach (var n in neighbors)
                foreach (var l in n.lineages)
                    if (l != Lineage.None && l != Lineage.Rainbow && Table.ContainsKey(l))
                        count[l] = count.TryGetValue(l, out var c) ? c + 1 : 1;
            Lineage best = Lineage.None;
            int bestN = 0;
            foreach (var kv in count)
                if (kv.Value > bestN || (kv.Value == bestN && kv.Key < best)) { best = kv.Key; bestN = kv.Value; }
            return best;
        }
    }
}
