using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace MagicalGirlDefense.Data
{
    /// <summary>효과 하나: 범위 + 능력 + 값.</summary>
    public struct EffectSpec
    {
        public StatScope scope;
        public SynergyStat stat;
        public float value;
    }

    /// <summary>
    /// 시너지 정의 (화폐전쟁·롤토체스 방식: 인원 단계마다 고유 효과가 새로 열림).
    /// - Lineage: 해당 계열 캐릭터 수 (Rainbow는 모든 계열 +1, 세이라는 인접 아군 계열 공명)
    /// - Trait:   성향·소속 캐릭터 수
    /// - Link:    owner가 필드에 있고 partners 중 한 명과 condition을 만족하면 발동 (owner만 강해짐)
    /// 같은 캐릭터 여러 명은 1명으로 계산.
    /// </summary>
    [CreateAssetMenu(menuName = "MagicalGirl/Synergy", fileName = "Synergy")]
    public class SynergyData : ScriptableObject
    {
        public string id;
        public string displayName;
        public SynergyKind kind;
        public Lineage lineage;
        public string tag;                                  // Trait 키
        public string ownerId;                              // Link 주인
        public List<string> memberIds = new List<string>(); // Link 상대
        public LinkCondition condition;

        public int[] thresholds = { 2 };
        [Tooltip("단계별 효과. 예: M.Atk=10;G.WaveGold=2 (각 단계는 그 단계의 전체 효과)")]
        public string[] tierEffects = { "" };
        [TextArea] public string[] tierTexts = { "" };
        [TextArea] public string description;              // 한 줄 소개
        public Sprite icon;

        [NonSerialized] List<EffectSpec>[] _parsed;

        /// <summary>활성 단계 인덱스. 미활성이면 -1.</summary>
        public int LevelFor(int count)
        {
            int level = -1;
            for (int i = 0; i < thresholds.Length; i++)
                if (count >= thresholds[i]) level = i;
            return level;
        }

        public List<EffectSpec> EffectsAt(int level)
        {
            if (_parsed == null || _parsed.Length != tierEffects.Length)
            {
                _parsed = new List<EffectSpec>[tierEffects.Length];
                for (int i = 0; i < tierEffects.Length; i++) _parsed[i] = Parse(tierEffects[i], id);
            }
            return level >= 0 && level < _parsed.Length ? _parsed[level] : new List<EffectSpec>();
        }

        public string TextAt(int level) =>
            tierTexts != null && level >= 0 && level < tierTexts.Length ? tierTexts[level] : "";

        /// <summary>"M.Atk=10;T.Aspd=5;G.WaveGold=2" → 효과 목록.</summary>
        public static List<EffectSpec> Parse(string spec, string owner = "")
        {
            var list = new List<EffectSpec>();
            if (string.IsNullOrWhiteSpace(spec)) return list;
            foreach (var raw in spec.Split(';'))
            {
                var part = raw.Trim();
                if (part.Length == 0) continue;
                int eq = part.IndexOf('=');
                string key = eq >= 0 ? part.Substring(0, eq).Trim() : part;
                float value = 1f;
                if (eq >= 0) float.TryParse(part.Substring(eq + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

                var scope = StatScope.Members;
                if (key.Length > 2 && key[1] == '.')
                {
                    scope = char.ToUpperInvariant(key[0]) switch { 'T' => StatScope.Team, 'G' => StatScope.Global, _ => StatScope.Members };
                    key = key.Substring(2);
                }
                if (!Enum.TryParse(key, true, out SynergyStat stat))
                {
                    Debug.LogWarning($"[Synergy {owner}] 알 수 없는 효과: {part}");
                    continue;
                }
                if (stat >= SynergyStat.InterestCap) scope = StatScope.Global;
                list.Add(new EffectSpec { scope = scope, stat = stat, value = value });
            }
            return list;
        }
    }
}
