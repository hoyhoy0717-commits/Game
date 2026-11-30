using MagicalGirlDefense.Data;
using UnityEditor;
using UnityEngine;

namespace MagicalGirlDefense.EditorTools
{
    public static class WaveTableGenerator
    {
        const string AssetPath = "Assets/_Project/Data/WaveTable.asset";
        const float BaseHp = 50f;

        [MenuItem("Tools/MagicalGirl/Generate Wave Table (1-100)")]
        public static void Generate()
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

                table.waves.Add(new WaveEntry
                {
                    wave = w,
                    isBoss = boss,
                    enemyCount = boss ? 1 : 40,
                    spawnInterval = boss ? 0f : 0.5f,
                    hp = boss ? hp * 60f : hp,
                    defense = Mathf.Floor(w / 5f) * 2f,
                    moveSpeed = boss ? 0.8f : 1f + Mathf.Min(w, 60) * 0.005f,
                    goldPerKill = boss ? 100 + w * 5 : 1 + w / 20,
                    bossTimeLimit = boss ? 60f : 0f,
                });
            }

            EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssets();
            Debug.Log($"WaveTable generated: {table.waves.Count} waves → {AssetPath}");
        }
    }
}
