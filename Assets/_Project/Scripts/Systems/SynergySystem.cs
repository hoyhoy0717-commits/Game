using System.Collections.Generic;
using System.Linq;
using MagicalGirlDefense.Data;
using MagicalGirlDefense.Entities;

namespace MagicalGirlDefense.Systems
{
    /// <summary>시너지 합산 결과. 퍼센트 값은 0.1 = 10%.</summary>
    public class Modifiers
    {
        public float attackPct, attackSpeedPct, rangePct, crit, skillChancePct;
        public float enemySlowPct, enemyArmorReduce, burnPct, bossDamagePct, executeThreshold, rewindChance;
        public int waveIncome;

        public void Clear()
        {
            attackPct = attackSpeedPct = rangePct = crit = skillChancePct = 0f;
            enemySlowPct = enemyArmorReduce = burnPct = bossDamagePct = executeThreshold = rewindChance = 0f;
            waveIncome = 0;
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

        public void Recalculate(IEnumerable<Unit> fieldUnits)
        {
            // 같은 캐릭터 여러 명은 1명으로 계산
            var distinct = fieldUnits.Select(u => u.Data).Distinct().ToList();
            bool rainbow = distinct.Any(c => c.HasLineage(Lineage.Rainbow));

            Mods.Clear();
            Visible.Clear();

            foreach (var def in _defs)
            {
                if (def == null) continue;
                int count = 0;
                switch (def.kind)
                {
                    case SynergyKind.Lineage:
                        count = distinct.Count(c => c.HasLineage(def.lineage));
                        if (rainbow && count > 0) count++;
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
                if (level >= 0) Apply(def.effect, def.values[System.Math.Min(level, def.values.Length - 1)]);
            }

            Visible.Sort((a, b) => b.level.CompareTo(a.level) != 0 ? b.level.CompareTo(a.level) : b.count.CompareTo(a.count));
        }

        void Apply(SynergyEffect effect, float v)
        {
            switch (effect)
            {
                case SynergyEffect.AttackPercent: Mods.attackPct += v / 100f; break;
                case SynergyEffect.AttackSpeedPercent: Mods.attackSpeedPct += v / 100f; break;
                case SynergyEffect.RangePercent: Mods.rangePct += v / 100f; break;
                case SynergyEffect.CritChance: Mods.crit += v / 100f; break;
                case SynergyEffect.SkillChancePercent: Mods.skillChancePct += v / 100f; break;
                case SynergyEffect.EnemySlowPercent: Mods.enemySlowPct += v / 100f; break;
                case SynergyEffect.EnemyArmorReduce: Mods.enemyArmorReduce += v; break;
                case SynergyEffect.BurnDps: Mods.burnPct += v / 100f; break;
                case SynergyEffect.WaveIncome: Mods.waveIncome += (int)v; break;
                case SynergyEffect.BossDamagePercent: Mods.bossDamagePct += v / 100f; break;
                case SynergyEffect.ExecuteThreshold: Mods.executeThreshold = System.Math.Max(Mods.executeThreshold, v / 100f); break;
                case SynergyEffect.PathRewindChance: Mods.rewindChance += v / 100f; break;
                case SynergyEffect.Custom: break; // TODO M3: id별 전용 효과
            }
        }
    }
}
