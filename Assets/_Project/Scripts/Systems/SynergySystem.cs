using System.Collections.Generic;
using System.Linq;
using MagicalGirlDefense.Data;
using MagicalGirlDefense.Entities;

namespace MagicalGirlDefense.Systems
{
    /// <summary>게임 전체에 걸리는 시너지 결과 (경제·적). 퍼센트 값은 0.1 = 10%.</summary>
    public class Modifiers
    {
        public int interestCap, waveGold, freeReroll, xpWave, fieldSlot;
        public float killCoin, bossTime, meteorPct, executeThreshold;
        public int giftEvery;      // 0 = 없음
        public bool burnSpread;

        public void Clear()
        {
            interestCap = waveGold = freeReroll = xpWave = fieldSlot = giftEvery = 0;
            killCoin = bossTime = meteorPct = executeThreshold = 0f;
            burnSpread = false;
        }
    }

    /// <summary>유닛 하나에 걸린 시너지 결과. 퍼센트 값은 0.1 = 10%.</summary>
    public class UnitMods
    {
        public float attackPct, attackSpeedPct, crit, critDmg, skillChancePct, bossPct, vsDisabledPct;
        public float rampPct, freezeTime, ignitePct, thunderPct, growthPct, focusPct, cursePct, rewindChance;
        public float transformEvery, darknessPct, frenzyPct, teamworkPct, lonePct, moodPct;
        public int thunderChains;
        public int neighbors;   // 인접(8방향) 아군 수

        public void Clear()
        {
            attackPct = attackSpeedPct = crit = critDmg = skillChancePct = bossPct = vsDisabledPct = 0f;
            rampPct = freezeTime = ignitePct = thunderPct = growthPct = focusPct = cursePct = rewindChance = 0f;
            transformEvery = darknessPct = frenzyPct = teamworkPct = lonePct = moodPct = 0f;
            thunderChains = neighbors = 0;
        }

        public void Add(SynergyStat stat, float v)
        {
            float p = v / 100f;
            switch (stat)
            {
                case SynergyStat.Atk: attackPct += p; break;
                case SynergyStat.Aspd: attackSpeedPct += p; break;
                case SynergyStat.Crit: crit += p; break;
                case SynergyStat.CritDmg: critDmg += p; break;
                case SynergyStat.Skill: skillChancePct += p; break;
                case SynergyStat.Boss: bossPct += p; break;
                case SynergyStat.VsDisabled: vsDisabledPct += p; break;
                case SynergyStat.Ramp: rampPct += p; break;
                case SynergyStat.Freeze: freezeTime = System.Math.Max(freezeTime, v); break;
                case SynergyStat.Ignite: ignitePct += p; break;
                case SynergyStat.Thunder: thunderPct += p; break;
                case SynergyStat.Chains: thunderChains = System.Math.Max(thunderChains, (int)v); break;
                case SynergyStat.Growth: growthPct += p; break;
                case SynergyStat.Focus: focusPct += p; break;
                case SynergyStat.Curse: cursePct += p; break;
                case SynergyStat.Rewind: rewindChance += p; break;
                case SynergyStat.Transform: transformEvery = transformEvery > 0f ? System.Math.Min(transformEvery, v) : v; break;
                case SynergyStat.Darkness: darknessPct += p; break;
                case SynergyStat.Frenzy: frenzyPct += p; break;
                case SynergyStat.Teamwork: teamworkPct += p; break;
                case SynergyStat.Lone: lonePct += p; break;
                case SynergyStat.Mood: moodPct += p; break;
            }
        }

        /// <summary>정보창에 보여 줄 짧은 요약.</summary>
        public IEnumerable<string> Summary(Mood mood)
        {
            if (attackPct > 0) yield return $"공격력 +{attackPct:P0}";
            if (attackSpeedPct > 0) yield return $"공속 +{attackSpeedPct:P0}";
            if (crit > 0) yield return $"치명 {crit:P0}";
            if (critDmg > 0) yield return $"치명 피해 +{critDmg:P0}";
            if (skillChancePct > 0) yield return $"스킬 확률 +{skillChancePct:P0}";
            if (bossPct > 0) yield return $"보스 +{bossPct:P0}";
            if (vsDisabledPct > 0) yield return $"묶인 적 +{vsDisabledPct:P0}";
            if (rampPct > 0) yield return $"누적 공속 +{rampPct:P0}";
            if (freezeTime > 0) yield return $"4타 빙결 {freezeTime:0.#}초";
            if (ignitePct > 0) yield return $"화상 {ignitePct:P0}";
            if (thunderPct > 0) yield return $"4타 낙뢰 {thunderPct:P0}×{System.Math.Max(1, thunderChains)}";
            if (growthPct > 0) yield return $"성장 +{growthPct:P0}/웨이브";
            if (focusPct > 0) yield return $"연속 공격 +{focusPct:P0}";
            if (cursePct > 0) yield return $"저주 +{cursePct:P0}";
            if (rewindChance > 0) yield return $"되돌리기 {rewindChance:P0}";
            if (transformEvery > 0) yield return $"{transformEvery:0}초마다 스킬";
            if (darknessPct > 0) yield return $"적 10마리당 피해 +{darknessPct:P0}";
            if (frenzyPct > 0) yield return $"적 10마리당 공속 +{frenzyPct:P0}";
            if (teamworkPct > 0) yield return $"인접 {neighbors}명 공속 +{teamworkPct * neighbors:P0}";
            if (lonePct > 0) yield return neighbors == 0 ? $"혼자! 피해 +{lonePct:P0}" : "아싸 효과 꺼짐 (옆에 아군)";
            if (moodPct > 0) yield return $"기분 {Labels.Mood(mood)} +{moodPct:P0}";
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

        /// <summary>기분파: 이번 웨이브 기분 (웨이브 시작마다 바뀜).</summary>
        public Mood Mood { get; private set; } = Mood.Excited;

        public SynergySystem(List<SynergyData> defs) { _defs = defs; }

        public void RollMood(System.Random rng) => Mood = (Mood)rng.Next(3);

        public void Recalculate(IList<Unit> field)
        {
            Mods.Clear();
            Visible.Clear();

            // 인접 아군 수 + 유닛별 계열 (세이라: 붙어 있는 아군 계열로 공명)
            var lineages = new Dictionary<Unit, HashSet<Lineage>>();
            foreach (var u in field)
            {
                u.Mods.Clear();
                var near = field.Where(o => o != u && Adjacent(o, u)).ToList();
                u.Mods.neighbors = near.Count;
                var set = new HashSet<Lineage>(u.Data.lineages);
                if (u.Data.id == SeiraForms.Id)
                {
                    foreach (var n in near) set.UnionWith(n.Data.lineages);
                    u.SetForm(SeiraForms.Pick(near.Select(n => n.Data)));   // 공명 모습
                }
                lineages[u] = set;
            }

            // 같은 캐릭터 여러 명은 1명 (계열은 가장 많은 계열을 가진 개체 기준)
            var byChar = field.GroupBy(u => u.Data)
                .Select(g => g.OrderByDescending(x => lineages[x].Count).First()).ToList();
            bool rainbow = byChar.Any(u => lineages[u].Contains(Lineage.Rainbow));

            foreach (var def in _defs)
            {
                if (def == null) continue;
                int count = 0;
                List<Unit> members;
                switch (def.kind)
                {
                    case SynergyKind.Lineage:
                        count = byChar.Count(u => lineages[u].Contains(def.lineage));
                        if (rainbow && count > 0 && def.lineage != Lineage.Rainbow) count++;
                        members = field.Where(u => lineages[u].Contains(def.lineage) || lineages[u].Contains(Lineage.Rainbow)).ToList();
                        break;
                    case SynergyKind.Trait:
                        count = byChar.Count(u => u.Data.HasTag(def.tag));
                        members = field.Where(u => u.Data.HasTag(def.tag)).ToList();
                        break;
                    default: // Link
                        members = field.Where(u => u.Data.id == def.ownerId && LinkMet(def, u, field)).ToList();
                        bool ownerOnField = field.Any(u => u.Data.id == def.ownerId);
                        if (!ownerOnField) continue;            // 주인이 없으면 표시도 안 함
                        count = members.Count > 0 ? 1 : 0;
                        break;
                }
                if (count == 0 && def.kind != SynergyKind.Link) continue;

                int level = def.LevelFor(count);
                Visible.Add(new ActiveSynergy { data = def, count = count, level = level });
                if (level < 0) continue;

                foreach (var e in def.EffectsAt(level))
                {
                    if (e.scope == StatScope.Global) { ApplyGlobal(e.stat, e.value); continue; }
                    var targets = e.scope == StatScope.Team ? field : (IList<Unit>)members;
                    foreach (var u in targets) u.Mods.Add(e.stat, e.value);
                }
            }

            Visible.Sort((a, b) =>
            {
                int on = (b.level >= 0).CompareTo(a.level >= 0);
                if (on != 0) return on;
                int kind = a.data.kind.CompareTo(b.data.kind);
                return kind != 0 ? kind : b.count.CompareTo(a.count);
            });
        }

        static bool Adjacent(Unit a, Unit b) =>
            System.Math.Abs(a.Cell.x - b.Cell.x) <= 1 && System.Math.Abs(a.Cell.y - b.Cell.y) <= 1;

        static bool LinkMet(SynergyData def, Unit owner, IList<Unit> field)
        {
            foreach (var p in field)
            {
                if (p == owner || !def.memberIds.Contains(p.Data.id)) continue;
                bool sameZone = Board.ZoneOf(p.Cell.x, p.Cell.y) == Board.ZoneOf(owner.Cell.x, owner.Cell.y);
                bool ok = def.condition switch
                {
                    LinkCondition.Adjacent => Adjacent(p, owner),
                    LinkCondition.SameZone => sameZone,
                    LinkCondition.Apart => !sameZone,
                    _ => true
                };
                if (ok) return true;
            }
            return false;
        }

        void ApplyGlobal(SynergyStat stat, float v)
        {
            switch (stat)
            {
                case SynergyStat.InterestCap: Mods.interestCap += (int)v; break;
                case SynergyStat.WaveGold: Mods.waveGold += (int)v; break;
                case SynergyStat.KillCoin: Mods.killCoin += v; break;
                case SynergyStat.GiftEvery:
                    Mods.giftEvery = Mods.giftEvery > 0 ? System.Math.Min(Mods.giftEvery, (int)v) : (int)v;
                    break;
                case SynergyStat.FreeReroll: Mods.freeReroll += (int)v; break;
                case SynergyStat.XpWave: Mods.xpWave += (int)v; break;
                case SynergyStat.BossTime: Mods.bossTime += v; break;
                case SynergyStat.FieldSlot: Mods.fieldSlot += (int)v; break;
                case SynergyStat.BurnSpread: Mods.burnSpread = true; break;
                case SynergyStat.Meteor: Mods.meteorPct += v / 100f; break;
                case SynergyStat.Execute: Mods.executeThreshold = System.Math.Max(Mods.executeThreshold, v / 100f); break;
            }
        }
    }
}
