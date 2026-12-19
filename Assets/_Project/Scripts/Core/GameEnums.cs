using System;

namespace HunterNenRPG.Core
{
    public enum NenType
    {
        Enhancer,    // Cường Hóa
        Transmuter,  // Biến Hóa
        Emitter,     // Phóng Xạ
        Conjurer,    // Cụ Thể Hóa
        Manipulator, // Thao Túng
        Specialist   // Đặc Chất
    }

    public enum HeroRarity
    {
        R = 1,
        SR = 2,
        SSR = 3
    }

    public enum SkillKind
    {
        Basic,    // Đánh thường (hồi Aura)
        NenSkill, // Kỹ năng Niệm (tốn Aura hoặc cooldown)
        Ultimate  // Tuyệt kỹ Hatsu (tốn nhiều Aura, hiệu ứng mạnh)
    }

    public enum TargetType
    {
        SingleEnemy,
        AllEnemies,
        Self,
        SingleAlly,
        AllAllies
    }

    public enum BattleState
    {
        Preparing,
        WaitingForPlayer,
        ExecutingAction,
        Victory,
        Defeat
    }

    public enum GameScreen
    {
        Lobby,
        Gacha,
        Roster,
        StageSelect,
        Battle
    }

    public static class NenLocalization
    {
        public static string GetVietnameseName(NenType type)
        {
            switch (type)
            {
                case NenType.Enhancer: return "Cường Hóa";
                case NenType.Transmuter: return "Biến Hóa";
                case NenType.Emitter: return "Phóng Xạ";
                case NenType.Conjurer: return "Cụ Thể Hóa";
                case NenType.Manipulator: return "Thao Túng";
                case NenType.Specialist: return "Đặc Chất";
                default: return type.ToString();
            }
        }

        public static string GetRarityLabel(HeroRarity rarity)
        {
            switch (rarity)
            {
                case HeroRarity.SSR: return "SSR";
                case HeroRarity.SR: return "SR";
                default: return "R";
            }
        }
    }
}
