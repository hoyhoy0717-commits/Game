namespace MagicalGirlDefense.Data
{
    /// <summary>소환 확률 등급. 성급(★)과는 별개.</summary>
    public enum Tier { Common, Rare, Epic, Legendary, Mythic }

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
        GoldBuff,        // 골드 획득
        PathRewind,      // 적을 경로 뒤로 되돌림
        StackOnKill,     // 처치 시 공격력 누적
        Execute,         // 체력 n% 이하 즉사(보스 제외)
        Resonance,       // 인접 아군 계열 복사
        Unique           // 캐릭터 전용 로직 (id로 분기)
    }

    public enum SynergyKind { Lineage, Tag, Bond }

    public enum SynergyEffect
    {
        AttackPercent,
        AttackSpeedPercent,
        RangePercent,
        CritChance,
        SkillChancePercent,
        EnemySlowPercent,
        EnemyArmorReduce,
        BurnDps,             // 공격력 대비 초당 %
        GoldPerKill,
        BossDamagePercent,
        ExecuteThreshold,
        PathRewindChance,
        Custom               // id로 분기
    }
}
