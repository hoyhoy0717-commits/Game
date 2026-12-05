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

        float _cooldown;
        float _stackBonus;
        UnitView _view;

        public UnitView View => _view;

        public void Init(CharacterData data, int star)
        {
            Data = data;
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

        public float CurrentAttack(GameManager gm) =>
            Data.AttackAt(Star) * (1f + Mods.attackPct + Growth + AuraAttackPct) + _stackBonus;

        public float AttackSpeed =>
            Data.attackSpeed * (1f + Mods.attackSpeedPct + AuraSpeedPct + Mods.rampPct * RampStacks + Mods.teamworkPct * Mods.neighbors);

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

            var target = gm.Waves.FindTarget(transform.position, Data.range, gm.TargetMode);
            if (target == null) return;

            _cooldown = 1f / Mathf.Max(0.1f, AttackSpeed);
            _attackCount++;
            if (Mods.rampPct > 0f) RampStacks = Mathf.Min(10, RampStacks + 1);

            float dmg = CurrentAttack(gm);
            bool crit = gm.Rng.NextDouble() < Mods.crit;
            if (crit) dmg *= 2f;

            bool force = TransformReady;
            if (force) _transformTimer = 0f;
            bool skill = gm.Combat.Attack(this, target, dmg, crit, force);
            _view.Play(skill, target.Pos, _cooldown);
        }

        public void OnKill()
        {
            if (Data.skillType != SkillType.StackOnKill) return;
            float cap = Data.AttackAt(Star) * 4f;
            _stackBonus = Mathf.Min(cap, _stackBonus + Data.attack * Data.skillValue);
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
