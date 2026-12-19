using System;
using UnityEngine;
using HunterNenRPG.Core;

namespace HunterNenRPG.Data
{
    [CreateAssetMenu(fileName = "NewSkill", menuName = "HunterNenRPG/Skill Data")]
    public class SkillData : ScriptableObject
    {
        public string skillId;
        public string displayName;
        [TextArea(2, 4)]
        public string description;
        public SkillKind kind = SkillKind.Basic;
        public TargetType targetType = TargetType.SingleEnemy;

        [Header("Cost & Cooldown")]
        public int auraCost = 0;       // Tốn bao nhiêu Niệm (0-100)
        public int auraGain = 20;      // Hồi bao nhiêu Niệm khi dùng (thường cho đánh thường)
        public int cooldownTurns = 0;

        [Header("Combat Scaling")]
        public float powerMultiplier = 1.0f; // Hệ số ATK (hoặc hồi máu theo ATK/HP)
        public float healMultiplier = 0.0f;  // > 0 nếu hồi máu
        public float shieldRatio = 0.0f;     // > 0 nếu tạo khiên (% max HP)
        public float atkBuffPercent = 0.0f;  // > 0 nếu tăng công trong 2 lượt
        public int stunChancePercent = 0;    // Xác suất làm choáng 1 lượt
        public bool isTrueDamage = false;    // Bỏ qua phòng thủ (ví dụ đòn chuyên biệt)

        [Header("Visuals")]
        public Color effectColor = Color.cyan;
    }
}
