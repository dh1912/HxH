using System.Collections.Generic;
using UnityEngine;
using HunterNenRPG.Core;

namespace HunterNenRPG.Data
{
    /// <summary>
    /// Tạo dữ liệu mẫu (nhân vật, kỹ năng, màn chơi) ngay khi chạy game nếu chưa gắn ScriptableObject thủ công.
    /// Lưu ý: Mọi nhân vật đều có thể tùy chỉnh hoặc thay thế bằng file .asset trong Assets/_Project/Data/.
    /// </summary>
    public static class StarterRosterFactory
    {
        public static List<HeroData> CreateDefaultHeroes()
        {
            var list = new List<HeroData>();

            // === SSR ===
            list.Add(MakeHero(
                "gon", "Gon Freecss", "Thợ Săn Tân Binh", NenType.Enhancer, HeroRarity.SSR,
                1250, 185, 82, 108,
                new Color(0.18f, 0.72f, 0.32f), new Color(0.95f, 0.48f, 0.15f), 0.96f,
                MakeSkill("gon_basic", "Quyền Cương", "Tấn công cận chiến mạnh mẽ, tích tụ Niệm.", SkillKind.Basic, TargetType.SingleEnemy, 0, 25, 0, 1.0f, color: new Color(0.95f, 0.55f, 0.2f)),
                MakeSkill("gon_nen", "Jajanken: Kéo", "Chém lưỡi Niệm sắc bén, bỏ qua một phần phòng thủ.", SkillKind.NenSkill, TargetType.SingleEnemy, 30, 0, 2, 1.65f, isTrueDamage: true, color: new Color(1.0f, 0.85f, 0.25f)),
                MakeSkill("gon_ult", "Jajanken: Búa", "Đòn Cường Hóa tối thượng giáng sát thương cực đại!", SkillKind.Ultimate, TargetType.SingleEnemy, 100, 0, 0, 3.10f, stunChance: 35, color: new Color(1.0f, 0.42f, 0.12f))
            ));

            list.Add(MakeHero(
                "killua", "Killua Zoldyck", "Tia Chớp Sát Thủ", NenType.Transmuter, HeroRarity.SSR,
                1050, 198, 68, 128,
                new Color(0.82f, 0.88f, 1.0f), new Color(0.25f, 0.62f, 1.0f), 0.95f,
                MakeSkill("kil_basic", "Trảo Ảnh", "Đánh nhanh bằng tốc độ sát thủ.", SkillKind.Basic, TargetType.SingleEnemy, 0, 25, 0, 1.05f, color: new Color(0.45f, 0.82f, 1.0f)),
                MakeSkill("kil_nen", "Lôi Chưởng", "Phóng luồng điện Niệm gây sát thương & có cơ hội làm choáng.", SkillKind.NenSkill, TargetType.SingleEnemy, 30, 0, 2, 1.55f, stunChance: 45, color: new Color(0.35f, 0.72f, 1.0f)),
                MakeSkill("kil_ult", "Thần Tốc (Kanmuru)", "Biến đổi toàn bộ Niệm thành tia sét, đánh toàn bộ kẻ địch!", SkillKind.Ultimate, TargetType.AllEnemies, 100, 0, 0, 2.05f, stunChance: 30, color: new Color(0.55f, 0.92f, 1.0f))
            ));

            list.Add(MakeHero(
                "kurapika", "Kurapika", "Kẻ Săn Xích", NenType.Conjurer, HeroRarity.SSR,
                1180, 170, 88, 114,
                new Color(0.95f, 0.82f, 0.35f), new Color(0.18f, 0.45f, 0.88f), 0.98f,
                MakeSkill("kura_basic", "Dowsing Chain", "Quật xích cụ thể hóa vào mục tiêu.", SkillKind.Basic, TargetType.SingleEnemy, 0, 25, 0, 0.95f, color: new Color(0.4f, 0.9f, 0.6f)),
                MakeSkill("kura_nen", "Holy Chain", "Hồi máu và tạo lá chắn Niệm cho toàn đội.", SkillKind.NenSkill, TargetType.AllAllies, 35, 0, 3, 0f, healMult: 0.95f, shieldRatio: 0.16f, color: new Color(0.35f, 1.0f, 0.65f)),
                MakeSkill("kura_ult", "Chain Jail", "Trói chặt mục tiêu bằng Xích Phán Xét, gây choáng cao!", SkillKind.Ultimate, TargetType.SingleEnemy, 100, 0, 0, 2.75f, stunChance: 80, isTrueDamage: true, color: new Color(1.0f, 0.25f, 0.35f))
            ));

            list.Add(MakeHero(
                "hisoka", "Hisoka Morow", "Ảo Thuật Gia", NenType.Transmuter, HeroRarity.SSR,
                1120, 195, 72, 120,
                new Color(0.92f, 0.25f, 0.48f), new Color(0.95f, 0.92f, 0.98f), 1.06f,
                MakeSkill("hiso_basic", "Lá Bài Sắc", "Phóng lá bài bọc Niệm với độ chính xác tuyệt đối.", SkillKind.Basic, TargetType.SingleEnemy, 0, 25, 0, 1.05f, color: new Color(0.95f, 0.35f, 0.65f)),
                MakeSkill("hiso_nen", "Bungee Gum", "Kéo dính và quất mạnh, tăng ATK bản thân trong 2 lượt.", SkillKind.NenSkill, TargetType.SingleEnemy, 30, 0, 2, 1.60f, atkBuff: 0.28f, color: new Color(1.0f, 0.42f, 0.78f)),
                MakeSkill("hiso_ult", "Texture Surprise", "Vũ điệu ảo thuật tấn công toàn bộ kẻ địch bằng bài Niệm.", SkillKind.Ultimate, TargetType.AllEnemies, 100, 0, 0, 2.15f, color: new Color(0.92f, 0.22f, 0.58f))
            ));

            list.Add(MakeHero(
                "chrollo", "Chrollo Lucilfer", "Đoàn Trưởng", NenType.Specialist, HeroRarity.SSR,
                1160, 188, 80, 118,
                new Color(0.22f, 0.18f, 0.32f), new Color(0.88f, 0.22f, 0.45f), 1.04f,
                MakeSkill("chro_basic", "Ấn Ký Bóng Tối", "Tấn công chuẩn xác bằng năng lực Đặc Chất.", SkillKind.Basic, TargetType.SingleEnemy, 0, 25, 0, 1.0f, color: new Color(0.85f, 0.32f, 0.68f)),
                MakeSkill("chro_nen", "Cường Hóa Đồng Minh", "Phát động chiến thuật tăng mạnh ATK cho cả đội.", SkillKind.NenSkill, TargetType.AllAllies, 35, 0, 3, 0f, atkBuff: 0.30f, shieldRatio: 0.12f, color: new Color(0.95f, 0.35f, 0.55f)),
                MakeSkill("chro_ult", "Bandit's Secret", "Triệu hồi bí thuật từ sách Niệm, quét sạch toàn sân!", SkillKind.Ultimate, TargetType.AllEnemies, 100, 0, 0, 2.25f, isTrueDamage: true, color: new Color(0.98f, 0.22f, 0.48f))
            ));

            // === SR ===
            list.Add(MakeHero(
                "leorio", "Leorio Paradinight", "Bác Sĩ Chiến Trường", NenType.Emitter, HeroRarity.SR,
                1120, 140, 74, 98,
                new Color(0.20f, 0.25f, 0.38f), new Color(0.95f, 0.80f, 0.22f), 1.08f,
                MakeSkill("leo_basic", "Đấm Niệm Xa", "Phóng cú đấm xuyên không gian trúng kẻ địch.", SkillKind.Basic, TargetType.SingleEnemy, 0, 25, 0, 0.95f, color: new Color(0.98f, 0.84f, 0.28f)),
                MakeSkill("leo_nen", "Sơ Cứu Khẩn Cấp", "Hồi phục lượng máu lớn cho đồng minh yếu nhất.", SkillKind.NenSkill, TargetType.SingleAlly, 25, 0, 2, 0f, healMult: 1.75f, color: new Color(0.35f, 0.95f, 0.55f)),
                MakeSkill("leo_ult", "Remote Punch", "Đấm Niệm xuyên mặt đất gây sát thương toàn đội địch.", SkillKind.Ultimate, TargetType.AllEnemies, 90, 0, 0, 1.75f, stunChance: 20, color: new Color(1.0f, 0.78f, 0.20f))
            ));

            list.Add(MakeHero(
                "bisky", "Biscuit Krueger", "Sư Phụ Niệm", NenType.Transmuter, HeroRarity.SR,
                1220, 162, 85, 104,
                new Color(0.96f, 0.52f, 0.72f), new Color(0.98f, 0.85f, 0.42f), 0.94f,
                MakeSkill("bis_basic", "Quyền Sư Phụ", "Cú đấm gọn gàng nhưng đầy nội lực.", SkillKind.Basic, TargetType.SingleEnemy, 0, 25, 0, 1.0f, color: new Color(0.98f, 0.65f, 0.80f)),
                MakeSkill("bis_nen", "Cookie Trị Liệu", "Xoa bóp bằng Niệm hồi máu và tăng công toàn đội.", SkillKind.NenSkill, TargetType.AllAllies, 35, 0, 3, 0f, healMult: 0.75f, atkBuff: 0.20f, color: new Color(1.0f, 0.75f, 0.85f)),
                MakeSkill("bis_ult", "Chân Thân Thiết Quyền", "Giáng cú đấm áp đảo phá vỡ phòng thủ đối phương.", SkillKind.Ultimate, TargetType.SingleEnemy, 95, 0, 0, 2.55f, stunChance: 40, color: new Color(0.98f, 0.42f, 0.65f))
            ));

            // === R ===
            list.Add(MakeHero(
                "wing", "Wing", "Phó Sư Phụ Shingen", NenType.Enhancer, HeroRarity.R,
                980, 128, 70, 96,
                new Color(0.92f, 0.92f, 0.95f), new Color(0.32f, 0.52f, 0.82f), 1.03f,
                MakeSkill("wing_basic", "Chưởng Ten", "Đòn tấn công căn bản ổn định.", SkillKind.Basic, TargetType.SingleEnemy, 0, 25, 0, 0.95f, color: new Color(0.95f, 0.7f, 0.3f)),
                MakeSkill("wing_nen", "Khí Thế Ren", "Bùng nổ Niệm tăng ATK và tạo khiên cho bản thân.", SkillKind.NenSkill, TargetType.Self, 25, 0, 3, 0f, shieldRatio: 0.28f, atkBuff: 0.25f, color: new Color(0.98f, 0.82f, 0.35f)),
                MakeSkill("wing_ult", "Nhất Chưởng Phá Vách", "Cường hóa toàn lực vào lòng bàn tay.", SkillKind.Ultimate, TargetType.SingleEnemy, 85, 0, 0, 2.10f, color: new Color(0.95f, 0.48f, 0.2f))
            ));

            list.Add(MakeHero(
                "zushi", "Zushi", "Võ Sinh Nhỏ", NenType.Manipulator, HeroRarity.R,
                940, 118, 72, 92,
                new Color(0.95f, 0.95f, 0.90f), new Color(0.65f, 0.42f, 0.92f), 0.88f,
                MakeSkill("zushi_basic", "Quyền Shingen", "Đòn võ thuật chính tông.", SkillKind.Basic, TargetType.SingleEnemy, 0, 25, 0, 0.90f, color: new Color(0.75f, 0.48f, 0.98f)),
                MakeSkill("zushi_nen", "Phòng Ngự Gyo", "Tạo khiên Niệm bảo vệ toàn đội.", SkillKind.NenSkill, TargetType.AllAllies, 30, 0, 3, 0f, shieldRatio: 0.20f, color: new Color(0.78f, 0.55f, 1.0f)),
                MakeSkill("zushi_ult", "Liên Hoàn Chưởng", "Tung loạt đòn dồn dập vào một mục tiêu.", SkillKind.Ultimate, TargetType.SingleEnemy, 85, 0, 0, 1.95f, stunChance: 25, color: new Color(0.65f, 0.32f, 0.95f))
            ));

            list.Add(MakeHero(
                "melody", "Melody", "Nhạc Sĩ Thính Giác", NenType.Emitter, HeroRarity.R,
                960, 112, 65, 102,
                new Color(0.92f, 0.78f, 0.45f), new Color(0.45f, 0.85f, 0.82f), 0.92f,
                MakeSkill("mel_basic", "Âm Ba", "Sóng âm nhẹ tác động vào kẻ địch.", SkillKind.Basic, TargetType.SingleEnemy, 0, 25, 0, 0.85f, color: new Color(0.45f, 0.9f, 0.88f)),
                MakeSkill("mel_nen", "Khúc Sáo Dịu Êm", "Xoa dịu vết thương cho cả đội.", SkillKind.NenSkill, TargetType.AllAllies, 25, 0, 2, 0f, healMult: 0.90f, color: new Color(0.35f, 0.95f, 0.75f)),
                MakeSkill("mel_ult", "Cộng Hưởng Thanh Âm", "Hồi phục toàn đội & khuếch đại sức mạnh tấn công.", SkillKind.Ultimate, TargetType.AllAllies, 85, 0, 0, 0f, healMult: 1.25f, atkBuff: 0.25f, color: new Color(0.55f, 1.0f, 0.88f))
            ));

            return list;
        }

        public static List<StageData> CreateDefaultStages(List<HeroData> heroCatalog)
        {
            HeroData Find(string id)
            {
                return heroCatalog.Find(h => h.heroId == id) ?? heroCatalog[0];
            }

            var stages = new List<StageData>();

            stages.Add(MakeStage(
                "stage_1", "Kỳ Thi Thợ Săn", "1. Đường Hầm Vòng 1",
                "Thử thách sức bền đầu tiên cùng đội tân binh.", 1800, 400, 160,
                new Color(0.18f, 0.22f, 0.28f), new Color(0.38f, 0.45f, 0.56f),
                new EnemySpawnEntry { enemyHero = Find("zushi"), level = 2, stars = 1, statMultiplier = 0.75f },
                new EnemySpawnEntry { enemyHero = Find("wing"), level = 2, stars = 1, statMultiplier = 0.80f }
            ));

            stages.Add(MakeStage(
                "stage_2", "Kỳ Thi Thợ Săn", "2. Đảo Zevil",
                "Cuộc săn bảng số giữa rừng rậm Đảo Zevil.", 2600, 600, 240,
                new Color(0.14f, 0.26f, 0.18f), new Color(0.32f, 0.48f, 0.36f),
                new EnemySpawnEntry { enemyHero = Find("leorio"), level = 4, stars = 1, statMultiplier = 0.88f },
                new EnemySpawnEntry { enemyHero = Find("zushi"), level = 4, stars = 1, statMultiplier = 0.85f },
                new EnemySpawnEntry { enemyHero = Find("melody"), level = 4, stars = 1, statMultiplier = 0.85f }
            ));

            stages.Add(MakeStage(
                "stage_3", "Đấu Trường Trên Không", "3. Sàn Đấu Tầng 200",
                "Đối mặt với những chiến binh đã thức tỉnh Niệm.", 3800, 900, 320,
                new Color(0.22f, 0.20f, 0.28f), new Color(0.45f, 0.42f, 0.58f),
                new EnemySpawnEntry { enemyHero = Find("wing"), level = 7, stars = 2, statMultiplier = 0.95f },
                new EnemySpawnEntry { enemyHero = Find("hisoka"), level = 7, stars = 2, statMultiplier = 0.95f },
                new EnemySpawnEntry { enemyHero = Find("zushi"), level = 6, stars = 2, statMultiplier = 0.90f }
            ));

            stages.Add(MakeStage(
                "stage_4", "Thành Phố Yorknew", "4. Bóng Tối Băng Nhện",
                "Cuộc chạm trán nảy lửa giữa ánh đèn Yorknew.", 5200, 1200, 480,
                new Color(0.18f, 0.14f, 0.20f), new Color(0.50f, 0.32f, 0.45f),
                new EnemySpawnEntry { enemyHero = Find("hisoka"), level = 10, stars = 2, statMultiplier = 1.05f },
                new EnemySpawnEntry { enemyHero = Find("chrollo"), level = 10, stars = 2, statMultiplier = 1.05f },
                new EnemySpawnEntry { enemyHero = Find("kurapika"), level = 9, stars = 2, statMultiplier = 0.95f }
            ));

            stages.Add(MakeStage(
                "stage_5", "Đảo Tham Lam", "5. Đỉnh Cao Niệm Lực",
                "Trận chiến Boss tổng hợp dành cho Thợ Săn tinh nhuệ.", 7000, 2000, 800,
                new Color(0.26f, 0.20f, 0.12f), new Color(0.56f, 0.45f, 0.28f),
                new EnemySpawnEntry { enemyHero = Find("gon"), level = 13, stars = 3, statMultiplier = 1.15f },
                new EnemySpawnEntry { enemyHero = Find("killua"), level = 13, stars = 3, statMultiplier = 1.15f },
                new EnemySpawnEntry { enemyHero = Find("bisky"), level = 12, stars = 3, statMultiplier = 1.10f },
                new EnemySpawnEntry { enemyHero = Find("chrollo"), level = 13, stars = 3, statMultiplier = 1.10f }
            ));

            return stages;
        }

        private static HeroData MakeHero(
            string id, string name, string title, NenType nenType, HeroRarity rarity,
            int hp, int atk, int def, int spd,
            Color primary, Color secondary, float scale,
            params SkillData[] skills)
        {
            var hero = ScriptableObject.CreateInstance<HeroData>();
            hero.name = $"Hero_{id}";
            hero.heroId = id;
            hero.displayName = name;
            hero.title = title;
            hero.nenType = nenType;
            hero.rarity = rarity;
            hero.baseMaxHp = hp;
            hero.baseAtk = atk;
            hero.baseDef = def;
            hero.baseSpeed = spd;
            hero.primaryColor = primary;
            hero.secondaryColor = secondary;
            hero.modelScale = scale;
            hero.skills = new List<SkillData>(skills);
            return hero;
        }

        private static SkillData MakeSkill(
            string id, string name, string desc, SkillKind kind, TargetType target,
            int auraCost, int auraGain, int cd, float power,
            float healMult = 0f, float shieldRatio = 0f, float atkBuff = 0f,
            int stunChance = 0, bool isTrueDamage = false, Color? color = null)
        {
            var skill = ScriptableObject.CreateInstance<SkillData>();
            skill.name = $"Skill_{id}";
            skill.skillId = id;
            skill.displayName = name;
            skill.description = desc;
            skill.kind = kind;
            skill.targetType = target;
            skill.auraCost = auraCost;
            skill.auraGain = auraGain;
            skill.cooldownTurns = cd;
            skill.powerMultiplier = power;
            skill.healMultiplier = healMult;
            skill.shieldRatio = shieldRatio;
            skill.atkBuffPercent = atkBuff;
            skill.stunChancePercent = stunChance;
            skill.isTrueDamage = isTrueDamage;
            skill.effectColor = color ?? Color.cyan;
            return skill;
        }

        private static StageData MakeStage(
            string id, string arc, string name, string desc,
            int power, int jenny, int crystals,
            Color floorColor, Color ambientColor,
            params EnemySpawnEntry[] entries)
        {
            var stage = ScriptableObject.CreateInstance<StageData>();
            stage.name = $"Stage_{id}";
            stage.stageId = id;
            stage.arcName = arc;
            stage.stageName = name;
            stage.description = desc;
            stage.recommendedPower = power;
            stage.rewardJenny = jenny;
            stage.rewardNenCrystals = crystals;
            stage.floorColor = floorColor;
            stage.ambientColor = ambientColor;
            stage.enemies = new List<EnemySpawnEntry>(entries);
            return stage;
        }
    }
}
