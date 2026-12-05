using MagicalGirlDefense.Core;
using MagicalGirlDefense.Data;

namespace MagicalGirlDefense.Systems
{
    public class ShopSystem
    {
        readonly GameManager _gm;
        public readonly CharacterData[] Offers;

        public ShopSystem(GameManager gm)
        {
            _gm = gm;
            Offers = new CharacterData[gm.Db.shop.shopSlots];
        }

        ShopConfig Cfg => _gm.Db.shop;

        public void Refresh()
        {
            for (int i = 0; i < Offers.Length; i++)
            {
                var tier = Cfg.RollTier(_gm.Level, _gm.Rng);
                var pool = _gm.Db.ByTier(tier);
                // 해당 등급에 캐릭터가 없으면 한 단계씩 낮춤
                while (pool.Count == 0 && tier > Tier.Common)
                {
                    tier--;
                    pool = _gm.Db.ByTier(tier);
                }
                Offers[i] = pool.Count > 0 ? pool[_gm.Rng.Next(pool.Count)] : null;
            }
        }

        /// <summary>상점 고정 (웨이브 종료 시 자동 새로고침 안 함).</summary>
        public bool Locked { get; set; }

        /// <summary>이번 웨이브 남은 무료 새로고침 (알바생·신입 시너지).</summary>
        public int FreeRerolls { get; private set; }

        public void OnWaveEnd()
        {
            FreeRerolls = _gm.Synergy.Mods.freeReroll;
            if (!Locked) Refresh();
        }

        public bool Reroll()
        {
            if (FreeRerolls > 0) { FreeRerolls--; Refresh(); return true; }
            if (_gm.Coins < Cfg.rerollCost) return false;
            _gm.Coins -= Cfg.rerollCost;
            Refresh();
            return true;
        }

        public bool Buy(int index)
        {
            var d = Offers[index];
            if (d == null || _gm.Coins < d.Cost || !_gm.Board.CanAdd(d)) return false;
            _gm.Coins -= d.Cost;
            Offers[index] = null;
            _gm.Board.AddNew(d);
            return true;
        }

        public bool BuyXp()
        {
            if (_gm.Coins < Cfg.buyXpCost || _gm.IsMaxLevel) return false;
            _gm.Coins -= Cfg.buyXpCost;
            _gm.AddXp(Cfg.buyXpAmount);
            return true;
        }
    }
}
