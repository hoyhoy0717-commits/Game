using MagicalGirlDefense.Core;
using MagicalGirlDefense.Data;
using MagicalGirlDefense.Entities;
using UnityEngine;

namespace MagicalGirlDefense.Systems
{
    public class CombatSystem
    {
        readonly GameManager _gm;
        public CombatSystem(GameManager gm) { _gm = gm; }

        Modifiers Mods => _gm.Synergy.Mods;
        WaveSystem Waves => _gm.Waves;

        public void Attack(Unit u, Enemy target, float dmg)
        {
            var d = u.Data;
            float chance = d.skillChance * (1f + Mods.skillChancePct);
            bool skill = d.skillType != SkillType.None && _gm.Rng.NextDouble() < chance;
            if (!skill)
            {
                Hit(u, target, dmg);
                return;
            }

            float r = d.skillRadius;
            switch (d.skillType)
            {
                case SkillType.Projectile:
                    Hit(u, target, dmg * d.skillValue);
                    break;

                case SkillType.Pierce:
                    foreach (var e in Waves.Nearest(target.Pos, 3, 1.5f)) Hit(u, e, dmg * d.skillValue);
                    break;

                case SkillType.Explosion:
                    foreach (var e in Waves.InRadius(target.Pos, Mathf.Max(0.5f, r))) Hit(u, e, dmg * d.skillValue);
                    break;

                case SkillType.Chain:
                {
                    float m = d.skillValue;
                    foreach (var e in Waves.Nearest(target.Pos, 4, 2.5f))
                    {
                        Hit(u, e, dmg * m);
                        m *= 0.8f;
                    }
                    break;
                }

                case SkillType.Field:
                {
                    float dur = Mathf.Max(0.5f, d.skillDuration);
                    Hit(u, target, dmg);
                    foreach (var e in Waves.InRadius(target.Pos, Mathf.Max(0.5f, r)))
                        e.ApplyBurn(dmg * d.skillValue / dur, dur);
                    break;
                }

                case SkillType.Slow:
                    Hit(u, target, dmg);
                    foreach (var e in Targets(target, r)) e.ApplySlow(d.skillValue, d.skillDuration);
                    break;

                case SkillType.Stun:
                    Hit(u, target, dmg * (d.skillValue > 0f ? d.skillValue : 1f));
                    foreach (var e in Targets(target, r)) e.ApplyStun(d.skillDuration);
                    break;

                case SkillType.ArmorBreak:
                    Hit(u, target, dmg);
                    foreach (var e in Targets(target, r)) e.ApplyArmorBreak(d.skillValue, d.skillDuration);
                    break;

                case SkillType.PathRewind:
                    Hit(u, target, dmg);
                    target.Rewind(d.skillValue);
                    break;

                case SkillType.Execute:
                case SkillType.StackOnKill:
                case SkillType.AttackBuff:
                case SkillType.AttackSpeedBuff:
                case SkillType.GoldBuff:
                    Hit(u, target, dmg); // 효과는 상시/처치 시 처리
                    break;

                default:
                    // TODO M4: Unique(시호/클로에/미라이/루시/아야노), Resonance(세이라)
                    Hit(u, target, dmg * 2f);
                    break;
            }
        }

        System.Collections.Generic.List<Enemy> Targets(Enemy main, float radius) =>
            radius > 0f ? Waves.InRadius(main.Pos, radius) : new System.Collections.Generic.List<Enemy> { main };

        public void Hit(Unit u, Enemy e, float dmg)
        {
            if (e == null || !e.Alive) return;

            if (e.IsBoss)
            {
                float bossBonus = Mods.bossDamagePct;
                if (u.Data.id == "tachibana_shiho") bossBonus += u.Data.skillValue;
                dmg *= 1f + bossBonus;
            }

            float def = Mathf.Max(0f, e.Defense - Mods.enemyArmorReduce - e.ArmorBreak);
            dmg = Mathf.Max(dmg * 0.1f, dmg - def);

            if (Mods.burnPct > 0f) e.ApplyBurn(dmg * Mods.burnPct, 2f);
            if (Mods.rewindChance > 0f && _gm.Rng.NextDouble() < Mods.rewindChance) e.Rewind(1f);

            float dealt = Mathf.Min(dmg, e.Hp);
            u.TotalDamage += dealt;
            _gm.Dps.Add(dealt);

            bool killed = e.TakeDamage(dmg);
            if (!killed && !e.IsBoss)
            {
                float th = Mods.executeThreshold;
                if (u.Data.skillType == SkillType.Execute) th = Mathf.Max(th, u.Data.skillValue);
                if (th > 0f && e.Hp <= e.MaxHp * th) killed = e.TakeDamage(e.Hp + 1f);
            }

            if (killed)
            {
                u.OnKill();
                Waves.OnEnemyKilled(e);
            }
        }
    }
}
