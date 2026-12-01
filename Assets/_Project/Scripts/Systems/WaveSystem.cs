using System.Collections.Generic;
using MagicalGirlDefense.Core;
using MagicalGirlDefense.Data;
using MagicalGirlDefense.Entities;
using UnityEngine;
using UnityEngine.Pool;

namespace MagicalGirlDefense.Systems
{
    public class WaveSystem
    {
        public const float WaveDuration = 20f;

        readonly GameManager _gm;
        readonly ObjectPool<Enemy> _pool;
        public readonly List<Enemy> Enemies = new List<Enemy>();

        public int Wave { get; private set; }
        public float WaveTimer { get; private set; }
        public Enemy Boss { get; private set; }
        public float BossTimer { get; private set; }
        public int AliveCount => Enemies.Count;

        WaveEntry _current;
        int _toSpawn;
        float _spawnTimer;

        public WaveSystem(GameManager gm, Transform root)
        {
            _gm = gm;
            _pool = new ObjectPool<Enemy>(
                () =>
                {
                    var go = new GameObject("Enemy");
                    go.transform.SetParent(root, false);
                    return go.AddComponent<Enemy>();
                },
                e => e.gameObject.SetActive(true),
                e => e.gameObject.SetActive(false),
                e => Object.Destroy(e.gameObject),
                collectionCheck: false, defaultCapacity: 128, maxSize: 512);
        }

        public void Tick(float dt)
        {
            WaveTimer -= dt;
            if (Wave == 0 || WaveTimer <= 0f) NextWave();

            if (_toSpawn > 0)
            {
                _spawnTimer -= dt;
                while (_toSpawn > 0 && _spawnTimer <= 0f)
                {
                    Spawn();
                    _toSpawn--;
                    _spawnTimer += Mathf.Max(0.05f, _current.spawnInterval);
                }
            }

            float globalSlow = _gm.Synergy.Mods.enemySlowPct;
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                if (i >= Enemies.Count) continue;
                Enemies[i].Tick(dt, _gm.Path, this, globalSlow);
            }

            if (Boss != null && Boss.Alive)
            {
                BossTimer -= dt;
                if (BossTimer <= 0f) _gm.Lose("보스 제한시간 초과");
            }

            if (AliveCount > WaveTable.EnemyLimit) _gm.Lose($"적이 {WaveTable.EnemyLimit}마리를 넘었어요");
        }

        void NextWave()
        {
            if (Wave > 0) _gm.OnWaveEnd(Wave);
            if (Wave >= WaveTable.FinalWave)
            {
                WaveTimer = float.PositiveInfinity; // 마지막 웨이브: 보스 처치 대기
                return;
            }

            Wave++;
            _current = _gm.Db.waveTable.Get(Wave);
            _toSpawn = _current.enemyCount;
            _spawnTimer = 0f;
            WaveTimer = Wave >= WaveTable.FinalWave ? float.PositiveInfinity : WaveDuration;
        }

        void Spawn()
        {
            var e = _pool.Get();
            e.Spawn(_current, _gm.Path);
            Enemies.Add(e);
            if (_current.isBoss)
            {
                Boss = e;
                BossTimer = _current.bossTimeLimit;
            }
        }

        public void OnEnemyKilled(Enemy e)
        {
            if (!Enemies.Remove(e)) return;
            _pool.Release(e);
            if (e == Boss)
            {
                Boss = null;
                _gm.OnBossKilled(Wave);
            }
        }

        /// <summary>사거리 내에서 가장 앞선 적.</summary>
        public Enemy FindTarget(Vector2 from, float range)
        {
            float r2 = range * range;
            Enemy best = null;
            for (int i = 0; i < Enemies.Count; i++)
            {
                var e = Enemies[i];
                if (!e.Alive || (e.Pos - from).sqrMagnitude > r2) continue;
                if (best == null || e.Distance > best.Distance) best = e;
            }
            return best;
        }

        public List<Enemy> InRadius(Vector2 center, float radius)
        {
            var list = new List<Enemy>();
            float r2 = radius * radius;
            foreach (var e in Enemies)
                if (e.Alive && (e.Pos - center).sqrMagnitude <= r2) list.Add(e);
            return list;
        }

        /// <summary>center 기준 가까운 순 최대 count명 (maxDist 이내).</summary>
        public List<Enemy> Nearest(Vector2 center, int count, float maxDist)
        {
            var list = InRadius(center, maxDist);
            list.Sort((a, b) => (a.Pos - center).sqrMagnitude.CompareTo((b.Pos - center).sqrMagnitude));
            if (list.Count > count) list.RemoveRange(count, list.Count - count);
            return list;
        }
    }
}
