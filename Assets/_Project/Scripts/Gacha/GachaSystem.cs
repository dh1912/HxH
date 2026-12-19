using System.Collections.Generic;
using UnityEngine;
using HunterNenRPG.Core;
using HunterNenRPG.Data;

namespace HunterNenRPG.Gacha
{
    public class GachaPullResult
    {
        public HeroData hero;
        public bool isNew;
        public int shardsGained;
        public bool triggeredPity;
    }

    /// <summary>
    /// Hệ thống quay thẻ tướng Gacha chuẩn RPG mobile:
    /// - R (80%), SR (17%), SSR (3%)
    /// - Soft Pity từ lượt 70, Hard Pity bảo hiểm SSR ở lượt 90
    /// - Roll 10x đảm bảo tối thiểu 1 SR hoặc SSR
    /// - Trùng tướng tự động quy đổi thành Mảnh Niệm để nâng sao (Awaken)
    /// </summary>
    public class GachaSystem
    {
        private readonly GameManager _gm;
        public GachaBannerConfig Banner { get; }

        public GachaSystem(GameManager gm, GachaBannerConfig banner = null)
        {
            _gm = gm;
            Banner = banner ?? new GachaBannerConfig();
        }

        public bool CanPull(int count)
        {
            int cost = count == 10 ? Banner.tenPullCost : Banner.singlePullCost * count;
            return _gm.SaveData.nenCrystals >= cost;
        }

        public List<GachaPullResult> Pull(int count)
        {
            int cost = count == 10 ? Banner.tenPullCost : Banner.singlePullCost * count;
            if (_gm.SaveData.nenCrystals < cost) return null;

            _gm.SaveData.nenCrystals -= cost;

            var results = new List<GachaPullResult>();
            bool gotHighRarity = false;

            for (int i = 0; i < count; i++)
            {
                bool forceAtLeastSr = (count == 10 && i == 9 && !gotHighRarity);
                var result = PullSingle(forceAtLeastSr);
                if (result.hero.rarity >= HeroRarity.SR) gotHighRarity = true;
                results.Add(result);
            }

            _gm.Save();
            _gm.NotifyChanged();
            return results;
        }

        private GachaPullResult PullSingle(bool forceAtLeastSr)
        {
            _gm.SaveData.pityCounter++;
            int pity = _gm.SaveData.pityCounter;

            float ssrChance = Banner.baseSsrRate;
            if (pity >= Banner.softPityStart)
            {
                ssrChance += (pity - Banner.softPityStart + 1) * 4.5f;
            }

            bool isHardPity = pity >= Banner.hardPityLimit;
            float roll = Random.Range(0f, 100f);

            HeroRarity rolledRarity;
            if (isHardPity || roll < ssrChance)
            {
                rolledRarity = HeroRarity.SSR;
                _gm.SaveData.pityCounter = 0;
            }
            else if (forceAtLeastSr || roll < ssrChance + Banner.baseSrRate)
            {
                rolledRarity = HeroRarity.SR;
            }
            else
            {
                rolledRarity = HeroRarity.R;
            }

            HeroData chosen = PickHeroByRarity(rolledRarity);
            bool isNew = _gm.GrantHeroOrShards(chosen.heroId, out int shards);

            return new GachaPullResult
            {
                hero = chosen,
                isNew = isNew,
                shardsGained = shards,
                triggeredPity = isHardPity
            };
        }

        private HeroData PickHeroByRarity(HeroRarity rarity)
        {
            var pool = _gm.HeroCatalog.FindAll(h => h.rarity == rarity);
            if (pool.Count == 0) pool = _gm.HeroCatalog;

            // 50% tỉ lệ ra nhân vật Rate-Up nếu nằm trong pool SSR
            if (rarity == HeroRarity.SSR && !string.IsNullOrEmpty(Banner.rateUpHeroId))
            {
                var rateUp = pool.Find(h => h.heroId == Banner.rateUpHeroId);
                if (rateUp != null && Random.value < 0.5f)
                {
                    return rateUp;
                }
            }

            return pool[Random.Range(0, pool.Count)];
        }
    }
}
