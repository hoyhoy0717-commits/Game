using System.Collections.Generic;
using System.Linq;
using MagicalGirlDefense.Data;
using MagicalGirlDefense.Entities;

namespace MagicalGirlDefense.Systems
{
    /// <summary>필드 전체에 걸리는 시너지 결과 (적·경제 쪽). 퍼센트 값은 0.1 = 10%.</summary>
    public class Modifiers
    {
        public float executeThreshold;   // 흑
        public float meteorPct;          // 별: 6초마다 유성 (필드 공격력 합 대비)
        public float killCoin;           // 처치당 추가 코인
        public bool burnSpread;          // 레드: 불타는 적이 죽으면 번짐
        public int waveIncome;

        public void Clear()
        {
            executeThreshold = meteorPct = killCoin = 0f;
            burnSpread = false;
            waveIncome = 0;
        }
    }

    /// <summary>유닛 하나에 걸린 시너지 결과. 퍼센트 값은 0.1 = 10%.</summary>
    public class UnitMods
    {
        public float attackPct, attackSpeedPct, crit, skillChancePct, bossPct, vsDisabledPct;
        public float rampPct;        // 핑크: 중첩당 공속
        public float freezeTime;     // 블루: 빙결 시간 (0 = 없음)
        public float ignitePct;      // 레드: 피해 대비 초당 화상
        public float thunderPct;     // 옐로: 낙뢰 피해 배율
        public int thunderChains;
        public float growthPct;      // 그린: 웨이브마다 영구 공격력
        public float focusPct;       // 화이트: 연속 공격 중첩당 피해
        public float cursePct;       // 퍼플: 저주 피해 증폭
        public float rewindChance;   // 경계
        public float transformEvery; // 마법소녀: 강제 스킬 주기 (0 = 없음)
        public float darknessPct;    // 다크 컨소트: 적 10마리당 피해
        public float teamworkPct;    // 2학년 A반: 인접 아군당 공속
        public int neighbors;        // 인접(8방향) 아군 수

        public void Clear()
        {
            attackPct = attackSpeedPct = crit = skillChancePct = bossPct = vsDisabledPct = 0f;
            rampPct = freezeTime = ignitePct = thunderPct = growthPct = focusPct = cursePct = rewindChance = 0f;
            transformEvery = darknessPct = teamworkPct = 0f;
            thunderChains = neighbors = 0;
        }

        /// <summary>정보창에 보여 줄 짧은 요약.</summary>
        public IEnumerable<string> Summary()
        {
            if (attackPct > 0) yield return $"공격력 +{attackPct:P0}";
            if (attackSpeedPct > 0) yield return $"공속 +{attackSpeedPct:P0}";
            if (crit > 0) yield return $"치명 {crit:P0}";
            if (skillChancePct > 0) yield return $"스킬 확률 +{skillChancePct:P0}";
            if (bossPct > 0) yield return $"보스 피해 +{bossPct:P0}";
            if (vsDisabledPct > 0) yield return $"기절 적 피해 +{vsDisabledPct:P0}";
            if (rampPct > 0) yield return $"하트 누적 공속 +{rampPct:P0}";
            if (freezeTime > 0) yield return $"4타 빙결 {freezeTime:0.#}초";
            if (ignitePct > 0) yield return $"화상 {ignitePct:P0}";
            if (thunderPct > 0) yield return $"4타 낙뢰 {thunderPct:P0}×{thunderChains}";
            if (growthPct > 0) yield return $"웨이브당 성장 +{growthPct:P0}";
            if (focusPct > 0) yield return $"연속 공격 +{focusPct:P0}";
            if (cursePct > 0) yield return $"저주 +{cursePct:P0}";
            if (rewindChance > 0) yield return $"되돌리기 {rewindChance:P0}";
            if (transformEvery > 0) yield return $"{transformEvery:0}초마다 변신 스킬";
            if (darknessPct > 0) yield return $"적 10마리당 +{darknessPct:P0}";
            if (teamworkPct > 0) yield return $"인접 {neighbors}명 공속 +{teamworkPct * neighbors:P0}";
        }
    }

    public class ActiveSynergy
    {
        public SynergyData data;
        public int count;
        public int level;   // -1 = 미활성
        public int NextThreshold => level + 1 < data.thresholds.Length ? data.thresholds[level + 1] : data.thresholds[data.thresholds.Length - 1];
    }

    public class SynergySystem
    {
        readonly List<SynergyData> _defs;
        public readonly Modifiers Mods = new Modifiers();
        /// <summary>1명 이상 해당하는 시너지 (UI 표시용). 활성 우선 정렬.</summary>
        public readonly List<ActiveSynergy> Visible = new List<ActiveSynergy>();

        public SynergySystem(List<SynergyData> defs) { _defs = defs; }

        public void Recalculate(IList<Unit> field)
        {
            // 같은 캐릭터 여러 명은 1명으로 계산
            var distinct = field.Select(u => u.Data).Distinct().ToList();
            bool rainbow = distinct.Any(c => c.HasLineage(Lineage.Rainbow));

            Mods.Clear();
            Visible.Clear();
            foreach (var u in field)
            {
                u.Mods.Clear();
                u.Mods.neighbors = field.Count(o => o != u &&
                    System.Math.Abs(o.Cell.x - u.Cell.x) <= 1 && System.Math.Abs(o.Cell.y - u.Cell.y) <= 1);
            }

            foreach (var def in _defs)
            {
                if (def == null) continue;
                int count = 0;
                switch (def.kind)
                {
                    case SynergyKind.Lineage:
                        count = distinct.Count(c => c.HasLineage(def.lineage));
                        if (rainbow && count > 0 && def.lineage != Lineage.Rainbow) count++;
                        break;
                    case SynergyKind.Tag:
                        count = distinct.Count(c => c.HasTag(def.tag));
                        break;
                    case SynergyKind.Bond:
                        count = def.memberIds.Count(id => distinct.Any(c => c.id == id));
                        break;
                }
                if (count == 0) continue;

                int level = def.LevelFor(count);
                Visible.Add(new ActiveSynergy { data = def, count = count, level = level });
                if (level < 0) continue;

                float v = def.values[System.Math.Min(level, def.values.Length - 1)];
                ApplyGlobal(def.effect, v);
                foreach (var u in field)
                {
                    if (def.scope == SynergyScope.Members && !IsMember(def, u.Data, rainbow)) continue;
                    ApplyUnit(u.Mods, def.effect, v, level);
                }
            }

            Visible.Sort((a, b) => b.level.CompareTo(a.level) != 0 ? b.level.CompareTo(a.level) : b.count.CompareTo(a.count));
        }

        static bool IsMember(SynergyData def, CharacterData c, bool rainbow) => def.kind switch
        {
            SynergyKind.Lineage => c.HasLineage(def.lineage) || c.HasLineage(Lineage.Rainbow),
            SynergyKind.Tag => c.HasTag(def.tag),
            _ => def.memberIds.Contains(c.id)
        };

        void ApplyGlobal(SynergyEffect effect, float v)
        {
            switch (effect)
            {
                case SynergyEffect.Execute: Mods.executeThreshold = System.Math.Max(Mods.executeThreshold, v / 100f); break;
                case SynergyEffect.Meteor: Mods.meteorPct += v / 100f; break;
                case SynergyEffect.KillCoin: Mods.killCoin += v; break;
                case SynergyEffect.WaveIncome: Mods.waveIncome += (int)v; break;
                case SynergyEffect.Ignite: Mods.burnSpread = true; break;
            }
        }

        static void ApplyUnit(UnitMods m, SynergyEffect effect, float v, int level)
        {
            float p = v / 100f;
            switch (effect)
            {
                case SynergyEffect.AttackPercent: m.attackPct += p; break;
                case SynergyEffect.AttackSpeedPercent: m.attackSpeedPct += p; break;
                case SynergyEffect.CritChance: m.crit += p; break;
                case SynergyEffect.SkillChancePercent: m.skillChancePct += p; break;
                case SynergyEffect.BossDamagePercent: m.bossPct += p; break;
                case SynergyEffect.VsDisabled: m.vsDisabledPct += p; break;
                case SynergyEffect.Ramp: m.rampPct += p; break;
                case SynergyEffect.Freeze: m.freezeTime = System.Math.Max(m.freezeTime, v); break;
                case SynergyEffect.Ignite: m.ignitePct += p; break;
                case SynergyEffect.Thunder:
                    m.thunderPct += p;
                    m.thunderChains = System.Math.Max(m.thunderChains, 3 + 2 * level);
                    break;
                case SynergyEffect.Growth: m.growthPct += p; break;
                case SynergyEffect.Focus: m.focusPct += p; break;
                case SynergyEffect.Curse: m.cursePct = System.Math.Max(m.cursePct, p); break;
                case SynergyEffect.Rewind: m.rewindChance += p; break;
                case SynergyEffect.Transform:
                    m.transformEvery = m.transformEvery > 0f ? System.Math.Min(m.transformEvery, v) : v;
                    break;
                case SynergyEffect.Darkness: m.darknessPct += p; break;
                case SynergyEffect.Teamwork: m.teamworkPct += p; break;
            }
        }
    }
}
