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

        static readonly Color ThunderColor = new Color(1f, 0.9f, 0.35f);
        float _meteorTimer;
        const float MeteorInterval = 6f;

        /// <summary>
        /// 한 번 공격. 스킬이 발동했으면 true (유닛이 스킬 동작을 재생).
        /// force: 마법소녀 변신처럼 스킬을 반드시 발동.
        /// </summary>
        public bool Attack(Unit u, Enemy target, float dmg, bool crit = false, bool force = false)
        {
            var d = u.Skill;
            var m = u.Mods;

            // 공격 전체에 붙는 배율: 화이트 연속 공격, 다크 컨소트 어둠
            int focus = u.NextFocus(target);
            float lone = m.lonePct > 0f && m.neighbors == 0 ? m.lonePct : 0f;   // 아싸
            dmg *= 1f + m.focusPct * focus + m.darknessPct * (Waves.AliveCount / 10) + lone;

            float chance = d.chance * (1f + m.skillChancePct);
            bool skill = d.type != SkillType.None && d.chance > 0f && (force || _gm.Rng.NextDouble() < chance);
            Vector2 from = (Vector2)u.transform.position + Vector2.up * 0.15f;
            Vector2 at = target.Pos;
            Color c = d.color != Lineage.None ? LineageColors.Of(d.color) : LineageColors.Of(u.Data);

            if (u.ThunderTurn) Thunder(u, target, u.CurrentAttack(_gm) * m.thunderPct, Mathf.Max(1, m.thunderChains));

            if (!skill)
            {
                Fx.Shot(from, at, c, crit ? 0.3f : 0.22f, crit);
                float dealt = Hit(u, target, dmg);
                if (crit) Fx.Text(at, dealt, new Color(1f, 0.8f, 0.2f), false);
                return false;
            }

            // 스킬: 시전자 발밑 마법진 + 타입별 이펙트 (변신이면 더 크게)
            Fx.MagicCircle((Vector2)u.transform.position + Vector2.down * 0.3f, force ? 1.6f : 1.1f, force ? Color.Lerp(c, Color.white, 0.4f) : c, 0.7f);
            float r = d.radius;
            float total = 0f;
            switch (d.type)
            {
                case SkillType.Projectile:
                    Fx.Shot(from, at, c, 0.45f, true);
                    total = Hit(u, target, dmg * d.value);
                    break;

                case SkillType.Pierce:
                {
                    var list = Waves.Nearest(target.Pos, 3, 1.5f);
                    Vector2 end = at + (at - from).normalized * 1.2f;
                    Fx.Beam(from, end, c, 0.2f);
                    foreach (var e in list) { Fx.Hit(e.Pos, c, 0.5f); total += Hit(u, e, dmg * d.value); }
                    break;
                }

                case SkillType.Explosion:
                {
                    float rad = Mathf.Max(0.5f, r);
                    float delay = Fx.Shot(from, at, c, 0.35f, true);
                    Fx.Burst(at, rad, c, delay);
                    foreach (var e in Waves.InRadius(target.Pos, rad)) total += Hit(u, e, dmg * d.value);
                    break;
                }

                case SkillType.Chain:
                {
                    float mul = d.value;
                    Vector2 prev = from;
                    foreach (var e in Waves.Nearest(target.Pos, 4, 2.5f))
                    {
                        Fx.Beam(prev, e.Pos, c, 0.1f, 0.25f);
                        Fx.Hit(e.Pos, c, 0.45f);
                        prev = e.Pos;
                        total += Hit(u, e, dmg * mul);
                        mul *= 0.8f;
                    }
                    break;
                }

                case SkillType.Field:
                {
                    float dur = Mathf.Max(0.5f, d.duration);
                    float rad = Mathf.Max(0.5f, r);
                    Fx.MagicCircle(at, rad * 2f, c, dur, 0.55f);
                    total = Hit(u, target, dmg);
                    foreach (var e in Waves.InRadius(target.Pos, rad))
                        e.ApplyBurn(dmg * d.value / dur, dur);
                    break;
                }

                case SkillType.Slow:
                {
                    var ice = new Color(0.6f, 0.85f, 1f);
                    Fx.Shot(from, at, c, 0.3f);
                    Fx.Burst(at, Mathf.Max(0.4f, r), ice);
                    total = Hit(u, target, dmg);
                    foreach (var e in Targets(target, r)) e.ApplySlow(d.value, d.duration);
                    break;
                }

                case SkillType.Stun:
                {
                    Fx.Shot(from, at, c, 0.3f, true);
                    total = Hit(u, target, dmg * (d.value > 0f ? d.value : 1f));
                    foreach (var e in Targets(target, r))
                    {
                        e.ApplyStun(d.duration);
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
                        e.ApplyArmorBreak(d.value, d.duration);
                        Fx.Burst(e.Pos, 0.25f, new Color(0.7f, 0.4f, 0.95f), 0.1f);
                    }
                    break;
                }

                case SkillType.PathRewind:
                    Fx.Beam(from, at, c, 0.12f);
                    Fx.Burst(at, 0.4f, c);
                    total = Hit(u, target, dmg);
                    target.Rewind(d.value);
                    break;

                case SkillType.Execute:
                case SkillType.StackOnKill:
                case SkillType.AttackBuff:
                case SkillType.AttackSpeedBuff:
                case SkillType.GoldBuff:
                    // 효과는 상시/처치 시 처리 — 버퍼는 자기 주변 파동
                    if (u.Data.role == Role.Buffer || d.type == SkillType.AttackBuff || d.type == SkillType.AttackSpeedBuff) Fx.Burst(u.transform.position, 1.2f, c);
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

        /// <summary>옐로: 대상에서 시작해 가까운 적들로 번개가 튐.</summary>
        void Thunder(Unit u, Enemy first, float dmg, int chains)
        {
            Vector2 prev = first.Pos + new Vector2(0.3f, 2.5f);   // 하늘에서 내리침
            foreach (var e in Waves.Nearest(first.Pos, Mathf.Max(1, chains), 3f))
            {
                Fx.Beam(prev, e.Pos, ThunderColor, 0.09f, 0.22f);
                Fx.Hit(e.Pos, ThunderColor, 0.4f);
                prev = e.Pos;
                Hit(u, e, dmg);
            }
        }

        /// <summary>별: 일정 주기로 적이 가장 많은 곳에 유성.</summary>
        public void Tick(float dt)
        {
            if (Mods.meteorPct <= 0f || Waves.AliveCount == 0) { _meteorTimer = 0f; return; }
            _meteorTimer += dt;
            if (_meteorTimer < MeteorInterval) return;
            _meteorTimer = 0f;

            Enemy center = null;
            int best = -1;
            foreach (var e in Waves.Enemies)
            {
                if (!e.Alive) continue;
                int n = Waves.InRadius(e.Pos, 1.2f).Count;
                if (n > best) { best = n; center = e; }
            }
            if (center == null) return;

            Unit source = null;
            float total = 0f;
            foreach (var u in _gm.Board.FieldUnits)
            {
                total += u.CurrentAttack(_gm);
                if (source == null || u.Data.HasLineage(Lineage.Star)) source = u;
            }
            if (source == null) return;

            Vector2 at = center.Pos;
            var gold = new Color(1f, 0.85f, 0.45f);
            Fx.Shot(at + new Vector2(-1.5f, 3.5f), at, gold, 0.6f, true);
            Fx.Burst(at, 1.2f, gold, 0.15f);
            float sum = 0f;
            foreach (var e in Waves.InRadius(at, 1.2f)) sum += Hit(source, e, total * Mods.meteorPct);
            Fx.Text(at, sum, gold, true);
        }

        /// <summary>피해 적용 + 타격 시 시너지 효과. 실제로 들어간 피해량 반환.</summary>
        public float Hit(Unit u, Enemy e, float dmg)
        {
            if (e == null || !e.Alive) return 0f;
            var m = u.Mods;

            if (e.IsBoss)
            {
                float bossBonus = m.bossPct;
                if (u.Data.id == "tachibana_shiho") bossBonus += u.Data.skillValue;
                dmg *= 1f + bossBonus;
            }
            if (m.vsDisabledPct > 0f && e.Disabled) dmg *= 1f + m.vsDisabledPct;
            dmg *= 1f + e.CurseAmp;

            float def = Mathf.Max(0f, e.Defense - e.ArmorBreak);
            dmg = Mathf.Max(dmg * 0.1f, dmg - def);

            // 타격 시 효과
            if (m.ignitePct > 0f) e.ApplyBurn(dmg * m.ignitePct, 3f);
            if (m.cursePct > 0f) e.ApplyCurse(m.cursePct, 3f);
            if (m.freezeTime > 0f && e.AddChill(m.freezeTime)) Fx.Burst(e.Pos, 0.35f, new Color(0.6f, 0.88f, 1f));
            if (m.rewindChance > 0f && !e.IsBoss && _gm.Rng.NextDouble() < m.rewindChance)
            {
                Fx.Hit(e.Pos, new Color(0.45f, 0.45f, 0.95f), 0.5f);
                e.Rewind(1.5f);
            }

            float dealt = Mathf.Min(dmg, e.Hp);
            u.TotalDamage += dealt;
            _gm.Dps.Add(dealt);

            bool killed = e.TakeDamage(dmg);
            if (!killed && !e.IsBoss)
            {
                float th = Mods.executeThreshold;
                if (u.Skill.type == SkillType.Execute) th = Mathf.Max(th, u.Skill.value);
                if (th > 0f && e.Hp <= e.MaxHp * th)
                {
                    Fx.Burst(e.Pos, 0.3f, new Color(0.25f, 0.2f, 0.3f));
                    killed = e.TakeDamage(e.Hp + 1f);
                }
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
