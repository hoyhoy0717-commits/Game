using System.Collections.Generic;
using UnityEngine;

namespace MagicalGirlDefense.Data
{
    /// <summary>
    /// 시너지 정의. 필드 위 "서로 다른 캐릭터" 수로 단계 판정 (같은 캐릭터 중복은 1명).
    /// - Lineage: 해당 계열 보유 캐릭터 수 (Rainbow는 모든 계열 +1)
    /// - Tag: 해당 태그 보유 캐릭터 수
    /// - Bond: memberIds 중 필드에 있는 수
    /// </summary>
    [CreateAssetMenu(menuName = "MagicalGirl/Synergy", fileName = "Synergy")]
    public class SynergyData : ScriptableObject
    {
        public string id;
        public string displayName;
        public SynergyKind kind;
        public Lineage lineage;
        public string tag;
        public List<string> memberIds = new List<string>();

        public int[] thresholds = { 2 };
        public SynergyEffect effect;
        public float[] values = { 0f };      // thresholds와 같은 길이
        public SynergyScope scope = SynergyScope.Members;
        [TextArea] public string description;
        public Sprite icon;

        /// <summary>활성 단계 인덱스. 미활성이면 -1.</summary>
        public int LevelFor(int count)
        {
            int level = -1;
            for (int i = 0; i < thresholds.Length; i++)
                if (count >= thresholds[i]) level = i;
            return level;
        }

        /// <summary>설명의 {v}를 "a/b/c"로 바꾸고 현재 단계 값을 강조 (level -1이면 강조 없음).</summary>
        public string Describe(int level)
        {
            var parts = new string[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                string v = values[i].ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
                parts[i] = i == level ? $"<b><color=#e0508c>{v}</color></b>" : v;
            }
            string joined = string.Join("/", parts);
            return description.Contains("{v}") ? description.Replace("{v}", joined) : $"{description} ({joined})";
        }

        public float ValueFor(int count)
        {
            int lv = LevelFor(count);
            return lv < 0 ? 0f : values[Mathf.Min(lv, values.Length - 1)];
        }
    }
}
