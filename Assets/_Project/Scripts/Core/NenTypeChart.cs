using UnityEngine;

namespace HunterNenRPG.Core
{
    /// <summary>
    /// Lục giác tương khắc hệ Niệm (lấy cảm hứng từ Hunter x Hunter).
    /// Tương khắc mang lại bonus/giảm sát thương rõ rệt trong chiến đấu theo lượt.
    /// </summary>
    public static class NenTypeChart
    {
        public static float GetDamageMultiplier(NenType attacker, NenType defender)
        {
            if (attacker == defender) return 1.0f;

            // Vòng khắc cơ bản:
            // Enhancer -> Conjurer -> Manipulator -> Emitter -> Transmuter -> Enhancer
            // Specialist có lợi thế nhẹ trước cả 5 hệ thường và chịu sát thương lớn hơn từ Specialist khác
            if (attacker == NenType.Specialist) return 1.15f;
            if (defender == NenType.Specialist) return 1.0f;

            switch (attacker)
            {
                case NenType.Enhancer:
                    if (defender == NenType.Conjurer) return 1.25f;
                    if (defender == NenType.Transmuter) return 0.85f;
                    break;
                case NenType.Conjurer:
                    if (defender == NenType.Manipulator) return 1.25f;
                    if (defender == NenType.Enhancer) return 0.85f;
                    break;
                case NenType.Manipulator:
                    if (defender == NenType.Emitter) return 1.25f;
                    if (defender == NenType.Conjurer) return 0.85f;
                    break;
                case NenType.Emitter:
                    if (defender == NenType.Transmuter) return 1.25f;
                    if (defender == NenType.Manipulator) return 0.85f;
                    break;
                case NenType.Transmuter:
                    if (defender == NenType.Enhancer) return 1.25f;
                    if (defender == NenType.Emitter) return 0.85f;
                    break;
            }

            return 1.0f;
        }

        public static Color GetNenColor(NenType type)
        {
            switch (type)
            {
                case NenType.Enhancer: return new Color(0.95f, 0.45f, 0.18f);    // Cam lửa
                case NenType.Transmuter: return new Color(0.32f, 0.72f, 1.0f);   // Xanh điện
                case NenType.Emitter: return new Color(0.98f, 0.82f, 0.25f);     // Vàng phóng xạ
                case NenType.Conjurer: return new Color(0.35f, 0.85f, 0.55f);    // Lục xích niệm
                case NenType.Manipulator: return new Color(0.75f, 0.45f, 0.98f); // Tím thao túng
                case NenType.Specialist: return new Color(0.95f, 0.28f, 0.55f);  // Hồng đặc chất
                default: return Color.white;
            }
        }

        public static Color GetRarityColor(HeroRarity rarity)
        {
            switch (rarity)
            {
                case HeroRarity.SSR: return new Color(1.0f, 0.78f, 0.20f);
                case HeroRarity.SR: return new Color(0.78f, 0.42f, 1.0f);
                default: return new Color(0.45f, 0.76f, 0.96f);
            }
        }
    }
}
