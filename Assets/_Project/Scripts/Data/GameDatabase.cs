using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MagicalGirlDefense.Data
{
    /// <summary>
    /// 런타임에서 쓰는 모든 데이터 묶음. Resources/GameDatabase.asset 으로 로드.
    /// Tools > MagicalGirl > Import All 이 자동 생성.
    /// </summary>
    [CreateAssetMenu(menuName = "MagicalGirl/GameDatabase", fileName = "GameDatabase")]
    public class GameDatabase : ScriptableObject
    {
        public const string ResourcePath = "GameDatabase";

        public List<CharacterData> characters = new List<CharacterData>();
        public List<SynergyData> synergies = new List<SynergyData>();
        public WaveTable waveTable;
        public ShopConfig shop;

        Dictionary<Tier, List<CharacterData>> _byTier;

        public List<CharacterData> ByTier(Tier tier)
        {
            if (_byTier == null)
            {
                _byTier = new Dictionary<Tier, List<CharacterData>>();
                foreach (Tier t in System.Enum.GetValues(typeof(Tier)))
                    _byTier[t] = characters.Where(c => c != null && c.tier == t).ToList();
            }
            return _byTier[tier];
        }

        public CharacterData Get(string id) => characters.FirstOrDefault(c => c != null && c.id == id);
    }
}
