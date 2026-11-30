namespace MagicalGirlDefense.Data
{
    public enum Grade { Common, Rare, Epic, Legendary, Mythic, Transcendent }

    public enum Element { Fire, Water, Wind, Light }

    public enum Role { SingleDps, AoeDps, Debuffer, Buffer }

    public enum SkillType
    {
        None,
        Projectile,   // 단일탄
        Pierce,       // 관통
        Explosion,    // 범위폭발
        Chain,        // 연쇄
        Field,        // 장판(DoT)
        Slow,         // 둔화
        Stun,         // 기절
        ArmorBreak,   // 방깎
        AttackSpeedBuff,
        GoldBuff,
        Unique        // 신화/초월 전용
    }
}
