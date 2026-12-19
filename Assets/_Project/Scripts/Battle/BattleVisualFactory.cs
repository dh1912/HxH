using UnityEngine;
using HunterNenRPG.Core;
using HunterNenRPG.Data;

namespace HunterNenRPG.Battle
{
    /// <summary>
    /// Sinh nhân vật 3D stylized trong đấu trường.
    /// Nếu HeroData.modelPrefab được gán (FBX/VRM), sẽ dùng prefab đó; nếu chưa có sẽ dựng avatar 3D đại diện có vòng Niệm.
    /// </summary>
    public static class BattleVisualFactory
    {
        public static BattleUnit SpawnBattleUnit(
            HeroData data, bool isPlayerTeam, int level, int stars, float statMultiplier,
            Vector3 position, Quaternion rotation, Transform parent)
        {
            var root = new GameObject($"Unit_{(isPlayerTeam ? "Ally" : "Enemy")}_{data.heroId}");
            root.transform.SetParent(parent, false);
            var unit = root.AddComponent<BattleUnit>();

            Color nenColor = NenTypeChart.GetNenColor(data.nenType);

            if (data.modelPrefab != null)
            {
                var customModel = Object.Instantiate(data.modelPrefab, root.transform);
                customModel.transform.localPosition = Vector3.zero;
                customModel.transform.localRotation = Quaternion.identity;
                unit.BodyRenderers.AddRange(customModel.GetComponentsInChildren<Renderer>());
            }
            else
            {
                BuildStylizedHunter(root.transform, data, nenColor, unit);
            }

            // Vòng Niệm dưới chân
            var auraDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            auraDisc.name = "NenAuraRing";
            auraDisc.transform.SetParent(root.transform, false);
            auraDisc.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            auraDisc.transform.localScale = new Vector3(1.18f, 0.025f, 1.18f);
            Object.Destroy(auraDisc.GetComponent<Collider>());
            auraDisc.GetComponent<Renderer>().material = ProceduralVisualUtility.CreateSafeLitMaterial(nenColor, true, 1.4f, 0.7f);
            unit.AuraRing = auraDisc.transform;

            // Vòng chọn mục tiêu
            var selDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            selDisc.name = "SelectionRing";
            selDisc.transform.SetParent(root.transform, false);
            selDisc.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            selDisc.transform.localScale = new Vector3(1.52f, 0.02f, 1.52f);
            Object.Destroy(selDisc.GetComponent<Collider>());
            selDisc.GetComponent<Renderer>().material = ProceduralVisualUtility.CreateSafeUnlitMaterial(
                isPlayerTeam ? new Color(0.25f, 1f, 0.55f) : new Color(1f, 0.3f, 0.25f));
            selDisc.SetActive(false);
            unit.SelectionRing = selDisc.transform;

            root.transform.localScale = Vector3.one * data.modelScale;
            unit.Initialize(data, isPlayerTeam, level, stars, statMultiplier, position, rotation);
            return unit;
        }

        private static void BuildStylizedHunter(Transform parent, HeroData data, Color nenColor, BattleUnit unit)
        {
            var bodyMat = ProceduralVisualUtility.CreateSafeLitMaterial(data.primaryColor, false, 0f, 0.45f);
            var accentMat = ProceduralVisualUtility.CreateSafeLitMaterial(data.secondaryColor, false, 0f, 0.55f);
            var skinMat = ProceduralVisualUtility.CreateSafeLitMaterial(new Color(0.96f, 0.82f, 0.72f), false, 0f, 0.35f);
            var orbMat = ProceduralVisualUtility.CreateSafeLitMaterial(nenColor, true, 2.2f, 0.8f);

            // Thân người (capsule)
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(parent, false);
            body.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            body.transform.localScale = new Vector3(0.68f, 0.72f, 0.52f);
            body.GetComponent<Renderer>().material = bodyMat;
            unit.BodyRenderers.Add(body.GetComponent<Renderer>());

            // Áo choàng / vai nhấn màu phụ
            var chest = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chest.name = "OutfitAccent";
            chest.transform.SetParent(parent, false);
            chest.transform.localPosition = new Vector3(0f, 1.02f, 0.14f);
            chest.transform.localScale = new Vector3(0.62f, 0.42f, 0.38f);
            Object.Destroy(chest.GetComponent<Collider>());
            chest.GetComponent<Renderer>().material = accentMat;
            unit.BodyRenderers.Add(chest.GetComponent<Renderer>());

            // Đầu
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(parent, false);
            head.transform.localPosition = new Vector3(0f, 1.72f, 0f);
            head.transform.localScale = new Vector3(0.56f, 0.56f, 0.56f);
            Object.Destroy(head.GetComponent<Collider>());
            head.GetComponent<Renderer>().material = skinMat;
            unit.BodyRenderers.Add(head.GetComponent<Renderer>());

            // Mái tóc / mũ anime stylized
            var hair = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hair.name = "Hair";
            hair.transform.SetParent(parent, false);
            hair.transform.localPosition = new Vector3(0f, 1.88f, -0.05f);
            hair.transform.localScale = new Vector3(0.64f, 0.45f, 0.62f);
            Object.Destroy(hair.GetComponent<Collider>());
            hair.GetComponent<Renderer>().material = bodyMat;
            unit.BodyRenderers.Add(hair.GetComponent<Renderer>());

            // Kính / mắt phát sáng phía trước để nhìn rõ hướng quay mặt
            var visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visor.name = "Eyes";
            visor.transform.SetParent(parent, false);
            visor.transform.localPosition = new Vector3(0f, 1.71f, 0.24f);
            visor.transform.localScale = new Vector3(0.32f, 0.08f, 0.08f);
            Object.Destroy(visor.GetComponent<Collider>());
            visor.GetComponent<Renderer>().material = ProceduralVisualUtility.CreateSafeLitMaterial(nenColor, true, 1.6f, 0.8f);

            // Quả cầu Niệm bay quanh nhân vật
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "NenOrb";
            orb.transform.SetParent(parent, false);
            orb.transform.localPosition = new Vector3(0.6f, 1.35f, 0.2f);
            orb.transform.localScale = Vector3.one * 0.22f;
            Object.Destroy(orb.GetComponent<Collider>());
            orb.GetComponent<Renderer>().material = orbMat;
            unit.OrbitalOrb = orb.transform;
        }
    }
}
