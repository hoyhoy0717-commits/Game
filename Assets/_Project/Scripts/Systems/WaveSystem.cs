using System.Collections.Generic;
using MagicalGirlDefense.Core;
using MagicalGirlDefense.Data;
using MagicalGirlDefense.Entities;
using UnityEngine;
using UnityEngine.Pool;

namespace MagicalGirlDefense.Systems
{
    public enum Phase { Prep, Battle }

    public enum TargetMode { First, Boss, LowHp, HighHp }

    /// <summary>
    /// 웨이브 진행: [준비] → [전투 20초: 적 생성] → (준비시간 ON이면 [준비]) → 다음 웨이브 ...
    /// 적은 웨이브가 끝나도 남아서 계속 돌기 때문에 누적됨.
    /// </summary>
    public class WaveSystem
    {
        public const float BattleDuration = 20f;
        public const float PrepDuration = 8f;
        public const float FirstPrepDuration = 15f;

        readonly GameManager _gm;
        readonly ObjectPool<Enemy> _pool;
        public readonly List<Enemy> Enemies = new List<Enemy>();

        public int Wave { get; private set; }
        public Phase Phase { get; private set; } = Phase.Prep;
        public float PhaseTimer { get; private set; } = FirstPrepDuration;
        public Enemy Boss { get; private set; }
        public float BossTimer { get; private set; }
        public int AliveCount => Enemies.Count;
        public int Kills { get; private set; }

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
            PhaseTimer -= dt;
            if (PhaseTimer <= 0f)
            {
                if (Phase == Phase.Prep) StartWave();
                else EndWave();
            }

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

            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                if (i >= Enemies.Count) continue;
                Enemies[i].Tick(dt, _gm.Path, this);
            }

            if (Boss != null && Boss.Alive)
            {
                BossTimer -= dt;
                if (BossTimer <= 0f) _gm.Lose("보스 제한시간 초과");
            }

            if (AliveCount > WaveTable.EnemyLimit) _gm.Lose($"필드 몬스터가 {WaveTable.EnemyLimit}마리를 넘었어요");
        }

        // ---------- 제작자 모드 ----------

        /// <summary>필드의 적을 보상 없이 모두 제거.</summary>
        public void DevClearEnemies()
        {
            foreach (var e in Enemies) _pool.Release(e);
            Enemies.Clear();
            Boss = null;
            _toSpawn = 0;
        }

        /// <summary>적을 비우고 지정 웨이브 직전 준비 단계로 이동.</summary>
        public void DevJumpTo(int wave)
        {
            DevClearEnemies();
            Wave = Mathf.Clamp(wave, 1, WaveTable.FinalWave) - 1;
            Phase = Phase.Prep;
            PhaseTimer = 0.5f;
        }

        /// <summary>현재 전투를 바로 끝내고 다음 웨이브로 (남은 적은 그대로).</summary>
        public void DevEndBattle()
        {
            if (Phase == Phase.Battle) { _toSpawn = 0; PhaseTimer = 0f; }
            else PhaseTimer = 0f;
        }

        /// <summary>준비시간 건너뛰기.</summary>
        public void SkipPrep()
        {
            if (Phase == Phase.Prep) PhaseTimer = 0f;
        }

        void StartWave()
        {
            Wave++;
            Phase = Phase.Battle;
            _current = _gm.Db.waveTable.Get(Wave);
            _toSpawn = _current.enemyCount;
            _spawnTimer = 0f;
            _gm.OnWaveStart(Wave);
            PhaseTimer = Wave >= WaveTable.FinalWave ? float.PositiveInfinity : BattleDuration;
        }

        void EndWave()
        {
            _gm.OnWaveEnd(Wave);
            if (_gm.PrepEnabled)
            {
                Phase = Phase.Prep;
                PhaseTimer = PrepDuration;
            }
            else StartWave();
        }

        void Spawn()
        {
            var e = _pool.Get();
            e.Spawn(_current, _gm.Path, _gm.EnemySprite(_current, Wave), GameManager.DevMode ? GameManager.DevHpMul : 1f);
            Enemies.Add(e);
            if (_current.isBoss)
            {
                Boss = e;
                BossTimer = _current.bossTimeLimit + _gm.Synergy.Mods.bossTime;
            }
        }

        public void OnEnemyKilled(Enemy e)
        {
            if (!Enemies.Remove(e)) return;
            Kills++;
            _gm.OnEnemyKilled(e);
            _pool.Release(e);
            if (e == Boss)
            {
                Boss = null;
                _gm.OnBossKilled(Wave);
            }
        }

        /// <summary>사거리 내 적 중 우선순위에 맞는 대상.</summary>
        public Enemy FindTarget(Vector2 from, float range, TargetMode mode)
        {
            float r2 = range * range;
            Enemy best = null;
            for (int i = 0; i < Enemies.Count; i++)
            {
                var e = Enemies[i];
                if (!e.Alive || (e.Pos - from).sqrMagnitude > r2) continue;
                if (best == null || Better(e, best, mode)) best = e;
            }
            return best;
        }

        static bool Better(Enemy a, Enemy b, TargetMode mode)
        {
            switch (mode)
            {
                case TargetMode.Boss:
                    if (a.IsBoss != b.IsBoss) return a.IsBoss;
                    return a.Distance > b.Distance;
                case TargetMode.LowHp: return a.Hp < b.Hp;
                case TargetMode.HighHp: return a.Hp > b.Hp;
                default: return a.Distance > b.Distance;
            }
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
