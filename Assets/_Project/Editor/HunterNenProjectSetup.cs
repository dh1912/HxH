#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HunterNenRPG.Data;
using HunterNenRPG.UI;

namespace HunterNenRPG.Editor
{
    public static class HunterNenProjectSetup
    {
        private const string DataRoot = "Assets/_Project/Data";
        private const string ScenePath = "Assets/_Project/Scenes/MainGame.unity";

        [MenuItem("HunterNenRPG/1. Tạo Dữ Liệu ScriptableObject + Scene Mẫu")]
        public static void CreateDemoAssetsAndScene()
        {
            EnsureFolder("Assets/_Project");
            EnsureFolder("Assets/_Project/Scenes");
            EnsureFolder(DataRoot);
            EnsureFolder($"{DataRoot}/Skills");
            EnsureFolder($"{DataRoot}/Heroes");
            EnsureFolder($"{DataRoot}/Stages");

            // Sinh dữ liệu mẫu thành file .asset để dễ chỉnh sửa trên Inspector & gắn model 3D FBX/VRM
            List<HeroData> heroes = StarterRosterFactory.CreateDefaultHeroes();
            List<HeroData> savedHeroes = new List<HeroData>();

            foreach (var hero in heroes)
            {
                var savedSkills = new List<SkillData>();
                foreach (var skill in hero.skills)
                {
                    string skillPath = $"{DataRoot}/Skills/{skill.name}.asset";
                    AssetDatabase.CreateAsset(skill, skillPath);
                    savedSkills.Add(AssetDatabase.LoadAssetAtPath<SkillData>(skillPath));
                }

                hero.skills = savedSkills;
                string heroPath = $"{DataRoot}/Heroes/{hero.name}.asset";
                AssetDatabase.CreateAsset(hero, heroPath);
                savedHeroes.Add(AssetDatabase.LoadAssetAtPath<HeroData>(heroPath));
            }

            List<StageData> stages = StarterRosterFactory.CreateDefaultStages(savedHeroes);
            List<StageData> savedStages = new List<StageData>();
            foreach (var stage in stages)
            {
                string stagePath = $"{DataRoot}/Stages/{stage.name}.asset";
                AssetDatabase.CreateAsset(stage, stagePath);
                savedStages.Add(AssetDatabase.LoadAssetAtPath<StageData>(stagePath));
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Tạo Scene chính
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var bootstrapGo = new GameObject("GameBootstrap");
            var bootstrap = bootstrapGo.AddComponent<GameBootstrap>();
            bootstrap.customHeroCatalog = savedHeroes;
            bootstrap.customStageCatalog = savedStages;

            EditorSceneManager.SaveScene(scene, ScenePath);

            // Thêm vào Build Settings
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            Debug.Log("[HunterNenRPG] Đã tạo xong ScriptableObject assets và Scene MainGame.unity! Nhấn Play để chơi thử ngay.");
        }

        [MenuItem("HunterNenRPG/2. Cấu Hình Android Build (APK)")]
        public static void ConfigureAndroidBuild()
        {
            PlayerSettings.companyName = "FanStudio";
            PlayerSettings.productName = "HunterNenRPG";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.fanstudio.hunternenrpg");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            // Tối ưu ARM64 cho điện thoại hiện đại (Google Play yêu cầu ARM64)
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            Debug.Log("[HunterNenRPG] Đã cấu hình Android: Landscape, API 24+, IL2CPP ARM64. Mở File -> Build Settings -> Android -> Switch Platform -> Build để xuất APK!");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string folderName = Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
#endif
