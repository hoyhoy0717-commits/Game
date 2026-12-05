using MagicalGirlDefense.Data;
using UnityEditor;
using UnityEngine;

namespace MagicalGirlDefense.EditorTools
{
    public static class WaveTableGenerator
    {
        const string AssetPath = "Assets/_Project/Data/WaveTable.asset";
        const float BaseHp = 50f;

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
                float hp = BaseHp * Mathf.Pow(1f + 0.15f * w, 2f) * Mathf.Pow(1.035f, w);
                float bossMul = w == 100 ? 200f : (w % 20 == 0 ? 90f : 60f);

                table.waves.Add(new WaveEntry
                {
                    wave = w,
                    isBoss = boss,
                    bossId = BossFor(w),
                    enemyCount = boss ? 1 : 40,
                    spawnInterval = boss ? 0f : 0.5f,
                    hp = boss ? hp * bossMul : hp,
                    defense = Mathf.Floor(w / 5f) * 2f,
                    // 네잎 경로 한 바퀴 64칸 → 일반 적 약 40초에 한 바퀴
                    moveSpeed = boss ? 1.1f : 1.5f + Mathf.Min(w, 60) * 0.006f,
                    bossTimeLimit = boss ? (w == 100 ? 120f : 60f) : 0f,
                });
            }

            EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssets();
            Debug.Log($"WaveTable generated: {table.waves.Count} waves → {AssetPath}");
            return table;
        }
    }
}
