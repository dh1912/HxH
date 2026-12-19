using System;
using System.Collections.Generic;
using UnityEngine;
using HunterNenRPG.Core;

namespace HunterNenRPG.Data
{
    [Serializable]
    public class EnemySpawnEntry
    {
        public HeroData enemyHero;
        public int level = 1;
        public int stars = 1;
        public float statMultiplier = 1.0f;
    }

    [CreateAssetMenu(fileName = "NewStage", menuName = "HunterNenRPG/Stage Data")]
    public class StageData : ScriptableObject
    {
        public string stageId;
        public string arcName;
        public string stageName;
        [TextArea(2, 3)]
        public string description;
        public int recommendedPower = 1000;

        [Header("Rewards")]
        public int rewardJenny = 500;
        public int rewardNenCrystals = 160;

        [Header("Enemies")]
        public List<EnemySpawnEntry> enemies = new List<EnemySpawnEntry>();

        [Header("Arena Visual Theme")]
        public Color floorColor = new Color(0.16f, 0.20f, 0.24f);
        public Color ambientColor = new Color(0.35f, 0.42f, 0.55f);
    }
}
