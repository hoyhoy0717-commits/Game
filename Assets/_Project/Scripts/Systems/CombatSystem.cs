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

        FxSystem Fx => _gm.Fx;

        /// <summary>한 번 공격. 스킬이 발동했으면 true (유닛이 스킬 동작을 재생).</summary>
        public bool Attack(Unit u, Enemy target, float dmg, bool crit = false)
        {
            var d = u.Data;
            float chance = d.skillChance * (1f + Mods.skillChancePct);
            bool skill = d.skillType != SkillType.None && _gm.Rng.NextDouble() < chance;
            Vector2 from = (Vector2)u.transform.position + Vector2.up * 0.15f;
            Vector2 at = target.Pos;
            Color c = LineageColors.Of(d);

            if (!skill)
            {
                float delay = Fx.Shot(from, at, c, crit ? 0.3f : 0.22f, crit);
                float dealt = Hit(u, target, dmg);
                if (crit) Fx.Text(at, dealt, new Color(1f, 0.8f, 0.2f), false);
                return false;
            }

            // 스킬: 시전자 발밑 마법진 + 타입별 이펙트
            Fx.MagicCircle((Vector2)u.transform.position + Vector2.down * 0.3f, 1.1f, c, 0.7f);
            float r = d.skillRadius;
            float total = 0f;
            switch (d.skillType)
            {
                case SkillType.Projectile:
                    Fx.Shot(from, at, c, 0.45f, true);
                    total = Hit(u, target, dmg * d.skillValue);
                    break;

                case SkillType.Pierce:
                {
                    var list = Waves.Nearest(target.Pos, 3, 1.5f);
                    Vector2 end = at + (at - from).normalized * 1.2f;
                    Fx.Beam(from, end, c, 0.2f);
                    foreach (var e in list) { Fx.Hit(e.Pos, c, 0.5f); total += Hit(u, e, dmg * d.skillValue); }
                    break;
                }

                case SkillType.Explosion:
                {
                    float rad = Mathf.Max(0.5f, r);
                    float delay = Fx.Shot(from, at, c, 0.35f, true);
                    Fx.Burst(at, rad, c, delay);
                    foreach (var e in Waves.InRadius(target.Pos, rad)) total += Hit(u, e, dmg * d.skillValue);
                    break;
                }

                case SkillType.Chain:
                {
                    float m = d.skillValue;
                    Vector2 prev = from;
                    foreach (var e in Waves.Nearest(target.Pos, 4, 2.5f))
                    {
                        Fx.Beam(prev, e.Pos, c, 0.1f, 0.25f);
                        Fx.Hit(e.Pos, c, 0.45f);
                        prev = e.Pos;
                        total += Hit(u, e, dmg * m);
                        m *= 0.8f;
                    }
                    break;
                }

                case SkillType.Field:
                {
                    float dur = Mathf.Max(0.5f, d.skillDuration);
                    float rad = Mathf.Max(0.5f, r);
                    Fx.MagicCircle(at, rad * 2f, c, dur, 0.55f);
                    total = Hit(u, target, dmg);
                    foreach (var e in Waves.InRadius(target.Pos, rad))
                        e.ApplyBurn(dmg * d.skillValue / dur, dur);
                    break;
                }

                case SkillType.Slow:
                {
                    var ice = new Color(0.6f, 0.85f, 1f);
                    Fx.Shot(from, at, c, 0.3f);
                    Fx.Burst(at, Mathf.Max(0.4f, r), ice);
                    total = Hit(u, target, dmg);
                    foreach (var e in Targets(target, r)) e.ApplySlow(d.skillValue, d.skillDuration);
                    break;
                }

                case SkillType.Stun:
                {
                    Fx.Shot(from, at, c, 0.3f, true);
                    total = Hit(u, target, dmg * (d.skillValue > 0f ? d.skillValue : 1f));
                    foreach (var e in Targets(target, r))
                    {
                        e.ApplyStun(d.skillDuration);
                        Fx.Hit(e.Pos + Vector2.up * 0.35f, new Color(1f, 0.9f, 0.3f), 0.35f, 0.1f);
                    }
                    break;
                }

                case SkillType.ArmorBreak:
                {
                    Fx.Shot(from, at, c, 0.3f);
                    total = Hit(u, target, dmg);
                    foreach (var e in Targets(target, r))
                    {
                        e.ApplyArmorBreak(d.skillValue, d.skillDuration);
                        Fx.Burst(e.Pos, 0.25f, new Color(0.7f, 0.4f, 0.95f), 0.1f);
                    }
                    break;
                }

                case SkillType.PathRewind:
                    Fx.Beam(from, at, c, 0.12f);
                    Fx.Burst(at, 0.4f, c);
                    total = Hit(u, target, dmg);
                    target.Rewind(d.skillValue);
                    break;

                case SkillType.Execute:
                case SkillType.StackOnKill:
                case SkillType.AttackBuff:
                case SkillType.AttackSpeedBuff:
                case SkillType.GoldBuff:
                    // 효과는 상시/처치 시 처리 — 버퍼는 자기 주변 파동
                    if (d.role == Role.Buffer) Fx.Burst(u.transform.position, 1.2f, c);
                    Fx.Shot(from, at, c, 0.3f, true);
                    total = Hit(u, target, dmg);
                    break;

                default:
                    // TODO M4: Unique(시호/클로에/미라이/루시/아야노), Resonance(세이라)
                    Fx.Beam(from, at, c, 0.25f, 0.3f);
                    Fx.Burst(at, 0.8f, c);
                    total = Hit(u, target, dmg * 2f);
                    break;
            }

            if (total > 0f) Fx.Text(at, total, Color.Lerp(c, Color.white, 0.2f), true);
            return true;
        }

        System.Collections.Generic.List<Enemy> Targets(Enemy main, float radius) =>
            radius > 0f ? Waves.InRadius(main.Pos, radius) : new System.Collections.Generic.List<Enemy> { main };

        /// <summary>피해 적용. 실제로 들어간 피해량 반환.</summary>
        public float Hit(Unit u, Enemy e, float dmg)
        {
            if (e == null || !e.Alive) return 0f;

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
            return dealt;
        }
    }
}
