using MagicalGirlDefense.Core;
using MagicalGirlDefense.Data;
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

        float _cooldown;
        float _stackBonus;
        SpriteRenderer _sr;

        public void Init(CharacterData data, int star)
        {
            Data = data;
            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = data.sprite != null ? data.sprite : SpriteFactory.Circle;
            _sr.color = data.sprite != null ? Color.white : LineageColors.Of(data);
            _sr.sortingOrder = 10;
            SetStar(star);
        }

        public void SetStar(int star)
        {
            Star = Mathf.Clamp(star, 1, CharacterData.MaxStar);
            // 스프라이트 해상도와 무관하게 칸에 맞춤
            Vector2 size = _sr.sprite.bounds.size;
            float fit = 0.9f / Mathf.Max(0.01f, Mathf.Max(size.x, size.y));
            float shrink = Data.sprite != null ? 1f : 0.7f; // 임시 원은 조금 작게
            transform.localScale = Vector3.one * fit * shrink * (0.85f + 0.08f * Star);
            _stackBonus = 0f;
        }

        public float CurrentAttack(GameManager gm) =>
            Data.AttackAt(Star) * (1f + gm.Synergy.Mods.attackPct + AuraAttackPct) + _stackBonus;

        public void Tick(float dt, GameManager gm)
        {
            if (!OnField || Data.attack <= 0f || Data.attackSpeed <= 0f) return;
            _cooldown -= dt;
            if (_cooldown > 0f) return;

            var mods = gm.Synergy.Mods;
            float range = Data.range * (1f + mods.rangePct);
            var target = gm.Waves.FindTarget(transform.position, range, gm.TargetMode);
            if (target == null) return;

            float speed = Data.attackSpeed * (1f + mods.attackSpeedPct + AuraSpeedPct);
            _cooldown = 1f / Mathf.Max(0.1f, speed);

            float dmg = CurrentAttack(gm);
            if (gm.Rng.NextDouble() < mods.crit) dmg *= 2f;
            gm.Combat.Attack(this, target, dmg);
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
