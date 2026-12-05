using MagicalGirlDefense.Core;
using MagicalGirlDefense.Data;
using MagicalGirlDefense.Systems;
using UnityEngine;

namespace MagicalGirlDefense.Entities
{
    public class Unit : MonoBehaviour
    {
        public CharacterData Data { get; private set; }
        public int Star { get; private set; }

        // 위치: 필드면 Cell, 대기석이면 BenchIndex
        public bool OnField { get; set; }
        public Vector2Int Cell { get; set; }
        public int BenchIndex { get; set; } = -1;

        // 주변 버퍼에게 받는 오라 (GameManager.OnBoardChanged에서 계산)
        public float AuraAttackPct { get; set; }
        public float AuraSpeedPct { get; set; }

        /// <summary>이 유닛이 준 누적 피해 (정보창 표시).</summary>
        public double TotalDamage { get; set; }

        /// <summary>이 유닛에 걸린 시너지 (SynergySystem이 배치 변경 때 계산).</summary>
        public readonly UnitMods Mods = new UnitMods();

        // ---- 시너지 진행 상태 ----
        public int RampStacks { get; private set; }        // 핑크
        public float Growth { get; private set; }          // 그린: 누적 영구 공격력 %
        public int FocusStacks { get; private set; }       // 화이트
        Enemy _focusTarget;
        int _attackCount;                                  // 옐로: 4타마다 낙뢰
        float _transformTimer;                             // 마법소녀
        public bool TransformReady => Mods.transformEvery > 0f && _transformTimer >= Mods.transformEvery;

        /// <summary>실제 공격·스킬 수치 (세이라는 모습마다 바뀜).</summary>
        public SkillSpec Skill { get; private set; }
        public float Range => Skill.range;
        /// <summary>세이라 모습 (None = 기본).</summary>
        public Lineage Form { get; private set; }
        /// <summary>이 유닛의 공격 대상 우선순위 (유닛마다 따로).</summary>
        public TargetMode TargetMode { get; set; } = TargetMode.Boss;

        public void SetForm(Lineage form)
        {
            if (Data.id != SeiraForms.Id) return;
            if (form == Form && Skill != null) return;
            Form = form;
            Skill = SeiraForms.Get(form);
            _view.SetForm(Data.FormSprite(form), form);
        }

        float _cooldown;
        float _stackBonus;
        UnitView _view;

        public UnitView View => _view;

        public void Init(CharacterData data, int star)
        {
            Data = data;
            Skill = data.id == SeiraForms.Id ? SeiraForms.Get(Lineage.None) : SkillSpec.From(data);
            var body = new GameObject("Body");
            body.transform.SetParent(transform, false);
            _view = body.AddComponent<UnitView>();
            _view.Init(data);
            SetStar(star);
        }

        public void SetStar(int star)
        {
            Star = Mathf.Clamp(star, 1, CharacterData.MaxStar);
            _view.SetStar(Star);
            _stackBonus = 0f;
        }

        public float CurrentAttack(GameManager gm)
        {
            float mood = gm.Synergy.Mood == Mood.Angry ? Mods.moodPct : 0f;
            return Data.AttackAt(Star) * Skill.attackMul * (1f + Mods.attackPct + Growth + AuraAttackPct + mood) + _stackBonus;
        }

        public float AttackSpeed(GameManager gm)
        {
            float mood = gm.Synergy.Mood == Mood.Excited ? Mods.moodPct : 0f;
            float frenzy = Mods.frenzyPct * (gm.Waves.AliveCount / 10);
            return Data.attackSpeed * Skill.speedMul * (1f + Mods.attackSpeedPct + AuraSpeedPct + Mods.rampPct * RampStacks
                                       + Mods.teamworkPct * Mods.neighbors + frenzy + mood);
        }

        public float CritChance(GameManager gm) =>
            Mods.crit + (gm.Synergy.Mood == Mood.Calm ? Mods.moodPct : 0f);

        /// <summary>치명타 배율: 기본 2배 + 치명 피해 증가.</summary>
        public float CritMultiplier => 2f + Mods.critDmg;

        /// <summary>4번째 공격마다 true (옐로 낙뢰).</summary>
        public bool ThunderTurn => Mods.thunderPct > 0f && _attackCount % 4 == 0;

        /// <summary>같은 적을 연속 공격한 중첩 (화이트). 공격마다 호출.</summary>
        public int NextFocus(Enemy target)
        {
            if (Mods.focusPct <= 0f) return 0;
            FocusStacks = target == _focusTarget ? Mathf.Min(5, FocusStacks + 1) : 0;
            _focusTarget = target;
            return FocusStacks;
        }

        public void OnWaveStart() => RampStacks = 0;

        public void OnWaveEnd()
        {
            if (Mods.growthPct > 0f) Growth = Mathf.Min(3f, Growth + Mods.growthPct);
        }

        public void Tick(float dt, GameManager gm)
        {
            if (!OnField || Data.attack <= 0f || Data.attackSpeed <= 0f) return;
            if (Mods.transformEvery > 0f) _transformTimer += dt;
            _cooldown -= dt;
            if (_cooldown > 0f) return;

            var target = gm.Waves.FindTarget(transform.position, Range, TargetMode);
            if (target == null) return;

            _cooldown = 1f / Mathf.Max(0.1f, AttackSpeed(gm));
            _attackCount++;
            if (Mods.rampPct > 0f) RampStacks = Mathf.Min(10, RampStacks + 1);

            float dmg = CurrentAttack(gm);
            bool crit = gm.Rng.NextDouble() < CritChance(gm);
            if (crit) dmg *= CritMultiplier;

            bool force = TransformReady;
            if (force) _transformTimer = 0f;
            bool skill = gm.Combat.Attack(this, target, dmg, crit, force);
            _view.Play(skill, target.Pos, _cooldown);
        }

        public void OnKill()
        {
            if (Skill.type != SkillType.StackOnKill) return;
            float cap = Data.AttackAt(Star) * 4f;
            _stackBonus = Mathf.Min(cap, _stackBonus + Data.attack * Skill.value);
        }
    }

    public static class LineageColors
    {
        public static Color Of(CharacterData d) => Of(d.lineages.Count > 0 ? d.lineages[0] : Lineage.None);

        public static Color Of(Lineage l)
        {
            return l switch
            {
                Lineage.Pink => new Color(1f, 0.55f, 0.75f),
                Lineage.Blue => new Color(0.35f, 0.6f, 1f),
                Lineage.Red => new Color(1f, 0.35f, 0.3f),
                Lineage.Yellow => new Color(1f, 0.85f, 0.25f),
                Lineage.Green => new Color(0.4f, 0.85f, 0.5f),
                Lineage.White => new Color(0.92f, 0.92f, 0.95f),
                Lineage.Purple => new Color(0.65f, 0.4f, 0.9f),
                Lineage.Boundary => new Color(0.4f, 0.4f, 0.85f),
                Lineage.Star => new Color(1f, 0.95f, 0.6f),
                Lineage.Black => new Color(0.15f, 0.15f, 0.2f),
                Lineage.Gray => new Color(0.55f, 0.55f, 0.6f),
                Lineage.Jasper => new Color(0.6f, 0.45f, 0.3f),
                Lineage.Rainbow => Color.HSVToRGB(Mathf.Repeat(Time.time * 0.2f, 1f), 0.6f, 1f),
                _ => Color.gray
            };
        }

        public static Color OfTier(Tier t) => t switch
        {
            Tier.Common => new Color(0.75f, 0.75f, 0.75f),
            Tier.Uncommon => new Color(0.4f, 0.85f, 0.45f),
            Tier.Rare => new Color(0.35f, 0.6f, 1f),
            Tier.Epic => new Color(0.75f, 0.4f, 1f),
            Tier.Legend => new Color(1f, 0.75f, 0.2f),
            _ => Color.white
        };
    }
}
