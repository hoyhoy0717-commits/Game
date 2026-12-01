using System;
using System.Collections.Generic;
using UnityEngine;

namespace MagicalGirlDefense.Data
{
    [Serializable]
    public class WaveEntry
    {
        public int wave;
        public bool isBoss;
        public string bossId;         // 보스 웨이브만 사용
        public int enemyCount;
        public float spawnInterval;
        public float hp;
        public float defense;
        public float moveSpeed;
        public int goldPerKill;
        public float bossTimeLimit;   // 보스 웨이브만 사용
    }

    [CreateAssetMenu(menuName = "MagicalGirl/WaveTable", fileName = "WaveTable")]
    public class WaveTable : ScriptableObject
    {
        public const int FinalWave = 100;
        public const int EnemyLimit = 100;

        public List<WaveEntry> waves = new List<WaveEntry>();

        public WaveEntry Get(int wave) => waves[Mathf.Clamp(wave - 1, 0, waves.Count - 1)];
    }
}
