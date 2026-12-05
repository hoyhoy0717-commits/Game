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

    public enum SynergyKind
    {
        Lineage,   // 보석 계열 (핑크·블루…)
        Trait,     // 성향·소속 (아싸, 기분파, 예술인, 다크 컨소트…)
        Link,      // 캐릭터 간 관계: 특정 캐릭터가 특정 동료와 조건을 만족하면 강해짐
    }

    /// <summary>인연(Link) 발동 조건.</summary>
    public enum LinkCondition
    {
        Field,     // 둘 다 필드에 있으면
        Adjacent,  // 붙어 있으면 (8방향)
        SameZone,  // 같은 3×3 구역
        Apart,     // 둘 다 필드에 있지만 다른 구역 (갈라선 사이)
    }

    /// <summary>
    /// 시너지 효과 하나. CSV에서 "M.Atk=10" 처럼 씀.
    ///   M. = 해당 캐릭터(멤버)만, T. = 필드 전원, G. = 게임 전체(경제·적).
    ///   퍼센트 값은 10 = 10%.
    /// </summary>
    public enum SynergyStat
    {
        // ----- 유닛 (M./T.) -----
        Atk,        // 공격력 +%
        Aspd,       // 공격속도 +%
        Crit,       // 치명타 확률 +%
        CritDmg,    // 치명타 피해 +% (기본 200%)
        Skill,      // 스킬 확률 +% (곱연산)
        Boss,       // 보스 피해 +%
        VsDisabled, // 기절·빙결된 적에게 피해 +%
        Ramp,       // 공격할 때마다 공속 +% 누적 (10중첩, 웨이브마다 초기화)
        Freeze,     // 같은 적 4회 타격 시 n초 빙결
        Ignite,     // 피해의 %를 3초간 초당 화상
        Thunder,    // 4번째 공격마다 낙뢰 (공격력 %)
        Chains,     // 낙뢰가 튀는 적 수
        Growth,     // 웨이브가 끝날 때마다 공격력 영구 +% (최대 300%)
        Focus,      // 같은 적 연속 공격 시 중첩당 피해 +% (5중첩)
        Curse,      // 맞은 적이 3초간 받는 피해 +%
        Rewind,     // %확률로 적을 1.5칸 뒤로 (보스 제외)
        Transform,  // n초마다 다음 공격이 반드시 스킬
        Darkness,   // 필드의 적 10마리마다 피해 +%
        Frenzy,     // 필드의 적 10마리마다 공속 +%
        Teamwork,   // 붙어 있는 아군 1명마다 공속 +%
        Lone,       // 붙어 있는 아군이 없으면 피해 +%
        Mood,       // 웨이브마다 기분: 신남(공속) / 화남(공격력) / 침착(치명) +%

        // ----- 게임 전체 (G.) -----
        InterestCap,  // 이자 최대치 +n
        WaveGold,     // 웨이브 종료 코인 +n
        KillCoin,     // 처치당 코인 +n (소수 누적)
        GiftEvery,    // n웨이브마다 선물 상자 (코인/경험치/캐릭터)
        FreeReroll,   // 웨이브마다 무료 새로고침 n회
        XpWave,       // 웨이브마다 경험치 +n
        BossTime,     // 보스 제한시간 +n초
        FieldSlot,    // 배치 수 +n
        BurnSpread,   // 불타는 적이 죽으면 주변으로 번짐
        Meteor,       // 6초마다 유성 (필드 공격력 합 %)
        Execute,      // 체력 % 이하 일반 적 즉사
    }

    public enum StatScope { Members, Team, Global }

    public enum Mood { Calm, Excited, Angry }
}
