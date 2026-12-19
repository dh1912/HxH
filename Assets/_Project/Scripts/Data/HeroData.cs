using System.Collections.Generic;
using UnityEngine;
using HunterNenRPG.Core;

namespace HunterNenRPG.Data
{
    [CreateAssetMenu(fileName = "NewHero", menuName = "HunterNenRPG/Hero Data")]
    public class HeroData : ScriptableObject
    {
        public string heroId;
        public string displayName;
        public string title;
        public NenType nenType;
        public HeroRarity rarity;

        [Header("Base Stats (Level 1, 1 Star)")]
        public int baseMaxHp = 1000;
        public int baseAtk = 120;
        public int baseDef = 60;
        public int baseSpeed = 100;

        [Header("3D Visual (Optional Prefab)")]
        [Tooltip("Gắn Prefab 3D FBX/VRM của bạn vào đây. Nếu để trống, game tự tạo nhân vật 3D stylized.")]
        public GameObject modelPrefab;
        public Color primaryColor = Color.white;
        public Color secondaryColor = Color.gray;
        public float modelScale = 1.0f;

        [Header("Skills")]
        public List<SkillData> skills = new List<SkillData>();

        public int GetScaledHp(int level, int stars)
        {
            float lvlFactor = 1f + (level - 1) * 0.09f;
            float starFactor = 1f + (stars - 1) * 0.14f;
            return Mathf.RoundToInt(baseMaxHp * lvlFactor * starFactor);
        }

        public int GetScaledAtk(int level, int stars)
        {
            float lvlFactor = 1f + (level - 1) * 0.085f;
            float starFactor = 1f + (stars - 1) * 0.14f;
            return Mathf.RoundToInt(baseAtk * lvlFactor * starFactor);
        }

        public int GetScaledDef(int level, int stars)
        {
            float lvlFactor = 1f + (level - 1) * 0.075f;
            float starFactor = 1f + (stars - 1) * 0.12f;
            return Mathf.RoundToInt(baseDef * lvlFactor * starFactor);
        }

        public int GetScaledSpeed(int stars)
        {
            return baseSpeed + (stars - 1) * 3;
        }
    }
}
