using MagicalGirlDefense.Data;
using UnityEngine;

namespace MagicalGirlDefense.Entities
{
    /// <summary>
    /// 유닛 겉모습과 동작.
    ///  - 시트({id}_sheet.png)가 있으면: 1줄 대기 반복, 공격 시 2줄, 스킬 시 3줄을 한 번 재생
    ///  - SD 한 장만 있으면: 코드 모션 (숨쉬기, 공격 찌르기·찌그러짐, 스킬 점프·회전)
    ///  - 아무 그림도 없으면: 계열색 원
    /// 적이 오른쪽에 있으면 좌우 반전 (시트 원본은 왼쪽을 보고 공격).
    /// </summary>
    public class UnitView : MonoBehaviour
    {
        const float IdleFps = 5f;
        const float AttackMax = 0.42f, SkillTime = 0.7f;

        enum Act { Idle, Attack, Skill }

        SpriteRenderer _sr, _aura;
        Sprite[] _frames;
        Sprite _still;
        bool _sheet, _hasArt;
        float _baseScale = 1f, _t, _actT, _actLen, _phase;
        Act _act;
        Vector2 _dir = Vector2.left;
        CharacterData _data;
        int _star;

        /// <summary>칸 크기(월드 1) 기준 몸 크기.</summary>
        public float Height { get; private set; }

        public void Init(CharacterData data)
        {
            _data = data;
            _frames = data.Frames;
            _sheet = _frames != null;
            _still = _sheet ? _frames[0] : data.sprite;
            _hasArt = _still != null;
            _phase = Random.value * 10f;

            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = _hasArt ? _still : MagicalGirlDefense.SpriteFactory.Circle;
            _sr.color = _hasArt ? Color.white : LineageColors.Of(data);
            _sr.sortingOrder = 10;

            // 3★ 오라 (발밑 빛)
            var auraGo = new GameObject("Aura");
            auraGo.transform.SetParent(transform.parent, false);
            _aura = auraGo.AddComponent<SpriteRenderer>();
            _aura.sprite = MagicalGirlDefense.SpriteFactory.Glow;
            _aura.sortingOrder = 9;
            _aura.enabled = false;
        }

        public void SetStar(int star)
        {
            _star = star;
            float starScale = 0.85f + 0.08f * star;
            if (_sheet)
            {
                // 시트 칸 1개 = 월드 1, 캐릭터 키 ≈ 칸의 78% → 칸(1.0) 안에 맞게 1.15배
                _baseScale = 1.15f * starScale;
                transform.localPosition = new Vector3(0f, -0.42f, 0f);   // 발끝을 칸 아래쪽에
                Height = 0.9f * starScale;
            }
            else
            {
                Vector2 size = _sr.sprite.bounds.size;
                float fit = 0.9f / Mathf.Max(0.01f, Mathf.Max(size.x, size.y));
                _baseScale = fit * (_hasArt ? 1f : 0.7f) * starScale;
                transform.localPosition = Vector3.zero;
                Height = 0.9f * starScale;
            }
            transform.localScale = Vector3.one * _baseScale;

            _aura.enabled = star >= CharacterData.MaxStar;
            _aura.transform.localPosition = new Vector3(0f, _sheet ? -0.3f : -0.2f, 0f);
            _aura.transform.localScale = new Vector3(1.3f, 0.55f, 1f);
        }

        /// <summary>모습 변경 (세이라 공명). sprite가 null이면 기본 그림, color는 오라·원 색.</summary>
        public void SetForm(Sprite sprite, Lineage color)
        {
            _formColor = color;
            if (_sheet) return;
            var s = sprite != null ? sprite : _data.sprite;
            if (s == null || s == _still) return;
            _still = s;
            _hasArt = true;
            _sr.sprite = s;
            _sr.color = Color.white;
            SetStar(_star);
        }

        Lineage _formColor = Lineage.None;

        /// <summary>공격 또는 스킬 동작 시작. interval: 다음 공격까지 시간 (빠른 유닛은 동작도 빠르게).</summary>
        public void Play(bool skill, Vector2 targetPos, float interval)
        {
            _dir = targetPos - (Vector2)transform.parent.position;
            if (_dir.sqrMagnitude < 1e-4f) _dir = Vector2.left;
            _dir.Normalize();
            _sr.flipX = _dir.x > 0.05f;

            // 스킬 동작 중에는 일반 공격으로 끊지 않음
            if (_act == Act.Skill && !skill && _actT < _actLen) return;
            _act = skill ? Act.Skill : Act.Attack;
            _actT = 0f;
            _actLen = skill ? SkillTime : Mathf.Min(AttackMax, interval * 0.9f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _t += dt;
            if (_act != Act.Idle)
            {
                _actT += dt;
                if (_actT >= _actLen) _act = Act.Idle;
            }

            if (_aura.enabled)
            {
                var c = _formColor != Lineage.None ? LineageColors.Of(_formColor) : LineageColors.Of(_data);
                c.a = 0.45f + 0.2f * Mathf.Sin((_t + _phase) * 3f);
                _aura.color = c;
            }

            if (_sheet) AnimateSheet();
            else AnimateCode();
        }

        void AnimateSheet()
        {
            int row, col;
            if (_act == Act.Idle)
            {
                row = SpriteSheet.Idle;
                col = (int)((_t + _phase) * IdleFps) % SpriteSheet.Cols;
            }
            else
            {
                row = _act == Act.Skill ? SpriteSheet.Skill : SpriteSheet.Attack;
                col = Mathf.Min(SpriteSheet.Cols - 1, (int)(_actT / _actLen * SpriteSheet.Cols));
            }
            _sr.sprite = SpriteSheet.Frame(_frames, row, col);

            // 시트에도 살짝 무게감: 공격 순간 앞으로 밀기
            Vector3 basePos = new Vector3(0f, -0.42f, 0f);
            float push = _act == Act.Attack ? Mathf.Sin(Mathf.Clamp01(_actT / _actLen) * Mathf.PI) * 0.05f : 0f;
            transform.localPosition = basePos + (Vector3)(_dir * push);
        }

        void AnimateCode()
        {
            float t = _t + _phase;
            Vector2 offset = new Vector2(0f, Mathf.Sin(t * 2.6f) * 0.025f);     // 숨쉬기
            float sx = 1f + Mathf.Sin(t * 2.6f) * 0.015f, sy = 1f - Mathf.Sin(t * 2.6f) * 0.015f;
            float rot = 0f;

            if (_act == Act.Attack)
            {
                // 0~35% 웅크림 → 35~60% 앞으로 찌르기 → 복귀
                float p = _actT / _actLen;
                if (p < 0.35f) { float k = p / 0.35f; sx += 0.08f * k; sy -= 0.1f * k; offset -= _dir * 0.04f * k; }
                else
                {
                    float k = Mathf.Sin((p - 0.35f) / 0.65f * Mathf.PI);
                    offset += _dir * 0.14f * k;
                    sx -= 0.05f * k; sy += 0.08f * k;
                    rot = -Mathf.Sign(_dir.x == 0 ? -1 : _dir.x) * 8f * k;
                }
            }
            else if (_act == Act.Skill)
            {
                // 점프 + 한 바퀴 반짝 회전 + 커짐
                float p = _actT / _actLen;
                float jump = Mathf.Sin(p * Mathf.PI);
                offset.y += 0.22f * jump;
                sx *= 1f + 0.15f * jump; sy *= 1f + 0.15f * jump;
                rot = p < 0.6f ? 0f : Mathf.Sin((p - 0.6f) / 0.4f * Mathf.PI * 2f) * 6f;
            }

            transform.localPosition = offset;
            transform.localScale = new Vector3(_baseScale * sx, _baseScale * sy, 1f);
            transform.localRotation = Quaternion.Euler(0f, 0f, rot);
        }
    }
}
