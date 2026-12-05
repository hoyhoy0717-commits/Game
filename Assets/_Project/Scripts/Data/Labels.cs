using System.Collections.Generic;

namespace MagicalGirlDefense.Data
{
    /// <summary>화면 표시용 한글 이름.</summary>
    public static class Labels
    {
        public static string Tier(Tier t) => t switch
        {
            Data.Tier.Common => "커먼",
            Data.Tier.Uncommon => "언커먼",
            Data.Tier.Rare => "레어",
            Data.Tier.Epic => "에픽",
            Data.Tier.Legend => "레전드",
            _ => t.ToString()
        };

        public static string Lineage(Lineage l) => l switch
        {
            Data.Lineage.Pink => "핑크",
            Data.Lineage.Blue => "블루",
            Data.Lineage.Red => "레드",
            Data.Lineage.Yellow => "옐로",
            Data.Lineage.Green => "그린",
            Data.Lineage.White => "화이트",
            Data.Lineage.Purple => "퍼플",
            Data.Lineage.Boundary => "경계",
            Data.Lineage.Star => "별",
            Data.Lineage.Black => "흑",
            Data.Lineage.Gray => "그레이",
            Data.Lineage.Jasper => "재스퍼",
            Data.Lineage.Rainbow => "레인보우",
            _ => "-"
        };

        public static string Tag(string tag) => tag switch
        {
            "Outsider" => "아싸",
            "Moody" => "기분파",
            "Artist" => "예술인",
            "Wealthy" => "재테크",
            "PartTimer" => "알바생",
            "Veteran" => "베테랑",
            "Leader" => "리더",
            "DarkConsort" => "다크 컨소트",
            "Class2A" => "2-A",
            "Rookie" => "신참",
            "Avenger" => "복수자",
            "Berserker" => "광전사",
            "Support" => "서포터",
            _ => tag
        };

        public static string Mood(Mood m) => m switch
        {
            Data.Mood.Excited => "신남 (공속)",
            Data.Mood.Angry => "화남 (공격력)",
            _ => "침착 (치명타)"
        };

        public static string Condition(LinkCondition c) => c switch
        {
            LinkCondition.Adjacent => "붙어 있으면",
            LinkCondition.SameZone => "같은 구역이면",
            LinkCondition.Apart => "다른 구역이면",
            _ => "함께 필드에 있으면"
        };

        public static string Role(Role r) => r switch
        {
            Data.Role.SingleDps => "딜러",
            Data.Role.AoeDps => "광역",
            Data.Role.Debuffer => "디버퍼",
            Data.Role.Buffer => "버퍼",
            _ => r.ToString()
        };

        public static string Skill(SkillType t) => t switch
        {
            SkillType.Projectile => "강화탄",
            SkillType.Pierce => "관통",
            SkillType.Explosion => "범위 폭발",
            SkillType.Chain => "연쇄",
            SkillType.Field => "장판",
            SkillType.Slow => "둔화",
            SkillType.Stun => "기절",
            SkillType.ArmorBreak => "방어력 감소",
            SkillType.AttackBuff => "공격력 오라",
            SkillType.AttackSpeedBuff => "공속 오라",
            SkillType.GoldBuff => "코인 획득",
            SkillType.PathRewind => "되돌리기",
            SkillType.StackOnKill => "처치 강화",
            SkillType.Execute => "즉사",
            SkillType.Resonance => "공명",
            SkillType.Unique => "고유",
            _ => "-"
        };

        public static string RoleIconId(Role r) => "role_" + r.ToString().ToLowerInvariant();
    }

    /// <summary>보스 이름·대사 (이미지는 GameDatabase.enemies).</summary>
    public static class BossInfo
    {
        static readonly Dictionary<string, (string name, string line)> Info = new Dictionary<string, (string, string)>
        {
            { "kaijin", ("괴인", "크아아—! 마력의 냄새다!") },
            { "pathos", ("파토스", "절망하는 얼굴을 보여 주시죠.") },
            { "masked_girls", ("마스크드 걸즈", "우리는… 진짜가 될 거야.") },
            { "nemesis", ("네메시스", "더! 더 아프게 해 봐!") },
            { "darkshroud_titan", ("다크슈라우드 타이탄", "(땅이 울린다)") },
            { "aporia", ("아포리아", "질서를 어지럽히는 자에게 벌을.") },
            { "masked_girls_elite", ("마스크드 걸즈 정예", "원본보다 강한 복제품도 있는 법이야.") },
            { "thanatos", ("타나토스", "의지를 보여라.") },
            { "darkshroud_legion", ("다크슈라우드 군단", "(검은 장막이 거리를 뒤덮는다)") },
            { "tragoedia", ("마왕 트라고에디아", "비극의 막을 올리지.") },
        };

        public static IEnumerable<string> Ids => Info.Keys;
        public static string Name(string id) => id != null && Info.TryGetValue(id, out var v) ? v.name : id;
        public static string Line(string id) => id != null && Info.TryGetValue(id, out var v) ? v.line : "";
    }
}
