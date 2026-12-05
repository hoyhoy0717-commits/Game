namespace MagicalGirlDefense.Data
{
    /// <summary>상점 등급. 구매 비용 = (int)tier + 1 코인. 성급(★)과는 별개.</summary>
    public enum Tier { Common, Uncommon, Rare, Epic, Legend }

    /// <summary>마법소녀 계열(보석 색). 이중 계열 캐릭터는 2개를 가짐.</summary>
    public enum Lineage
    {
        None,
        Pink,      // Heart/Morganite/Spirit
        Blue,      // Sapphire/Lapis/Aquamarine/Azurite/Larimar
        Red,       // Scarlet/Ruby/Sparkle/Pyrostilpnite
        Yellow,    // Lightning/Electrum/Amber/Topaz/Heliodor
        Green,     // Emerald/Fluorite/Turquoise
        White,     // Platinum/Quartz/Phantom/Blade/Opal/Diamond
        Purple,    // Violet/Amethyst/Moonstone
        Boundary,  // Indigo/Iolite/Tanzanite
        Star,      // Starlight/Comet
        Black,     // Black/Midnight
        Gray,      // Hematite
        Jasper,    // Earth-Flora
        Rainbow    // 모든 계열 시너지 +1
    }

    public enum Role { SingleDps, AoeDps, Debuffer, Buffer }

    public enum SkillType
    {
        None,
        Projectile,      // 강화탄
        Pierce,          // 관통
        Explosion,       // 범위폭발
        Chain,           // 연쇄
        Field,           // 장판(DoT)
        Slow,            // 둔화
        Stun,            // 기절
        ArmorBreak,      // 방깎
        AttackBuff,      // 주변 아군 공격력
        AttackSpeedBuff, // 주변 아군 공속
        GoldBuff,        // 웨이브 종료 코인 (★당 skillValue)
        PathRewind,      // 적을 경로 뒤로 되돌림
        StackOnKill,     // 처치 시 공격력 누적
        Execute,         // 체력 n% 이하 즉사(보스 제외)
        Resonance,       // 인접 아군 계열 복사
        Unique           // 캐릭터 전용 로직 (id로 분기)
    }

    public enum SynergyKind { Lineage, Tag, Bond }

    /// <summary>
    /// 시너지 효과. 대부분 "전용 규칙"이라 단순 능력치 증가가 아님.
    /// 값(values)의 의미는 효과마다 다름 — synergies.csv 설명의 {v} 자리에 표시.
    /// </summary>
    public enum SynergyEffect
    {
        // --- 기본 능력치 (인연용) ---
        AttackPercent,       // 공격력 +v%
        AttackSpeedPercent,  // 공격속도 +v%
        CritChance,          // 치명타 확률 +v% (치명 2배)
        SkillChancePercent,  // 스킬 확률 +v% (곱연산)
        BossDamagePercent,   // 보스 피해 +v%

        // --- 계열 전용 규칙 ---
        Ramp,                // 핑크: 공격할 때마다 공속 +v% 누적 (최대 10중첩, 웨이브마다 초기화)
        Freeze,              // 블루: 같은 적 4회 타격 시 v초 빙결
        Ignite,              // 레드: 타격 피해의 v%를 초당 화상(3초), 불탄 적이 죽으면 주변으로 번짐
        Thunder,             // 옐로: 4번째 공격마다 낙뢰가 적 여러 명에게 연쇄 (공격력 v%)
        Growth,              // 그린: 웨이브가 끝날 때마다 공격력 영구 +v% (최대 +300%)
        Focus,               // 화이트: 같은 적을 연속 공격할수록 피해 +v% (최대 5중첩)
        Curse,               // 퍼플: 맞은 적은 3초간 모든 피해 +v% 받음
        Rewind,              // 경계: v% 확률로 적을 경로 1.5칸 뒤로 (보스 제외)
        Meteor,              // 별: 6초마다 적이 가장 많은 곳에 유성 (필드 전체 공격력 합 v%)
        Execute,             // 흑: 체력 v% 이하 일반 적 즉사

        // --- 소속·인연 전용 규칙 ---
        Transform,           // 마법소녀: v초마다 다음 공격이 반드시 스킬
        Darkness,            // 다크 컨소트: 필드의 적 10마리마다 피해 +v%
        Teamwork,            // 2학년 A반: 붙어 있는(8방향) 아군 1명마다 공속 +v%
        KillCoin,            // 신참·사파이어: 처치당 코인 +v (소수는 누적)
        VsDisabled,          // 기절·빙결된 적에게 피해 +v%
        WaveIncome,          // 웨이브 종료 시 코인 +v
    }

    /// <summary>시너지가 누구에게 적용되나.</summary>
    public enum SynergyScope
    {
        Members,             // 해당 계열/소속/인연 캐릭터만
        Team,                // 필드 위 모든 유닛
    }
}
