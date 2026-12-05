using System.Collections.Generic;
using MagicalGirlDefense.Core;
using UnityEngine;

namespace MagicalGirlDefense.Systems
{
    /// <summary>
    /// 공용 전투 이펙트: 투사체, 타격 반짝임, 폭발 고리, 빔/연쇄 선, 마법진, 피해 숫자.
    /// 이미지는 흰색 한 장씩 (Art/FX/fx_*.png, 없으면 코드 도형)을 계열색으로 물들여 재사용.
    /// 모든 이펙트는 풀링된 SpriteRenderer 하나 = 파티클 하나.
    /// </summary>
    public class FxSystem
    {
        public enum Shape { Glow, Spark, Ring, Circle, Beam }

        class Item
        {
            public SpriteRenderer sr;
            public float delay, life, age;
            public Vector2 from, to;
            public float arc;              // 투사체 포물선 높이
            public float size0, size1;     // 시작/끝 크기 (월드)
            public float width;            // Beam 두께
            public float spin;             // 회전 속도 (도/초)
            public Color color;
            public bool fadeIn;
        }

        public struct FloatText
        {
            public Vector2 pos;
            public string text;
            public Color color;
            public float age;
            public bool big;
            public bool coin;
        }

        public const float TextLife = 0.8f;
        const int MaxTexts = 40;
        const int MaxItems = 400;

        readonly GameManager _gm;
        readonly Transform _root;
        readonly List<Item> _live = new List<Item>();
        readonly Stack<Item> _free = new Stack<Item>();
        readonly List<FloatText> _texts = new List<FloatText>();
        readonly Sprite[] _sprites = new Sprite[5];

        public IReadOnlyList<FloatText> Texts => _texts;

        /// <summary>설정에서 끌 수 있게 (저사양 기기).</summary>
        public bool Enabled = true;
        public bool ShowDamage = true;

        public FxSystem(GameManager gm, Transform parent)
        {
            _gm = gm;
            _root = new GameObject("FX").transform;
            _root.SetParent(parent, false);

            var db = gm.Db;
            _sprites[(int)Shape.Glow] = db.FxSprite("fx_glow") ?? SpriteFactory.Glow;
            _sprites[(int)Shape.Spark] = db.FxSprite("fx_spark") ?? SpriteFactory.Spark;
            _sprites[(int)Shape.Ring] = db.FxSprite("fx_ring") ?? SpriteFactory.Ring;
            _sprites[(int)Shape.Circle] = db.FxSprite("fx_circle") ?? SpriteFactory.MagicCircle;
            _sprites[(int)Shape.Beam] = db.FxSprite("fx_beam") ?? SpriteFactory.Glow;
        }

        // ---------- 조합 이펙트 (CombatSystem이 호출) ----------

        /// <summary>날아가는 탄 + 도착 시 반짝임. 반환값: 도착까지 걸리는 시간.</summary>
        public float Shot(Vector2 from, Vector2 to, Color c, float size = 0.22f, bool big = false)
        {
            float dist = Vector2.Distance(from, to);
            float travel = Mathf.Clamp(dist / 14f, 0.05f, 0.18f);
            Spawn(Shape.Glow, from, to, c, size, size * 0.8f, travel, arc: dist * 0.08f);
            Spawn(Shape.Glow, from, to, Color.white, size * 0.45f, size * 0.35f, travel, arc: dist * 0.08f);
            Hit(to, c, big ? 0.7f : 0.4f, travel);
            return travel;
        }

        public void Hit(Vector2 at, Color c, float size = 0.4f, float delay = 0f)
        {
            Spawn(Shape.Spark, at, at, Color.Lerp(c, Color.white, 0.4f), size * 0.4f, size, 0.18f, delay: delay, spin: 180f);
            Spawn(Shape.Glow, at, at, c, size * 0.6f, size * 1.1f, 0.15f, delay: delay);
        }

        public void Burst(Vector2 at, float radius, Color c, float delay = 0f)
        {
            float d = Mathf.Max(0.6f, radius * 2f);
            Spawn(Shape.Ring, at, at, c, d * 0.2f, d, 0.35f, delay: delay);
            Spawn(Shape.Glow, at, at, c, d * 0.5f, d * 0.9f, 0.3f, delay: delay);
            Spawn(Shape.Spark, at, at, Color.white, d * 0.2f, d * 0.5f, 0.2f, delay: delay, spin: 90f);
        }

        public void Beam(Vector2 from, Vector2 to, Color c, float width = 0.16f, float life = 0.22f)
        {
            Spawn(Shape.Beam, from, to, c, 0f, 0f, life, width: width * 2.2f);
            Spawn(Shape.Beam, from, to, Color.white, 0f, 0f, life * 0.8f, width: width * 0.7f);
        }

        /// <summary>바닥 마법진 (시전자 발밑 또는 장판).</summary>
        public void MagicCircle(Vector2 at, float diameter, Color c, float life = 0.6f, float alpha = 0.9f)
        {
            var col = c; col.a = alpha;
            var it = Spawn(Shape.Circle, at, at, col, diameter * 0.7f, diameter, life, spin: 60f, fadeIn: true);
            if (it != null) it.sr.sortingOrder = 2;
        }

        public void Text(Vector2 at, float dmg, Color c, bool big)
        {
            if (!ShowDamage || !Enabled) return;
            if (_texts.Count >= MaxTexts) _texts.RemoveAt(0);
            _texts.Add(new FloatText
            {
                pos = at + new Vector2(Random.Range(-0.15f, 0.15f), 0.25f),
                text = UI.Theme.Num(dmg),
                color = c,
                big = big,
            });
        }

        /// <summary>처치 코인 획득 "+1" (피해 숫자 설정과 무관하게 표시).</summary>
        public void Coin(Vector2 at, int amount)
        {
            if (_texts.Count >= MaxTexts) _texts.RemoveAt(0);
            _texts.Add(new FloatText
            {
                pos = at + new Vector2(0f, 0.35f),
                text = $"+{amount}G",
                color = new Color(1f, 0.78f, 0.2f),
                coin = true,
            });
            if (Enabled) Spawn(Shape.Spark, at, at + Vector2.up * 0.4f, new Color(1f, 0.85f, 0.3f), 0.25f, 0.4f, 0.35f, spin: 120f);
        }

        // ---------- 기본 파티클 ----------

        Item Spawn(Shape shape, Vector2 from, Vector2 to, Color c, float size0, float size1, float life,
                   float delay = 0f, float arc = 0f, float width = 0f, float spin = 0f, bool fadeIn = false)
        {
            if (!Enabled || _live.Count >= MaxItems) return null;
            var it = _free.Count > 0 ? _free.Pop() : NewItem();
            it.sr.sprite = _sprites[(int)shape];
            it.sr.sortingOrder = 20;
            it.from = from; it.to = to; it.arc = arc;
            it.size0 = size0; it.size1 = size1; it.width = width;
            it.life = Mathf.Max(0.01f, life); it.delay = delay; it.age = 0f;
            it.spin = spin * (Random.value < 0.5f ? -1f : 1f);
            it.color = c; it.fadeIn = fadeIn;
            it.sr.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
            it.sr.enabled = false;
            it.sr.gameObject.SetActive(true);
            _live.Add(it);
            return it;
        }

        Item NewItem()
        {
            var go = new GameObject("fx");
            go.transform.SetParent(_root, false);
            var sr = go.AddComponent<SpriteRenderer>();
            return new Item { sr = sr };
        }

        public void Tick(float dt)
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var it = _live[i];
                if (it.delay > 0f) { it.delay -= dt; continue; }
                it.age += dt;
                float t = it.age / it.life;
                if (t >= 1f)
                {
                    it.sr.gameObject.SetActive(false);
                    _free.Push(it);
                    _live.RemoveAt(i);
                    continue;
                }

                var tr = it.sr.transform;
                it.sr.enabled = true;
                if (it.width > 0f)
                {
                    // 빔: from→to 사이를 늘린 빛, 두께가 점점 얇아짐
                    Vector2 d = it.to - it.from;
                    tr.position = (it.from + it.to) / 2f;
                    tr.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    tr.localScale = new Vector3(d.magnitude + it.width, it.width * (1f - t), 1f);
                }
                else
                {
                    Vector2 p = Vector2.Lerp(it.from, it.to, t);
                    p.y += it.arc * 4f * t * (1f - t);
                    tr.position = p;
                    tr.localScale = Vector3.one * Mathf.Lerp(it.size0, it.size1, t);
                    if (it.spin != 0f) tr.Rotate(0, 0, it.spin * dt);
                }

                float a = it.fadeIn ? Mathf.Min(1f, t * 5f) * (1f - t * t) : 1f - t * t;
                var c = it.color; c.a *= a;
                it.sr.color = c;
            }

            for (int i = _texts.Count - 1; i >= 0; i--)
            {
                var ft = _texts[i];
                ft.age += dt;
                ft.pos.y += dt * 0.6f;
                if (ft.age >= TextLife) _texts.RemoveAt(i); else _texts[i] = ft;
            }
        }
    }
}
