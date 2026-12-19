using System;
using UnityEngine;

namespace HunterNenRPG.Gacha
{
    [Serializable]
    public class GachaBannerConfig
    {
        public string bannerName = "Chiêu Mộ Thợ Săn: Lục Niệm Thức Tỉnh";
        public string rateUpHeroId = "killua";

        [Header("Cost")]
        public int singlePullCost = 160;
        public int tenPullCost = 1600;

        [Header("Rates (%)")]
        [Range(0f, 100f)] public float baseSsrRate = 3.0f;
        [Range(0f, 100f)] public float baseSrRate = 17.0f;

        [Header("Pity")]
        public int softPityStart = 70; // Từ lượt 70 tăng dần tỉ lệ SSR
        public int hardPityLimit = 90; // Lượt 90 chắc chắn ra SSR
    }
}
