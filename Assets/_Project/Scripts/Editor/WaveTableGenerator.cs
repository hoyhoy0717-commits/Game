using MagicalGirlDefense.Data;
using UnityEditor;
using UnityEngine;

namespace MagicalGirlDefense.EditorTools
{
    public static class WaveTableGenerator
    {
        const string AssetPath = "Assets/_Project/Data/WaveTable.asset";
        /// <summary>
        /// 평범하게 플레이했을 때 필드 DPS 추정 (시너지 제외, 1★=1 2★=2.2 3★=5 기준).
        /// 경제 시뮬레이션(시작 3레벨·10코인, 이자·처치 코인 포함) 40판의 중앙값.
        /// </summary>
        static readonly (int wave, float dps)[] PowerCurve =
        {
            (1, 30), (2, 55), (3, 66), (5, 87), (8, 127), (10, 150), (15, 218), (20, 288),
            (25, 390), (30, 510), (40, 850), (50, 1230), (60, 1500), (70, 1750), (80, 1830), (90, 1930), (100, 2000),
        };

        // ---- 난이도 손잡이 (값을 올리면 어려워짐) ----
        const float Coverage = 0.75f;        // 적이 사거리 밖에 있거나 넘치는 피해 손실
        const float WaveSeconds = 28f;       // 전투 20초 + 준비 8초 동안 처리해야 할 양
        const float EarlyDifficulty = 0.9f;  // 1웨이브: 추정 화력의 90% 필요
        const float LateDifficulty = 2.2f;   // 100웨이브: 시뮬 평균 팀(시너지 약하게 가정)의 2.2배 → 시너지·3성 조합 필수
        const float BossExposure = 0.3f;     // 보스는 길을 돌기 때문에 유닛 사거리 안에 있는 시간 비율

        static float Power(int w)
        {
            for (int i = 1; i < PowerCurve.Length; i++)
            {
                var (w1, p1) = PowerCurve[i];
                if (w > w1) continue;
                var (w0, p0) = PowerCurve[i - 1];
                return Mathf.Lerp(p0, p1, (w - w0) / (float)(w1 - w0));
            }
            return PowerCurve[PowerCurve.Length - 1].dps;
        }

        /// <summary>시너지까지 넣은 추정 팀 DPS (시너지 효과는 30웨이브까지 +60%로 늘어난다고 가정).</summary>
        static float TeamDps(int w) => Power(w) * (1f + 0.6f * Mathf.Clamp01((w - 1) / 29f));

        static float Difficulty(int w) =>
            Mathf.Lerp(EarlyDifficulty, LateDifficulty, Mathf.Pow((w - 1) / 99f, 0.8f));

        // 10웨이브마다 보스. 20/40/60/80은 마왕군 간부, 100은 마왕.
        static string BossFor(int wave) => wave switch
        {
            10 => "kaijin",
            20 => "pathos",
            30 => "masked_girls",
            40 => "nemesis",
            50 => "darkshroud_titan",
            60 => "aporia",
            70 => "masked_girls_elite",
            80 => "thanatos",
            90 => "darkshroud_legion",
            100 => "tragoedia",
            _ => null
        };

        [MenuItem("Tools/MagicalGirl/Generate Wave Table (1-100)")]
        public static void Generate() => GenerateTable();

        public static WaveTable GenerateTable()
        {
            var table = AssetDatabase.LoadAssetAtPath<WaveTable>(AssetPath);
            if (table == null)
            {
                table = ScriptableObject.CreateInstance<WaveTable>();
                AssetDatabase.CreateAsset(table, AssetPath);
            }

            table.waves.Clear();
            for (int w = 1; w <= WaveTable.FinalWave; w++)
            {
                bool boss = w % 10 == 0;
                float bossTime = w == 100 ? 120f : 60f;
                // 일반: 웨이브 하나(40마리)를 추정 화력 × 난이도로 처리할 수 있게
                float hp = TeamDps(w) * Coverage * WaveSeconds * Difficulty(w) / 40f;
                // 보스: 제한시간 안에 사거리 안에 있는 시간만큼만 맞는다고 보고 계산 (간부·마왕은 조금 더 단단)
                float bossHp = TeamDps(w) * bossTime * BossExposure * Difficulty(w) / 0.9f * (w % 20 == 0 ? 1.15f : 1f);

                table.waves.Add(new WaveEntry
                {
                    wave = w,
                    isBoss = boss,
                    bossId = BossFor(w),
                    enemyCount = boss ? 1 : 40,
                    spawnInterval = boss ? 0f : 0.5f,
                    hp = Mathf.Round(boss ? bossHp : hp),
                    // 고정 방어력: 최대 20 (낮은 공격력 유닛도 끝까지 쓸 수 있게)
                    defense = Mathf.Floor(w / 10f) * 2f,
                    // 네잎 경로 한 바퀴 64칸 → 일반 적 약 40초에 한 바퀴
                    moveSpeed = boss ? 1.1f : 1.5f + Mathf.Min(w, 60) * 0.006f,
                    bossTimeLimit = boss ? bossTime : 0f,
                });
            }

            EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssets();
            Debug.Log($"WaveTable generated: {table.waves.Count} waves → {AssetPath}");
            return table;
        }
    }
}
