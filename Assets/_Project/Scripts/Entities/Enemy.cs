using MagicalGirlDefense.Data;
using MagicalGirlDefense.Systems;
using UnityEngine;

namespace MagicalGirlDefense.Entities
{
    public class Enemy : MonoBehaviour
    {
        public float Hp { get; private set; }
        public float MaxHp { get; private set; }
        public float Defense { get; private set; }
        public float Speed { get; private set; }
        public bool IsBoss { get; private set; }
        public string BossId { get; private set; }
        public bool Alive { get; private set; }
        /// <summary>출발점부터 이동한 총 거리. 클수록 앞선 적.</summary>
        public float Distance { get; private set; }

        float _slowAmount, _slowUntil, _stunUntil, _armorBreak, _armorUntil, _burnDps, _burnUntil;
        float _curseAmp, _curseUntil, _frozenUntil;
        int _chill;
        SpriteRenderer _sr;
        Color _baseColor = Color.white;

        public float ArmorBreak => Time.time < _armorUntil ? _armorBreak : 0f;
        /// <summary>퍼플 저주: 받는 피해 증폭.</summary>
        public float CurseAmp => Time.time < _curseUntil ? _curseAmp : 0f;
        /// <summary>기절 또는 빙결 상태.</summary>
        public bool Disabled => Time.time < _stunUntil;
        public bool Frozen => Time.time < _frozenUntil;
        public bool Burning => Time.time < _burnUntil && _burnDps > 0f;
        public float BurnDps => Burning ? _burnDps : 0f;
        public Vector2 Pos => transform.position;

        void Awake()
        {
            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = SpriteFactory.Circle;
            _sr.sortingOrder = 5;
        }

        public void Spawn(WaveEntry w, PathLoop path, Sprite art, float hpMul = 1f)
        {
            MaxHp = Hp = w.hp * hpMul;
            Defense = w.defense;
            Speed = w.moveSpeed;
            IsBoss = w.isBoss;
            BossId = w.bossId;
            Alive = true;
            Distance = 0f;
            _slowUntil = _stunUntil = _armorUntil = _burnUntil = _curseUntil = _frozenUntil = 0f;
            _burnDps = 0f;
            _chill = 0;
            _sr.sprite = art != null ? art : SpriteFactory.Circle;
            _baseColor = art != null ? Color.white
                : IsBoss ? new Color(0.45f, 0.15f, 0.55f) : new Color(0.3f, 0.25f, 0.38f);
            _sr.color = _baseColor;
            Vector2 size = _sr.sprite.bounds.size;
            float target = IsBoss ? 1.2f : (art != null ? 0.75f : 0.45f);
            transform.localScale = Vector3.one * target / Mathf.Max(0.01f, Mathf.Max(size.x, size.y));
            transform.position = path.Evaluate(0f);
        }

        /// <summary>true = 이번 피해로 사망.</summary>
        public bool TakeDamage(float dmg)
        {
            if (!Alive) return false;
            Hp -= dmg;
            if (Hp > 0f) return false;
            Alive = false;
            return true;
        }

        public void ApplySlow(float amount, float duration)
        {
            if (Time.time >= _slowUntil || amount >= _slowAmount) _slowAmount = amount;
            _slowUntil = Mathf.Max(_slowUntil, Time.time + duration);
        }

        public void ApplyStun(float duration)
        {
            if (IsBoss) duration *= 0.3f;
            _stunUntil = Mathf.Max(_stunUntil, Time.time + duration);
        }

        /// <summary>블루: 4번 맞으면 빙결. 빙결되면 true.</summary>
        public bool AddChill(float freezeTime)
        {
            if (Frozen) return false;
            if (++_chill < 4) return false;
            _chill = 0;
            float dur = IsBoss ? freezeTime * 0.3f : freezeTime;
            _frozenUntil = Time.time + dur;
            _stunUntil = Mathf.Max(_stunUntil, _frozenUntil);
            return true;
        }

        public void ApplyCurse(float amp, float duration)
        {
            if (Time.time >= _curseUntil || amp >= _curseAmp) _curseAmp = amp;
            _curseUntil = Mathf.Max(_curseUntil, Time.time + duration);
        }

        public void ApplyArmorBreak(float amount, float duration)
        {
            if (Time.time >= _armorUntil || amount >= _armorBreak) _armorBreak = amount;
            _armorUntil = Mathf.Max(_armorUntil, Time.time + duration);
        }

        public void ApplyBurn(float dps, float duration)
        {
            if (Time.time >= _burnUntil || dps >= _burnDps) _burnDps = dps;
            _burnUntil = Mathf.Max(_burnUntil, Time.time + duration);
        }

        public void Rewind(float distance)
        {
            if (IsBoss) return;
            Distance = Mathf.Max(0f, Distance - distance);
        }

        public void Tick(float dt, PathLoop path, WaveSystem waves, float globalSlow = 0f)
        {
            float now = Time.time;
            if (now < _burnUntil && _burnDps > 0f && TakeDamage(_burnDps * dt))
            {
                waves.OnEnemyKilled(this);
                return;
            }

            // 상태 색: 빙결 하늘색 / 저주 보라 / 화상 주황
            Color tint = _baseColor;
            if (now < _frozenUntil) tint = Color.Lerp(_baseColor, new Color(0.55f, 0.85f, 1f), 0.65f);
            else if (now < _curseUntil) tint = Color.Lerp(_baseColor, new Color(0.75f, 0.45f, 1f), 0.4f);
            else if (now < _burnUntil) tint = Color.Lerp(_baseColor, new Color(1f, 0.55f, 0.3f), 0.35f);
            _sr.color = tint;

            if (now < _stunUntil) return;
            float slow = (now < _slowUntil ? _slowAmount : 0f) + globalSlow;
            slow = Mathf.Clamp(slow, 0f, 0.7f);
            Distance += Speed * (1f - slow) * dt;
            transform.position = path.Evaluate(Distance);
        }
    }
}
