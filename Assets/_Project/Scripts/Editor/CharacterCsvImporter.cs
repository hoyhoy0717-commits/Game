using System;
using System.Globalization;
using System.IO;
using MagicalGirlDefense.Data;
using UnityEditor;
using UnityEngine;

namespace MagicalGirlDefense.EditorTools
{
    /// <summary>
    /// characters.csv → CharacterData 에셋 생성/갱신.
    /// 컬럼: id,name,grade,element,role,attack,attackSpeed,range,skillType,skillChance,skillValue,skillRadius,skillDuration,description
    /// </summary>
    public static class CharacterCsvImporter
    {
        const string CsvPath = "Assets/_Project/Data/characters.csv";
        const string OutDir = "Assets/_Project/Data/Characters";

        [MenuItem("Tools/MagicalGirl/Import Characters")]
        public static void Import()
        {
            if (!File.Exists(CsvPath))
            {
                Debug.LogError($"CSV not found: {CsvPath}");
                return;
            }
            if (!AssetDatabase.IsValidFolder(OutDir))
                AssetDatabase.CreateFolder("Assets/_Project/Data", "Characters");

            var lines = File.ReadAllLines(CsvPath);
            int count = 0;
            for (int i = 1; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;

                var c = line.Split(',');
                if (c.Length < 13)
                {
                    Debug.LogWarning($"Line {i + 1}: column count {c.Length} < 13, skipped");
                    continue;
                }

                string id = c[0].Trim();
                string path = $"{OutDir}/{id}.asset";
                var data = AssetDatabase.LoadAssetAtPath<CharacterData>(path);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<CharacterData>();
                    AssetDatabase.CreateAsset(data, path);
                }

                data.id = id;
                data.displayName = c[1].Trim();
                data.grade = ParseEnum<Grade>(c[2]);
                data.element = ParseEnum<Element>(c[3]);
                data.role = ParseEnum<Role>(c[4]);
                data.attack = F(c[5]);
                data.attackSpeed = F(c[6]);
                data.range = F(c[7]);
                data.skillType = ParseEnum<SkillType>(c[8]);
                data.skillChance = F(c[9]);
                data.skillValue = F(c[10]);
                data.skillRadius = F(c[11]);
                data.skillDuration = F(c[12]);
                data.description = c.Length > 13 ? string.Join(",", c, 13, c.Length - 13).Trim() : "";

                EditorUtility.SetDirty(data);
                count++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Imported {count} characters (expected 48).");
        }

        static float F(string s) =>
            string.IsNullOrWhiteSpace(s) ? 0f : float.Parse(s.Trim(), CultureInfo.InvariantCulture);

        static T ParseEnum<T>(string s) where T : struct =>
            (T)Enum.Parse(typeof(T), s.Trim(), true);
    }
}
