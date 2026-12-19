using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using HunterNenRPG.Data;

namespace HunterNenRPG.Core
{
    [Serializable]
    public class OwnedHeroState
    {
        public string heroId;
        public int level = 1;
        public int stars = 1;
        public int shards = 0;

        public int ShardsNeededForNextStar => stars * 10;
        public int JennyCostForLevelUp => 100 + (level - 1) * 65;
    }

    [Serializable]
    public class PlayerSaveData
    {
        public int jenny = 3000;
        public int nenCrystals = 3200; // Đủ quay 20 lượt đầu tiên để thử Gacha ngay
        public int pityCounter = 0;
        public int highestClearedStageIndex = -1;
        public List<OwnedHeroState> ownedHeroes = new List<OwnedHeroState>();
        public List<string> selectedSquadIds = new List<string>();
    }

    /// <summary>
    /// Quản lý dữ liệu toàn cục: danh mục tướng, đội hình, tiền tệ, lưu file JSON trên Android/Editor.
    /// </summary>
    public class GameManager
    {
        public const int MaxSquadSize = 4;
        public const int MaxHeroLevel = 60;
        public const int MaxHeroStars = 6;

        public List<HeroData> HeroCatalog { get; private set; }
        public List<StageData> StageCatalog { get; private set; }
        public PlayerSaveData SaveData { get; private set; }
        public StageData ActiveStage { get; set; }

        public event Action OnDataChanged;

        private readonly string _savePath;

        public GameManager(List<HeroData> customHeroes = null, List<StageData> customStages = null)
        {
            _savePath = Path.Combine(Application.persistentDataPath, "hunter_nen_save.json");

            HeroCatalog = (customHeroes != null && customHeroes.Count > 0)
                ? customHeroes
                : StarterRosterFactory.CreateDefaultHeroes();

            StageCatalog = (customStages != null && customStages.Count > 0)
                ? customStages
                : StarterRosterFactory.CreateDefaultStages(HeroCatalog);

            LoadOrInitializeSave();
            ActiveStage = StageCatalog.Count > 0 ? StageCatalog[0] : null;
        }

        private void LoadOrInitializeSave()
        {
            if (File.Exists(_savePath))
            {
                try
                {
                    string json = File.ReadAllText(_savePath);
                    SaveData = JsonUtility.FromJson<PlayerSaveData>(json);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[GameManager] Không đọc được save cũ, tạo mới: {e.Message}");
                }
            }

            if (SaveData == null || SaveData.ownedHeroes == null || SaveData.ownedHeroes.Count == 0)
            {
                SaveData = new PlayerSaveData();
                // Đội hình khởi đầu gồm Gon, Leorio, Wing để người chơi vào trận ngay
                GrantHeroOrShards("gon", out _);
                GrantHeroOrShards("leorio", out _);
                GrantHeroOrShards("wing", out _);

                SaveData.selectedSquadIds = new List<string> { "gon", "leorio", "wing" };
                Save();
            }
        }

        public void Save()
        {
            try
            {
                string json = JsonUtility.ToJson(SaveData, true);
                File.WriteAllText(_savePath, json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[GameManager] Lưu thất bại: {e.Message}");
            }
        }

        public HeroData GetHeroData(string heroId)
        {
            return HeroCatalog.Find(h => h.heroId == heroId);
        }

        public OwnedHeroState GetOwnedHero(string heroId)
        {
            return SaveData.ownedHeroes.Find(h => h.heroId == heroId);
        }

        public bool GrantHeroOrShards(string heroId, out int shardsGained)
        {
            var data = GetHeroData(heroId);
            var existing = GetOwnedHero(heroId);
            if (existing == null)
            {
                SaveData.ownedHeroes.Add(new OwnedHeroState
                {
                    heroId = heroId,
                    level = 1,
                    stars = 1,
                    shards = 0
                });
                shardsGained = 0;

                if (SaveData.selectedSquadIds.Count < MaxSquadSize && !SaveData.selectedSquadIds.Contains(heroId))
                {
                    SaveData.selectedSquadIds.Add(heroId);
                }
                Save();
                OnDataChanged?.Invoke();
                return true; // Mới sở hữu
            }

            shardsGained = data != null && data.rarity == HeroRarity.SSR ? 10 :
                           data != null && data.rarity == HeroRarity.SR ? 8 : 5;
            existing.shards += shardsGained;
            Save();
            OnDataChanged?.Invoke();
            return false; // Trùng lặp -> đổi thành Mảnh Niệm
        }

        public bool TryLevelUpHero(string heroId)
        {
            var state = GetOwnedHero(heroId);
            if (state == null || state.level >= MaxHeroLevel) return false;

            int cost = state.JennyCostForLevelUp;
            if (SaveData.jenny < cost) return false;

            SaveData.jenny -= cost;
            state.level++;
            Save();
            OnDataChanged?.Invoke();
            return true;
        }

        public bool TryStarUpHero(string heroId)
        {
            var state = GetOwnedHero(heroId);
            if (state == null || state.stars >= MaxHeroStars) return false;

            int needed = state.ShardsNeededForNextStar;
            if (state.shards < needed) return false;

            state.shards -= needed;
            state.stars++;
            Save();
            OnDataChanged?.Invoke();
            return true;
        }

        public bool ToggleSquadMember(string heroId)
        {
            if (GetOwnedHero(heroId) == null) return false;

            if (SaveData.selectedSquadIds.Contains(heroId))
            {
                if (SaveData.selectedSquadIds.Count <= 1) return false; // Giữ tối thiểu 1 tướng
                SaveData.selectedSquadIds.Remove(heroId);
            }
            else
            {
                if (SaveData.selectedSquadIds.Count >= MaxSquadSize) return false;
                SaveData.selectedSquadIds.Add(heroId);
            }

            Save();
            OnDataChanged?.Invoke();
            return true;
        }

        public int CalculateHeroPower(HeroData data, OwnedHeroState state)
        {
            if (data == null || state == null) return 0;
            int hp = data.GetScaledHp(state.level, state.stars);
            int atk = data.GetScaledAtk(state.level, state.stars);
            int def = data.GetScaledDef(state.level, state.stars);
            int spd = data.GetScaledSpeed(state.stars);
            return Mathf.RoundToInt(hp * 0.45f + atk * 2.8f + def * 1.8f + spd * 2.2f);
        }

        public int CalculateSquadPower()
        {
            int total = 0;
            foreach (string id in SaveData.selectedSquadIds)
            {
                total += CalculateHeroPower(GetHeroData(id), GetOwnedHero(id));
            }
            return total;
        }

        public void CompleteStage(StageData stage)
        {
            if (stage == null) return;
            SaveData.jenny += stage.rewardJenny;
            SaveData.nenCrystals += stage.rewardNenCrystals;

            int idx = StageCatalog.IndexOf(stage);
            if (idx > SaveData.highestClearedStageIndex)
            {
                SaveData.highestClearedStageIndex = idx;
            }

            Save();
            OnDataChanged?.Invoke();
        }

        public void NotifyChanged()
        {
            OnDataChanged?.Invoke();
        }
    }
}
