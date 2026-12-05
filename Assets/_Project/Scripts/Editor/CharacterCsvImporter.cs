using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using MagicalGirlDefense.Data;
using UnityEditor;
using UnityEngine;

namespace MagicalGirlDefense.EditorTools
{
    /// <summary>
    /// characters.csv → CharacterData, synergies.csv → SynergyData 에셋 생성/갱신.
    /// 다중 값은 '|'로 구분. 설명 칸 외에는 쉼표 금지.
    /// </summary>
    public static class CharacterCsvImporter
    {
        const string DataDir = "Assets/_Project/Data";
        const string CharCsv = DataDir + "/characters.csv";
        const string SynCsv = DataDir + "/synergies.csv";

        // id,name,magicalName,tier,lineages,tags,role,attack,attackSpeed,range,skillType,skillChance,skillValue,skillRadius,skillDuration,description
        [MenuItem("Tools/MagicalGirl/Import Characters")]
        public static void ImportCharactersMenu() => ImportCharacters();

        public static List<CharacterData> ImportCharacters()
        {
            var list = new List<CharacterData>();
            var rows = ReadRows(CharCsv, 15);
            if (rows == null) return list;
            EnsureFolder("Characters");

            var ids = new HashSet<string>();
            foreach (var (line, c) in rows)
            {
                string id = c[0];
                if (!ids.Add(id)) { Debug.LogError($"Line {line}: duplicate id {id}"); continue; }

                var d = LoadOrCreate<CharacterData>($"{DataDir}/Characters/{id}.asset");
                d.id = id;
                d.displayName = c[1];
                d.magicalName = c[2];
                d.tier = E<Tier>(c[3]);
                d.lineages = Split(c[4]).Select(E<Lineage>).ToList();
                d.tags = Split(c[5]).ToList();
                d.role = E<Role>(c[6]);
                d.attack = F(c[7]);
                d.attackSpeed = F(c[8]);
                d.range = F(c[9]);
                d.skillType = E<SkillType>(c[10]);
                d.skillChance = F(c[11]);
                d.skillValue = F(c[12]);
                d.skillRadius = F(c[13]);
                d.skillDuration = F(c[14]);
                d.description = Rest(c, 15);
                d.portrait = LoadArt($"Characters/{id}_card.png") ?? d.portrait;
                d.sprite = LoadArt($"Characters/{id}_sd.png") ?? d.sprite;
                d.sheet = LoadArt($"Characters/{id}_sheet.png") ?? d.sheet;
                if (id == SeiraForms.Id)
                {
                    var forms = new Sprite[System.Enum.GetValues(typeof(Lineage)).Length];
                    foreach (var kv in SeiraForms.All)
                        if (kv.Key != Lineage.None)
                            forms[(int)kv.Key] = LoadArt($"Characters/{id}_{SeiraForms.SpriteKey(kv.Key)}_sd.png");
                    d.formSprites = forms;
                }
                EditorUtility.SetDirty(d);
                list.Add(d);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Imported {list.Count} characters.");
            return list;
        }

        // id,name,kind,key,members,condition,thresholds,effects,description,texts
        [MenuItem("Tools/MagicalGirl/Import Synergies")]
        public static void ImportSynergiesMenu() => ImportSynergies();

        public static List<SynergyData> ImportSynergies()
        {
            var list = new List<SynergyData>();
            var rows = ReadRows(SynCsv, 10);
            if (rows == null) return list;
            EnsureFolder("Synergies");

            int count = 0;
            foreach (var (line, c) in rows)
            {
                var s = LoadOrCreate<SynergyData>($"{DataDir}/Synergies/{c[0]}.asset");
                s.id = c[0];
                s.displayName = c[1];
                s.kind = E<SynergyKind>(c[2]);
                s.lineage = s.kind == SynergyKind.Lineage ? E<Lineage>(c[3]) : Lineage.None;
                s.tag = s.kind == SynergyKind.Trait ? c[3] : "";
                s.ownerId = s.kind == SynergyKind.Link ? c[3] : "";
                s.memberIds = Split(c[4]).ToList();
                s.condition = c[5].Trim() == "-" ? LinkCondition.Field : E<LinkCondition>(c[5]);
                s.thresholds = Split(c[6]).Select(x => int.Parse(x, CultureInfo.InvariantCulture)).ToArray();
                s.tierEffects = c[7].Split('|').Select(x => x.Trim()).ToArray();
                s.description = c[8];
                s.tierTexts = Rest(c, 9).Split('|').Select(x => x.Trim()).ToArray();
                foreach (var tier in s.tierEffects) SynergyData.Parse(tier, s.id);   // 오타 경고
                s.icon = LoadArt($"Synergies/{s.id}.png")
                         ?? (s.kind == SynergyKind.Link ? LoadArt("Synergies/bond.png") : null)
                         ?? s.icon;

                if (s.tierEffects.Length != s.thresholds.Length || s.tierTexts.Length != s.thresholds.Length)
                    Debug.LogWarning($"Line {line}: {s.id} 단계 수와 효과/설명 수가 달라요");
                EditorUtility.SetDirty(s);
                list.Add(s);
                count++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Imported {count} synergies.");
            return list;
        }

        /// <summary>CSV 2개 임포트 + 웨이브표/상점설정 확보 + Resources/GameDatabase 생성.</summary>
        [MenuItem("Tools/MagicalGirl/Import All")]
        public static void ImportAll()
        {
            var chars = ImportCharacters();
            var syns = ImportSynergies();

            // 웨이브표는 공식으로 만들기 때문에 매번 새로 생성 (수치 조정은 WaveTableGenerator에서)
            var wave = WaveTableGenerator.GenerateTable();
            var shop = LoadOrCreate<ShopConfig>(DataDir + "/ShopConfig.asset");
            if (shop.dataVersion < ShopConfig.CurrentVersion)
            {
                // 규칙이 바뀐 예전 상점 설정 → 새 기본값으로 교체
                var fresh = ScriptableObject.CreateInstance<ShopConfig>();
                EditorUtility.CopySerialized(fresh, shop);
                UnityEngine.Object.DestroyImmediate(fresh);
                EditorUtility.SetDirty(shop);
                Debug.Log("ShopConfig를 새 기본값으로 갱신했어요 (배치 수, 처치 코인).");
            }

            if (!AssetDatabase.IsValidFolder("Assets/_Project/Resources"))
                AssetDatabase.CreateFolder("Assets/_Project", "Resources");
            var db = LoadOrCreate<GameDatabase>("Assets/_Project/Resources/" + GameDatabase.ResourcePath + ".asset");
            db.characters = chars;
            db.synergies = syns;
            db.waveTable = wave;
            db.shop = shop;
            LinkArt(db);
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            Debug.Log($"GameDatabase ready: {chars.Count} characters, {syns.Count} synergies. Press Play.");
        }

        /// <summary>Art 폴더에서 배경·적·UI 아이콘·폰트를 찾아 연결 (없으면 비워 둠).</summary>
        static void LinkArt(GameDatabase db)
        {
            db.backgrounds = GameDatabase.BackgroundIds
                .Select(b => new ArtEntry { id = b.id, displayName = b.name, sprite = LoadArt($"Backgrounds/{b.id}.png") })
                .ToList();

            var enemyIds = new List<string> { "darkshroud_1", "darkshroud_2", "darkshroud_3" };
            enemyIds.AddRange(BossInfo.Ids);
            db.enemies = enemyIds
                .Select(id => new ArtEntry
                {
                    id = id,
                    displayName = BossInfo.Name(id),
                    sprite = LoadArt($"Enemies/{id}.png"),
                    portrait = LoadArt($"Enemies/{id}_portrait.png"),
                })
                .ToList();

            db.ui = GameDatabase.UiIds
                .Select(id => new ArtEntry { id = id, sprite = LoadArt($"UI/{id}.png") })
                .ToList();

            db.fx = GameDatabase.FxIds
                .Select(id => new ArtEntry { id = id, sprite = LoadArt($"FX/{id}.png") })
                .ToList();

            var fontGuid = AssetDatabase.FindAssets("t:Font", new[] { ArtDir + "Fonts" }).FirstOrDefault();
            db.font = fontGuid != null ? AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(fontGuid)) : null;

            int found = db.backgrounds.Count(e => e.sprite != null) + db.enemies.Count(e => e.sprite != null)
                        + db.ui.Count(e => e.sprite != null) + db.fx.Count(e => e.sprite != null);
            Debug.Log($"Art linked: {found} images, font {(db.font != null ? db.font.name : "기본")}");
        }

        // ---------- helpers ----------

        const string ArtDir = "Assets/_Project/Art/";

        /// <summary>Art 폴더의 스프라이트. 없으면 null (?? 연산을 위해 진짜 null 반환).</summary>
        static Sprite LoadArt(string relative)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + relative);
            return sp != null ? sp : null;
        }

        static List<(int line, string[] cols)> ReadRows(string path, int minCols)
        {
            if (!File.Exists(path)) { Debug.LogError($"CSV not found: {path}"); return null; }
            var result = new List<(int, string[])>();
            var lines = File.ReadAllLines(path);
            for (int i = 1; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var c = line.Split(',').Select(x => x.Trim()).ToArray();
                if (c.Length < minCols)
                {
                    Debug.LogWarning($"{Path.GetFileName(path)} line {i + 1}: {c.Length} cols < {minCols}, skipped");
                    continue;
                }
                result.Add((i + 1, c));
            }
            return result;
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        static void EnsureFolder(string name)
        {
            if (!AssetDatabase.IsValidFolder($"{DataDir}/{name}"))
                AssetDatabase.CreateFolder(DataDir, name);
        }

        static IEnumerable<string> Split(string s) =>
            s.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x != "-");

        static string Rest(string[] c, int from) =>
            c.Length > from ? string.Join(",", c, from, c.Length - from) : "";

        static float F(string s) =>
            string.IsNullOrWhiteSpace(s) ? 0f : float.Parse(s, CultureInfo.InvariantCulture);

        static T E<T>(string s) where T : struct => (T)Enum.Parse(typeof(T), s, true);
    }
}
