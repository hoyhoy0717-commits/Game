using System;
using UnityEngine;

namespace MagicalGirlDefense.Data
{
    /// <summary>
    /// 상점·경제 설정. 수치는 전부 인스펙터에서 조정.
    /// 상점은 실시간: 웨이브 진행 중에도 언제든 구매/새로고침/판매 가능.
    /// </summary>
    [CreateAssetMenu(menuName = "MagicalGirl/ShopConfig", fileName = "ShopConfig")]
    public class ShopConfig : ScriptableObject
    {
        [Serializable]
        public class LevelRow
        {
            public int level;
            public int xpToNext;          // 다음 레벨까지 필요한 경험치 (최대 레벨은 0)
            public int fieldSlots;        // 필드 배치 가능 수
            [Tooltip("Common, Uncommon, Rare, Epic, Legend 순서, 합계 100")]
            public int[] odds = new int[5];
        }

        /// <summary>코드의 기본값이 바뀌면 올림 → Import All이 기존 에셋을 새 기본값으로 갱신.</summary>
        public const int CurrentVersion = 3;
        public int dataVersion = CurrentVersion;

        [Header("상점")]
        public int shopSlots = 5;
        public int rerollCost = 2;
        public int benchSlots = 9;

        [Header("레벨")]
        [Tooltip("시작 레벨 (필드 배치 수 = 레벨)")]
        public int startLevel = 3;

        [Header("경험치")]
        public int buyXpCost = 4;
        public int buyXpAmount = 4;
        public int xpPerWave = 2;

        [Header("코인")]
        public int startCoins = 10;
        public int baseWaveIncome = 4;
        public int interestPer = 10;      // 보유 10코인당
        public int maxInterest = 5;
        public int bossClearBonus = 10;
        [Tooltip("일반 적 처치당 코인 (소수는 누적, 0.2 = 5마리당 1코인)")]
        public float killCoin = 0.2f;

        [Header("레벨표")]
        public LevelRow[] levels =
        {
            new LevelRow { level = 1,  xpToNext = 2,  fieldSlots = 1,  odds = new[] { 100, 0, 0, 0, 0 } },
            new LevelRow { level = 2,  xpToNext = 2,  fieldSlots = 2,  odds = new[] { 100, 0, 0, 0, 0 } },
            new LevelRow { level = 3,  xpToNext = 6,  fieldSlots = 3,  odds = new[] { 100, 0, 0, 0, 0 } },
            new LevelRow { level = 4,  xpToNext = 10, fieldSlots = 4,  odds = new[] { 65, 25, 10, 0, 0 } },
            new LevelRow { level = 5,  xpToNext = 20, fieldSlots = 5,  odds = new[] { 45, 33, 20, 2, 0 } },
            new LevelRow { level = 6,  xpToNext = 36, fieldSlots = 6,  odds = new[] { 30, 40, 25, 5, 0 } },
            new LevelRow { level = 7,  xpToNext = 48, fieldSlots = 7,  odds = new[] { 19, 30, 40, 10, 1 } },
            new LevelRow { level = 8,  xpToNext = 72, fieldSlots = 8,  odds = new[] { 18, 25, 32, 22, 3 } },
            new LevelRow { level = 9,  xpToNext = 84, fieldSlots = 9,  odds = new[] { 15, 20, 25, 30, 10 } },
            new LevelRow { level = 10, xpToNext = 0,  fieldSlots = 10, odds = new[] { 5, 10, 20, 40, 25 } },
        };

        public LevelRow Level(int level) => levels[Mathf.Clamp(level - 1, 0, levels.Length - 1)];

        public int Interest(int currentCoins, int extraCap = 0) =>
            Mathf.Min(currentCoins / interestPer, maxInterest + extraCap);

        public int WaveIncome(int currentCoins, int bonus = 0, int extraCap = 0) =>
            baseWaveIncome + Interest(currentCoins, extraCap) + bonus;

        /// <summary>레벨 확률표에 따라 등급 하나를 뽑음.</summary>
        public Tier RollTier(int level, System.Random rng)
        {
            var odds = Level(level).odds;
            int roll = rng.Next(100), acc = 0;
            for (int i = 0; i < odds.Length; i++)
            {
                acc += odds[i];
                if (roll < acc) return (Tier)i;
            }
            return Tier.Common;
        }
    }
}
