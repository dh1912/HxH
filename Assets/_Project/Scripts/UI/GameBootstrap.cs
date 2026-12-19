using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using HunterNenRPG.Battle;
using HunterNenRPG.Core;
using HunterNenRPG.Data;
using HunterNenRPG.Gacha;

namespace HunterNenRPG.UI
{
    /// <summary>
    /// Điểm khởi chạy duy nhất (Single Entry Point).
    /// Gắn script này lên một GameObject trống trong Scene rồi nhấn Play là chơi được ngay cả trên Editor lẫn Android.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Optional ScriptableObject Data (để trống sẽ tự dùng dữ liệu mẫu)")]
        public List<HeroData> customHeroCatalog = new List<HeroData>();
        public List<StageData> customStageCatalog = new List<StageData>();
        public GachaBannerConfig bannerConfig = new GachaBannerConfig();

        private GameManager _gm;
        private GachaSystem _gacha;
        private BattleCameraController _camController;
        private TurnBasedBattleManager _battle;

        private Transform _arenaFloor;
        private Transform _arenaUnitsRoot;
        private Transform _lobbyShowcaseRoot;
        private Light _mainLight;

        private Canvas _canvas;
        private RectTransform _topBar;
        private RectTransform _contentRoot;
        private RectTransform _floatingTextLayer;
        private Text _currencyText;
        private Text _headerTitleText;

        private GameScreen _currentScreen = GameScreen.Lobby;
        private List<GachaPullResult> _lastPullResults;
        private string _selectedRosterHeroId;
        private string _lastGachaNotice = "";
        private string _battleBannerMessage = "";

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.LandscapeLeft;

            _gm = new GameManager(customHeroCatalog, customStageCatalog);
            _gacha = new GachaSystem(_gm, bannerConfig);
            _selectedRosterHeroId = _gm.SaveData.ownedHeroes.FirstOrDefault()?.heroId ?? "gon";

            Setup3DWorld();
            SetupBattleManager();
            SetupEventSystemAndCanvas();

            _gm.OnDataChanged += UpdateTopBar;
            SwitchScreen(GameScreen.Lobby);
        }

        private void OnDestroy()
        {
            if (_gm != null) _gm.OnDataChanged -= UpdateTopBar;
            if (_battle != null)
            {
                _battle.OnBattleUpdated -= RefreshBattleHUD;
                _battle.OnFloatingText -= SpawnFloatingText;
                _battle.OnBattleEnded -= HandleBattleEnded;
            }
        }

        private void Update()
        {
            // Hỗ trợ chạm/click trực tiếp vào kẻ địch 3D để đổi mục tiêu
            if (_currentScreen == GameScreen.Battle && Input.GetMouseButtonDown(0))
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                    return;

                var cam = Camera.main;
                if (cam == null) return;
                Ray ray = cam.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out RaycastHit hit, 50f))
                {
                    var unit = hit.collider.GetComponentInParent<BattleUnit>();
                    if (unit != null && !unit.IsPlayerTeam && unit.IsAlive)
                    {
                        _battle.SelectEnemy(unit);
                    }
                }
            }
        }

        // ==================== 3D WORLD SETUP ====================
        private void Setup3DWorld()
        {
            // Camera
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                camGo.tag = "MainCamera";
                cam = camGo.GetComponent<Camera>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.11f, 0.16f);
            cam.fieldOfView = 44f;

            _camController = cam.GetComponent<BattleCameraController>();
            if (_camController == null) _camController = cam.gameObject.AddComponent<BattleCameraController>();

            // Lighting
            _mainLight = FindObjectOfType<Light>();
            if (_mainLight == null)
            {
                var lightGo = new GameObject("Directional Light", typeof(Light));
                _mainLight = lightGo.GetComponent<Light>();
                _mainLight.type = LightType.Directional;
            }
            _mainLight.intensity = 1.25f;
            _mainLight.color = new Color(1f, 0.96f, 0.90f);
            _mainLight.transform.rotation = Quaternion.Euler(46f, -32f, 0f);

            // Arena Floor (lưới công nghệ + viền tròn Đấu Trường Trên Không)
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floor.name = "ArenaFloor";
            floor.transform.position = new Vector3(0f, -0.25f, 0f);
            floor.transform.localScale = new Vector3(22f, 0.25f, 15f);
            _arenaFloor = floor.transform;
            ApplyArenaTheme(new Color(0.16f, 0.20f, 0.26f), new Color(0.32f, 0.42f, 0.54f));

            // Vòng sáng trung tâm sàn đấu
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "ArenaCenterRing";
            ring.transform.position = new Vector3(0f, 0.01f, 0f);
            ring.transform.localScale = new Vector3(5.2f, 0.01f, 5.2f);
            Destroy(ring.GetComponent<Collider>());
            ring.GetComponent<Renderer>().material = ProceduralVisualUtility.CreateSafeLitMaterial(new Color(0.28f, 0.65f, 0.95f), true, 0.65f);

            // Roots
            _arenaUnitsRoot = new GameObject("ArenaUnits").transform;
            _lobbyShowcaseRoot = new GameObject("LobbyShowcase").transform;

            // Background Pillars tạo chiều sâu 3D
            for (int i = -3; i <= 3; i++)
            {
                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pillar.name = $"Pillar_{i}";
                pillar.transform.position = new Vector3(i * 4.2f, 3.0f, 9.5f);
                pillar.transform.localScale = new Vector3(1.1f, 6.4f, 1.1f);
                Destroy(pillar.GetComponent<Collider>());
                pillar.GetComponent<Renderer>().material = ProceduralVisualUtility.CreateSafeLitMaterial(new Color(0.15f, 0.19f, 0.27f));
            }
        }

        private void ApplyArenaTheme(Color floorColor, Color ambientColor)
        {
            if (_arenaFloor != null)
            {
                var mat = ProceduralVisualUtility.CreateSafeLitMaterial(Color.white, false, 0f, 0.35f);
                var tex = ProceduralVisualUtility.CreateArenaGridTexture(floorColor, floorColor * 1.55f);
                tex.wrapMode = TextureWrapMode.Repeat;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                _arenaFloor.GetComponent<Renderer>().material = mat;
            }
            RenderSettings.ambientLight = ambientColor;
        }

        private void SetupBattleManager()
        {
            var go = new GameObject("BattleManager");
            _battle = go.AddComponent<TurnBasedBattleManager>();
            _battle.Setup(_gm, _camController, _arenaUnitsRoot);
            _battle.OnBattleUpdated += RefreshBattleHUD;
            _battle.OnFloatingText += SpawnFloatingText;
            _battle.OnBattleEnded += HandleBattleEnded;
        }

        private void SetupEventSystemAndCanvas()
        {
            if (FindObjectOfType<EventSystem>() == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }

            var canvasGo = new GameObject("MainCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;

            // Top bar
            _topBar = UIBuilder.CreatePanel(_canvas.transform, "TopBar", new Color(0.06f, 0.08f, 0.13f, 0.88f),
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -64), new Vector2(0, 0));

            _headerTitleText = UIBuilder.CreateText(_topBar, "Title", "HUNTER x NEN RPG", 24, TextAnchor.MiddleLeft,
                new Color(1f, 0.84f, 0.30f), new Vector2(0, 0), new Vector2(0.45f, 1), new Vector2(20, 0), new Vector2(0, 0), FontStyle.Bold);

            _currencyText = UIBuilder.CreateText(_topBar, "Currency", "", 19, TextAnchor.MiddleRight,
                Color.white, new Vector2(0.45f, 0), new Vector2(1, 1), new Vector2(0, 0), new Vector2(-20, 0), FontStyle.Bold);

            // Content area
            var contentGo = new GameObject("ContentRoot", typeof(RectTransform));
            contentGo.transform.SetParent(_canvas.transform, false);
            _contentRoot = contentGo.GetComponent<RectTransform>();
            _contentRoot.anchorMin = Vector2.zero;
            _contentRoot.anchorMax = Vector2.one;
            _contentRoot.offsetMin = Vector2.zero;
            _contentRoot.offsetMax = new Vector2(0, -64);

            // Layer hiển thị sát thương bay
            var fxGo = new GameObject("FloatingTextLayer", typeof(RectTransform));
            fxGo.transform.SetParent(_canvas.transform, false);
            _floatingTextLayer = fxGo.GetComponent<RectTransform>();
            _floatingTextLayer.anchorMin = Vector2.zero;
            _floatingTextLayer.anchorMax = Vector2.one;
            _floatingTextLayer.offsetMin = Vector2.zero;
            _floatingTextLayer.offsetMax = Vector2.zero;
        }

        private void UpdateTopBar()
        {
            if (_currencyText == null) return;
            _currencyText.text = $"Lực chiến: {_gm.CalculateSquadPower()}   |   Jenny: {_gm.SaveData.jenny:N0}   |   Đá Niệm: {_gm.SaveData.nenCrystals:N0}";
        }

        // ==================== SCREEN NAVIGATION ====================
        private void SwitchScreen(GameScreen screen)
        {
            _currentScreen = screen;
            _battleBannerMessage = "";
            UIBuilder.ClearChildren(_contentRoot);
            UpdateTopBar();

            bool showShowcase = (screen == GameScreen.Lobby || screen == GameScreen.Gacha || screen == GameScreen.Roster || screen == GameScreen.StageSelect);
            _lobbyShowcaseRoot.gameObject.SetActive(showShowcase);

            if (screen != GameScreen.Battle)
            {
                _battle.ClearArena();
                _camController.SetLobbyView();
                RebuildLobbyShowcase();
            }

            switch (screen)
            {
                case GameScreen.Lobby:
                    _headerTitleText.text = "HUNTER x NEN RPG (3D DEMO)";
                    BuildLobbyUI();
                    break;
                case GameScreen.Gacha:
                    _headerTitleText.text = "CHIÊU MỘ THẺ TƯỚNG (GACHA)";
                    BuildGachaUI();
                    break;
                case GameScreen.Roster:
                    _headerTitleText.text = "ĐỘI HÌNH & NÂNG CẤP THỢ SĂN";
                    BuildRosterUI();
                    break;
                case GameScreen.StageSelect:
                    _headerTitleText.text = "BẢN ĐỒ CỐT TRUYỆN";
                    BuildStageSelectUI();
                    break;
                case GameScreen.Battle:
                    _headerTitleText.text = _gm.ActiveStage != null ? _gm.ActiveStage.stageName : "CHIẾN ĐẤU";
                    if (_gm.ActiveStage != null)
                    {
                        ApplyArenaTheme(_gm.ActiveStage.floorColor, _gm.ActiveStage.ambientColor);
                        _battle.StartStage(_gm.ActiveStage);
                    }
                    BuildBattleUI();
                    break;
            }
        }

        private void RebuildLobbyShowcase()
        {
            UIBuilder.ClearChildren(_lobbyShowcaseRoot);
            var squad = _gm.SaveData.selectedSquadIds;
            for (int i = 0; i < squad.Count; i++)
            {
                var data = _gm.GetHeroData(squad[i]);
                var owned = _gm.GetOwnedHero(squad[i]);
                if (data == null || owned == null) continue;

                float x = (i - (squad.Count - 1) * 0.5f) * 2.15f;
                Vector3 pos = new Vector3(x, 0f, 0.2f);
                BattleVisualFactory.SpawnBattleUnit(data, true, owned.level, owned.stars, 1f, pos, Quaternion.Euler(0, 180f, 0), _lobbyShowcaseRoot);
            }
        }

        // ==================== LOBBY UI ====================
        private void BuildLobbyUI()
        {
            // Khung bên trái: tóm tắt đội hình hiện tại
            var leftCard = UIBuilder.CreatePanel(_contentRoot, "SquadSummary", new Color(0.06f, 0.09f, 0.14f, 0.80f),
                new Vector2(0, 0), new Vector2(0, 1), new Vector2(22, 122), new Vector2(305, -24));

            UIBuilder.CreateText(leftCard, "Head", "ĐỘI HÌNH RA TRẬN", 18, TextAnchor.UpperLeft,
                new Color(1f, 0.82f, 0.25f), new Vector2(0, 1), new Vector2(1, 1), new Vector2(16, -42), new Vector2(-16, -12), FontStyle.Bold);

            float y = -56f;
            foreach (var id in _gm.SaveData.selectedSquadIds)
            {
                var data = _gm.GetHeroData(id);
                var owned = _gm.GetOwnedHero(id);
                if (data == null || owned == null) continue;

                var row = UIBuilder.CreatePanel(leftCard, $"Member_{id}", new Color(0.12f, 0.16f, 0.24f, 0.92f),
                    new Vector2(0, 1), new Vector2(1, 1), new Vector2(14, y - 62), new Vector2(-14, y));

                Color rarityCol = NenTypeChart.GetRarityColor(data.rarity);
                UIBuilder.CreateText(row, "Info",
                    $"[{NenLocalization.GetRarityLabel(data.rarity)}] {data.displayName}\n" +
                    $"Lv.{owned.level}  {new string('★', owned.stars)}  •  {NenLocalization.GetVietnameseName(data.nenType)}",
                    15, TextAnchor.MiddleLeft, rarityCol,
                    Vector2.zero, Vector2.one, new Vector2(12, 4), new Vector2(-10, -4), FontStyle.Bold);
                y -= 70f;
            }

            // Bottom navigation bar
            var nav = UIBuilder.CreatePanel(_contentRoot, "BottomNav", new Color(0.05f, 0.08f, 0.12f, 0.90f),
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 102));

            UIBuilder.CreateButton(nav, "BtnRoster", "ĐỘI HÌNH / NÂNG CẤP", new Color(0.18f, 0.36f, 0.58f), Color.white, 19,
                new Vector2(0.03f, 0.16f), new Vector2(0.28f, 0.84f), Vector2.zero, Vector2.zero,
                () => SwitchScreen(GameScreen.Roster));

            UIBuilder.CreateButton(nav, "BtnGacha", "QUAY GACHA THẺ TƯỚNG", new Color(0.68f, 0.24f, 0.62f), Color.white, 19,
                new Vector2(0.31f, 0.16f), new Vector2(0.57f, 0.84f), Vector2.zero, Vector2.zero,
                () => SwitchScreen(GameScreen.Gacha));

            UIBuilder.CreateButton(nav, "BtnStage", "CHỌN ẢI CỐT TRUYỆN", new Color(0.18f, 0.52f, 0.42f), Color.white, 19,
                new Vector2(0.60f, 0.16f), new Vector2(0.79f, 0.84f), Vector2.zero, Vector2.zero,
                () => SwitchScreen(GameScreen.StageSelect));

            UIBuilder.CreateButton(nav, "BtnPlay", "CHIẾN ĐẤU!", new Color(0.92f, 0.42f, 0.16f), Color.white, 22,
                new Vector2(0.81f, 0.12f), new Vector2(0.97f, 0.88f), Vector2.zero, Vector2.zero,
                () => SwitchScreen(GameScreen.Battle));
        }

        // ==================== GACHA UI ====================
        private void BuildGachaUI()
        {
            var bg = UIBuilder.CreatePanel(_contentRoot, "GachaOverlay", new Color(0.05f, 0.06f, 0.12f, 0.88f),
                Vector2.zero, Vector2.one, new Vector2(20, 18), new Vector2(-20, -16));

            var rateUpHero = _gm.GetHeroData(_gacha.Banner.rateUpHeroId);
            string rateUpName = rateUpHero != null ? rateUpHero.displayName : "SSR";

            UIBuilder.CreateText(bg, "BannerTitle",
                $"{_gacha.Banner.bannerName}  •  Rate-Up SSR: {rateUpName}", 24, TextAnchor.UpperCenter,
                new Color(1f, 0.84f, 0.28f), new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -56), new Vector2(-20, -16), FontStyle.Bold);

            UIBuilder.CreateText(bg, "RatesInfo",
                $"Tỉ lệ: SSR {_gacha.Banner.baseSsrRate}%  |  SR {_gacha.Banner.baseSrRate}%  |  R {100f - _gacha.Banner.baseSsrRate - _gacha.Banner.baseSrRate}%   •   " +
                $"Pity SSR: {_gm.SaveData.pityCounter}/{_gacha.Banner.hardPityLimit} (Soft pity từ {_gacha.Banner.softPityStart})",
                16, TextAnchor.UpperCenter, new Color(0.85f, 0.90f, 1f),
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -90), new Vector2(-20, -56));

            // Vùng hiển thị kết quả roll
            var resultArea = UIBuilder.CreatePanel(bg, "ResultGrid", new Color(0.09f, 0.11f, 0.18f, 0.85f),
                new Vector2(0.04f, 0.22f), new Vector2(0.96f, 0.82f), Vector2.zero, Vector2.zero);

            if (!string.IsNullOrEmpty(_lastGachaNotice))
            {
                UIBuilder.CreateText(resultArea, "Notice", _lastGachaNotice, 19, TextAnchor.MiddleCenter,
                    new Color(1f, 0.65f, 0.35f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, FontStyle.Bold);
            }
            else if (_lastPullResults == null || _lastPullResults.Count == 0)
            {
                UIBuilder.CreateText(resultArea, "Hint",
                    "Nhấn Quay x1 hoặc Quay x10 để chiêu mộ Thợ Săn!\n(Quay x10 chắc chắn nhận tối thiểu 1 thẻ SR hoặc SSR)",
                    21, TextAnchor.MiddleCenter, new Color(0.80f, 0.86f, 0.95f),
                    Vector2.zero, Vector2.one, new Vector2(20, 20), new Vector2(-20, -20));
            }
            else
            {
                int count = _lastPullResults.Count;
                int cols = count <= 1 ? 1 : 5;
                int rows = Mathf.CeilToInt(count / (float)cols);

                for (int i = 0; i < count; i++)
                {
                    var res = _lastPullResults[i];
                    int col = i % cols;
                    int row = i / cols;

                    float w = 1f / cols;
                    float h = 1f / rows;
                    Vector2 min = new Vector2(col * w + 0.012f, 1f - (row + 1) * h + 0.03f);
                    Vector2 max = new Vector2((col + 1) * w - 0.012f, 1f - row * h - 0.03f);

                    Color rc = NenTypeChart.GetRarityColor(res.hero.rarity);
                    var card = UIBuilder.CreatePanel(resultArea, $"Card_{i}", new Color(0.11f, 0.14f, 0.22f, 0.98f),
                        min, max, Vector2.zero, Vector2.zero);

                    // Viền trên màu rarity
                    UIBuilder.CreatePanel(card, "TopStrip", rc, new Vector2(0, 0.86f), new Vector2(1, 1), Vector2.zero, Vector2.zero);

                    string status = res.isNew ? "MỚI!" : $"+{res.shardsGained} Mảnh";
                    string pityBadge = res.triggeredPity ? "\n(BẢO HIỂM)" : "";

                    UIBuilder.CreateText(card, "Rarity", NenLocalization.GetRarityLabel(res.hero.rarity), 18, TextAnchor.MiddleCenter,
                        Color.black, new Vector2(0, 0.85f), new Vector2(1, 1), Vector2.zero, Vector2.zero, FontStyle.Bold);

                    UIBuilder.CreateText(card, "Name",
                        $"{res.hero.displayName}\n<color=#b5d0ff>{NenLocalization.GetVietnameseName(res.hero.nenType)}</color>\n\n{status}{pityBadge}",
                        16, TextAnchor.MiddleCenter, rc,
                        new Vector2(0, 0.04f), new Vector2(1, 0.84f), new Vector2(6, 4), new Vector2(-6, -4), FontStyle.Bold);
                }
            }

            // Nút hành động
            UIBuilder.CreateButton(bg, "BtnBack", "← SẢNH CHÍNH", new Color(0.24f, 0.29f, 0.38f), Color.white, 18,
                new Vector2(0.04f, 0.05f), new Vector2(0.24f, 0.17f), Vector2.zero, Vector2.zero,
                () => SwitchScreen(GameScreen.Lobby));

            var btn1 = UIBuilder.CreateButton(bg, "BtnPull1", $"QUAY x1 ({_gacha.Banner.singlePullCost} Đá)", new Color(0.25f, 0.48f, 0.82f), Color.white, 19,
                new Vector2(0.42f, 0.05f), new Vector2(0.67f, 0.17f), Vector2.zero, Vector2.zero,
                () => DoPull(1));
            btn1.interactable = _gacha.CanPull(1);

            var btn10 = UIBuilder.CreateButton(bg, "BtnPull10", $"QUAY x10 ({_gacha.Banner.tenPullCost} Đá)", new Color(0.88f, 0.38f, 0.18f), Color.white, 20,
                new Vector2(0.70f, 0.05f), new Vector2(0.96f, 0.17f), Vector2.zero, Vector2.zero,
                () => DoPull(10));
            btn10.interactable = _gacha.CanPull(10);
        }

        private void DoPull(int count)
        {
            var results = _gacha.Pull(count);
            if (results == null)
            {
                _lastGachaNotice = "Không đủ Đá Niệm! Hãy vượt ải để kiếm thêm.";
            }
            else
            {
                _lastGachaNotice = "";
                _lastPullResults = results;
            }
            SwitchScreen(GameScreen.Gacha);
        }

        // ==================== ROSTER & UPGRADE UI ====================
        private void BuildRosterUI()
        {
            var bg = UIBuilder.CreatePanel(_contentRoot, "RosterOverlay", new Color(0.05f, 0.08f, 0.13f, 0.90f),
                Vector2.zero, Vector2.one, new Vector2(18, 16), new Vector2(-18, -16));

            // Cột trái: Danh sách tướng đang sở hữu
            var listPanel = UIBuilder.CreatePanel(bg, "HeroList", new Color(0.09f, 0.12f, 0.19f, 0.95f),
                new Vector2(0.02f, 0.14f), new Vector2(0.42f, 0.95f), Vector2.zero, Vector2.zero);

            float y = -12f;
            var sortedOwned = _gm.SaveData.ownedHeroes
                .OrderByDescending(o => _gm.GetHeroData(o.heroId)?.rarity ?? HeroRarity.R)
                .ThenByDescending(o => o.level)
                .ToList();

            foreach (var owned in sortedOwned)
            {
                var data = _gm.GetHeroData(owned.heroId);
                if (data == null) continue;
                bool inSquad = _gm.SaveData.selectedSquadIds.Contains(owned.heroId);
                bool selected = (_selectedRosterHeroId == owned.heroId);

                Color btnBg = selected ? new Color(0.24f, 0.42f, 0.66f) : new Color(0.14f, 0.18f, 0.27f);
                string tag = inSquad ? " [RA TRẬN]" : "";
                string label = $"[{NenLocalization.GetRarityLabel(data.rarity)}] {data.displayName}  Lv.{owned.level} {new string('★', owned.stars)}{tag}";

                string captureId = owned.heroId;
                UIBuilder.CreateButton(listPanel, $"HeroBtn_{captureId}", label, btnBg, NenTypeChart.GetRarityColor(data.rarity), 15,
                    new Vector2(0, 1), new Vector2(1, 1), new Vector2(10, y - 48), new Vector2(-10, y),
                    () =>
                    {
                        _selectedRosterHeroId = captureId;
                        SwitchScreen(GameScreen.Roster);
                    });
                y -= 54f;
                if (y < -480f) break; // Giữ gọn trong khung demo
            }

            // Cột phải: Chi tiết tướng & nâng cấp
            var detail = UIBuilder.CreatePanel(bg, "HeroDetail", new Color(0.09f, 0.12f, 0.19f, 0.95f),
                new Vector2(0.45f, 0.14f), new Vector2(0.98f, 0.95f), Vector2.zero, Vector2.zero);

            var selData = _gm.GetHeroData(_selectedRosterHeroId);
            var selState = _gm.GetOwnedHero(_selectedRosterHeroId);
            if (selData != null && selState != null)
            {
                Color rc = NenTypeChart.GetRarityColor(selData.rarity);
                bool inSquad = _gm.SaveData.selectedSquadIds.Contains(selData.heroId);

                UIBuilder.CreateText(detail, "Name",
                    $"{selData.displayName}  ({NenLocalization.GetRarityLabel(selData.rarity)}) — {selData.title}",
                    23, TextAnchor.UpperLeft, rc, new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -48), new Vector2(-20, -14), FontStyle.Bold);

                string statsText =
                    $"Hệ Niệm: {NenLocalization.GetVietnameseName(selData.nenType)}   |   " +
                    $"Cấp: {selState.level}/{GameManager.MaxHeroLevel}   |   " +
                    $"Sao: {new string('★', selState.stars)} ({selState.stars}/{GameManager.MaxHeroStars})   |   " +
                    $"Mảnh Niệm: {selState.shards}/{selState.ShardsNeededForNextStar}\n\n" +
                    $"HP: {selData.GetScaledHp(selState.level, selState.stars)}     " +
                    $"ATK: {selData.GetScaledAtk(selState.level, selState.stars)}     " +
                    $"DEF: {selData.GetScaledDef(selState.level, selState.stars)}     " +
                    $"SPD: {selData.GetScaledSpeed(selState.stars)}     " +
                    $"Lực chiến: {_gm.CalculateHeroPower(selData, selState)}";

                UIBuilder.CreateText(detail, "Stats", statsText, 16, TextAnchor.UpperLeft, Color.white,
                    new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -145), new Vector2(-20, -56));

                // Kỹ năng
                float sy = -155f;
                foreach (var sk in selData.skills)
                {
                    var skBox = UIBuilder.CreatePanel(detail, $"Skill_{sk.skillId}", new Color(0.14f, 0.18f, 0.26f),
                        new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, sy - 64), new Vector2(-20, sy));
                    UIBuilder.CreateText(skBox, "SkText",
                        $"[{sk.kind}] {sk.displayName}  (Aura: {(sk.auraCost > 0 ? $"-{sk.auraCost}" : $"+{sk.auraGain}")} | CD: {sk.cooldownTurns})\n{sk.description}",
                        14, TextAnchor.MiddleLeft, new Color(0.9f, 0.94f, 1f),
                        Vector2.zero, Vector2.one, new Vector2(12, 4), new Vector2(-12, -4));
                    sy -= 72f;
                }

                // Các nút nâng cấp / đưa vào đội hình
                int lvlCost = selState.JennyCostForLevelUp;
                var btnLvl = UIBuilder.CreateButton(detail, "BtnLvlUp", $"TĂNG CẤP ({lvlCost} Jenny)", new Color(0.20f, 0.56f, 0.36f), Color.white, 17,
                    new Vector2(0.03f, 0.04f), new Vector2(0.35f, 0.16f), Vector2.zero, Vector2.zero,
                    () => { _gm.TryLevelUpHero(selData.heroId); SwitchScreen(GameScreen.Roster); });
                btnLvl.interactable = selState.level < GameManager.MaxHeroLevel && _gm.SaveData.jenny >= lvlCost;

                var btnStar = UIBuilder.CreateButton(detail, "BtnStarUp",
                    $"NÂNG SAO ({selState.shards}/{selState.ShardsNeededForNextStar})", new Color(0.76f, 0.48f, 0.14f), Color.white, 17,
                    new Vector2(0.37f, 0.04f), new Vector2(0.67f, 0.16f), Vector2.zero, Vector2.zero,
                    () => { _gm.TryStarUpHero(selData.heroId); SwitchScreen(GameScreen.Roster); });
                btnStar.interactable = selState.stars < GameManager.MaxHeroStars && selState.shards >= selState.ShardsNeededForNextStar;

                UIBuilder.CreateButton(detail, "BtnSquad", inSquad ? "RÚT KHỎI ĐỘI" : "CHO VÀO ĐỘI",
                    inSquad ? new Color(0.68f, 0.25f, 0.25f) : new Color(0.22f, 0.48f, 0.85f), Color.white, 17,
                    new Vector2(0.69f, 0.04f), new Vector2(0.97f, 0.16f), Vector2.zero, Vector2.zero,
                    () => { _gm.ToggleSquadMember(selData.heroId); SwitchScreen(GameScreen.Roster); });
            }

            UIBuilder.CreateButton(bg, "BtnBack", "← SẢNH CHÍNH", new Color(0.24f, 0.29f, 0.38f), Color.white, 18,
                new Vector2(0.02f, 0.02f), new Vector2(0.22f, 0.11f), Vector2.zero, Vector2.zero,
                () => SwitchScreen(GameScreen.Lobby));

            UIBuilder.CreateButton(bg, "BtnBattleNow", "CHIẾN ĐẤU!", new Color(0.92f, 0.42f, 0.16f), Color.white, 18,
                new Vector2(0.78f, 0.02f), new Vector2(0.98f, 0.11f), Vector2.zero, Vector2.zero,
                () => SwitchScreen(GameScreen.Battle));
        }

        // ==================== STAGE SELECT UI ====================
        private void BuildStageSelectUI()
        {
            var bg = UIBuilder.CreatePanel(_contentRoot, "StageOverlay", new Color(0.05f, 0.08f, 0.13f, 0.90f),
                Vector2.zero, Vector2.one, new Vector2(20, 18), new Vector2(-20, -16));

            float y = -20f;
            for (int i = 0; i < _gm.StageCatalog.Count; i++)
            {
                var st = _gm.StageCatalog[i];
                bool cleared = i <= _gm.SaveData.highestClearedStageIndex;
                var row = UIBuilder.CreatePanel(bg, $"Stage_{st.stageId}", new Color(0.11f, 0.15f, 0.23f, 0.96f),
                    new Vector2(0.03f, 1), new Vector2(0.97f, 1), new Vector2(0, y - 92), new Vector2(0, y));

                string clearedTag = cleared ? " <color=#4dff88>[ĐÃ VƯỢT]</color>" : "";
                UIBuilder.CreateText(row, "Info",
                    $"<b>{st.arcName} — {st.stageName}</b>{clearedTag}\n" +
                    $"{st.description}\n" +
                    $"Lực chiến đề xuất: {st.recommendedPower}  •  Thưởng: +{st.rewardJenny} Jenny, +{st.rewardNenCrystals} Đá Niệm",
                    16, TextAnchor.MiddleLeft, Color.white,
                    new Vector2(0, 0), new Vector2(0.78f, 1), new Vector2(18, 8), new Vector2(-10, -8));

                StageData captured = st;
                UIBuilder.CreateButton(row, "BtnFight", "VÀO ẢI", new Color(0.90f, 0.42f, 0.16f), Color.white, 19,
                    new Vector2(0.80f, 0.20f), new Vector2(0.97f, 0.80f), Vector2.zero, Vector2.zero,
                    () =>
                    {
                        _gm.ActiveStage = captured;
                        SwitchScreen(GameScreen.Battle);
                    });

                y -= 104f;
            }

            UIBuilder.CreateButton(bg, "BtnBack", "← SẢNH CHÍNH", new Color(0.24f, 0.29f, 0.38f), Color.white, 18,
                new Vector2(0.03f, 0.03f), new Vector2(0.23f, 0.12f), Vector2.zero, Vector2.zero,
                () => SwitchScreen(GameScreen.Lobby));
        }

        // ==================== BATTLE UI ====================
        private RectTransform _battleHudRoot;

        private void BuildBattleUI()
        {
            var go = new GameObject("BattleHUD", typeof(RectTransform));
            go.transform.SetParent(_contentRoot, false);
            _battleHudRoot = go.GetComponent<RectTransform>();
            _battleHudRoot.anchorMin = Vector2.zero;
            _battleHudRoot.anchorMax = Vector2.one;
            _battleHudRoot.offsetMin = Vector2.zero;
            _battleHudRoot.offsetMax = Vector2.zero;
            RefreshBattleHUD();
        }

        private void RefreshBattleHUD()
        {
            if (_currentScreen != GameScreen.Battle || _battleHudRoot == null) return;
            UIBuilder.ClearChildren(_battleHudRoot);

            // Thanh lượt đi (Turn Order) ở trên cùng
            var turnPanel = UIBuilder.CreatePanel(_battleHudRoot, "TurnBar", new Color(0.05f, 0.08f, 0.13f, 0.80f),
                new Vector2(0.02f, 1), new Vector2(0.68f, 1), new Vector2(0, -56), new Vector2(0, -10));

            var order = _battle.GetTurnOrderPreview(5);
            string orderText = "Lượt: " + string.Join("  →  ", order.Select(u =>
                u.IsPlayerTeam ? $"<color=#6effa3>{u.Data.displayName}</color>" : $"<color=#ff8a80>{u.Data.displayName}</color>"));
            UIBuilder.CreateText(turnPanel, "OrderText", orderText, 15, TextAnchor.MiddleLeft, Color.white,
                Vector2.zero, Vector2.one, new Vector2(12, 2), new Vector2(-12, -2), FontStyle.Bold);

            // Controls bên phải trên cùng: Auto / 2x / Rút lui
            UIBuilder.CreateButton(_battleHudRoot, "BtnAuto", _battle.AutoBattle ? "AUTO: BẬT" : "AUTO: TẮT",
                _battle.AutoBattle ? new Color(0.22f, 0.65f, 0.36f) : new Color(0.22f, 0.27f, 0.36f), Color.white, 15,
                new Vector2(0.70f, 1), new Vector2(0.80f, 1), new Vector2(0, -56), new Vector2(0, -10),
                () => { _battle.ToggleAutoBattle(); });

            UIBuilder.CreateButton(_battleHudRoot, "BtnSpd", _battle.DoubleSpeed ? "TỐC ĐỘ: 2x" : "TỐC ĐỘ: 1x",
                _battle.DoubleSpeed ? new Color(0.86f, 0.56f, 0.16f) : new Color(0.22f, 0.27f, 0.36f), Color.white, 15,
                new Vector2(0.81f, 1), new Vector2(0.90f, 1), new Vector2(0, -56), new Vector2(0, -10),
                () => { _battle.DoubleSpeed = !_battle.DoubleSpeed; RefreshBattleHUD(); });

            UIBuilder.CreateButton(_battleHudRoot, "BtnQuit", "RÚT LUI", new Color(0.62f, 0.22f, 0.22f), Color.white, 15,
                new Vector2(0.91f, 1), new Vector2(0.98f, 1), new Vector2(0, -56), new Vector2(0, -10),
                () => SwitchScreen(GameScreen.Lobby));

            // Bảng trạng thái HP/Aura của đồng minh (bên trái)
            float py = -68f;
            foreach (var u in _battle.PlayerUnits)
            {
                DrawUnitStatusCard(_battleHudRoot, u, true, new Vector2(0.02f, 1), new Vector2(0.24f, 1), py);
                py -= 66f;
            }

            // Bảng chọn mục tiêu kẻ địch (bên phải)
            float ey = -68f;
            foreach (var e in _battle.EnemyUnits)
            {
                DrawUnitStatusCard(_battleHudRoot, e, false, new Vector2(0.76f, 1), new Vector2(0.98f, 1), ey);
                ey -= 66f;
            }

            // Log chiến đấu ngắn ở giữa phía trên thanh kỹ năng
            UIBuilder.CreateText(_battleHudRoot, "CombatLog", _battle.LastCombatLog, 17, TextAnchor.MiddleCenter,
                new Color(1f, 0.94f, 0.72f), new Vector2(0.15f, 0), new Vector2(0.85f, 0), new Vector2(0, 118), new Vector2(0, 152), FontStyle.Bold);

            // Thanh kỹ năng ở dưới cùng
            var bottomBar = UIBuilder.CreatePanel(_battleHudRoot, "SkillBar", new Color(0.05f, 0.08f, 0.13f, 0.90f),
                new Vector2(0.02f, 0), new Vector2(0.98f, 0), new Vector2(0, 10), new Vector2(0, 116));

            if (_battle.ActiveUnit != null && _battle.ActiveUnit.IsPlayerTeam && _battle.State == BattleState.WaitingForPlayer)
            {
                var actor = _battle.ActiveUnit;
                UIBuilder.CreateText(bottomBar, "ActorLabel",
                    $"{actor.Data.displayName}\nAura: {actor.CurrentAura}/{actor.MaxAura}",
                    17, TextAnchor.MiddleLeft, NenTypeChart.GetNenColor(actor.Data.nenType),
                    new Vector2(0.02f, 0.1f), new Vector2(0.21f, 0.9f), Vector2.zero, Vector2.zero, FontStyle.Bold);

                for (int i = 0; i < actor.Data.skills.Count && i < 3; i++)
                {
                    var sk = actor.Data.skills[i];
                    bool usable = actor.CanUseSkill(sk);
                    int cd = actor.GetCooldown(sk);
                    string costStr = sk.auraCost > 0 ? $"Tốn {sk.auraCost} Aura" : $"Hồi +{sk.auraGain} Aura";
                    if (cd > 0) costStr = $"Hồi chiêu: {cd} lượt";

                    Color skColor = sk.kind == SkillKind.Ultimate ? new Color(0.88f, 0.36f, 0.16f) :
                                    sk.kind == SkillKind.NenSkill ? new Color(0.22f, 0.50f, 0.85f) :
                                    new Color(0.22f, 0.56f, 0.38f);

                    float xMin = 0.23f + i * 0.255f;
                    float xMax = xMin + 0.24f;
                    int idx = i;
                    var btn = UIBuilder.CreateButton(bottomBar, $"SkillBtn_{i}",
                        $"{sk.displayName}\n({costStr})", skColor, Color.white, 16,
                        new Vector2(xMin, 0.12f), new Vector2(xMax, 0.88f), Vector2.zero, Vector2.zero,
                        () => _battle.UsePlayerSkill(idx));
                    btn.interactable = usable;
                }
            }
            else if (_battle.State == BattleState.Victory || _battle.State == BattleState.Defeat)
            {
                UIBuilder.CreateText(bottomBar, "EndMsg", _battleBannerMessage, 21, TextAnchor.MiddleLeft,
                    _battle.State == BattleState.Victory ? new Color(0.42f, 1f, 0.58f) : new Color(1f, 0.45f, 0.40f),
                    new Vector2(0.04f, 0.1f), new Vector2(0.62f, 0.9f), Vector2.zero, Vector2.zero, FontStyle.Bold);

                UIBuilder.CreateButton(bottomBar, "BtnLobby", "VỀ SẢNH CHÍNH", new Color(0.24f, 0.42f, 0.72f), Color.white, 18,
                    new Vector2(0.64f, 0.16f), new Vector2(0.81f, 0.84f), Vector2.zero, Vector2.zero,
                    () => SwitchScreen(GameScreen.Lobby));

                UIBuilder.CreateButton(bottomBar, "BtnRetry", _battle.State == BattleState.Victory ? "ĐÁNH LẠI" : "THỬ LẠI",
                    new Color(0.90f, 0.42f, 0.16f), Color.white, 18,
                    new Vector2(0.83f, 0.16f), new Vector2(0.98f, 0.84f), Vector2.zero, Vector2.zero,
                    () => SwitchScreen(GameScreen.Battle));
            }
            else
            {
                UIBuilder.CreateText(bottomBar, "WaitText", "Đang thực hiện lượt hành động...", 18, TextAnchor.MiddleCenter,
                    new Color(0.85f, 0.90f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }
        }

        private void DrawUnitStatusCard(Transform parent, BattleUnit u, bool isPlayer, Vector2 aMin, Vector2 aMax, float topY)
        {
            bool isSelectedEnemy = !isPlayer && u == _battle.SelectedEnemy && u.IsAlive;
            Color bgCol = !u.IsAlive ? new Color(0.15f, 0.15f, 0.18f, 0.55f) :
                          isSelectedEnemy ? new Color(0.45f, 0.16f, 0.16f, 0.92f) :
                          new Color(0.06f, 0.10f, 0.16f, 0.82f);

            var card = UIBuilder.CreatePanel(parent, $"Status_{u.Data.heroId}", bgCol,
                aMin, aMax, new Vector2(0, topY - 58), new Vector2(0, topY));

            if (!isPlayer && u.IsAlive)
            {
                var btn = card.gameObject.AddComponent<Button>();
                BattleUnit captured = u;
                btn.onClick.AddListener(() => _battle.SelectEnemy(captured));
            }

            string shieldStr = u.Shield > 0 ? $" +{u.Shield}K" : "";
            string nameTag = isSelectedEnemy ? $"► {u.Data.displayName}" : u.Data.displayName;
            UIBuilder.CreateText(card, "Name",
                $"{nameTag} ({NenLocalization.GetVietnameseName(u.Data.nenType)})", 13, TextAnchor.UpperLeft,
                u.IsAlive ? Color.white : Color.gray, new Vector2(0, 1), new Vector2(1, 1), new Vector2(8, -22), new Vector2(-8, -4), FontStyle.Bold);

            var hpBar = UIBuilder.CreateBar(card, "HPBar", new Color(0.18f, 0.20f, 0.24f),
                isPlayer ? new Color(0.28f, 0.86f, 0.45f) : new Color(0.94f, 0.32f, 0.28f),
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(8, 20), new Vector2(-8, 32));
            hpBar.fillAmount = u.MaxHp > 0 ? Mathf.Clamp01((float)u.CurrentHp / u.MaxHp) : 0f;

            var auraBar = UIBuilder.CreateBar(card, "AuraBar", new Color(0.15f, 0.18f, 0.22f),
                new Color(0.32f, 0.78f, 1.0f),
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(8, 8), new Vector2(-8, 16));
            auraBar.fillAmount = Mathf.Clamp01((float)u.CurrentAura / u.MaxAura);

            UIBuilder.CreateText(card, "Numbers", $"HP {u.CurrentHp}/{u.MaxHp}{shieldStr}", 11, TextAnchor.LowerRight,
                Color.white, new Vector2(0, 1), new Vector2(1, 1), new Vector2(8, -22), new Vector2(-8, -4));
        }

        private void HandleBattleEnded(bool victory, StageData stage)
        {
            if (victory && stage != null)
            {
                _battleBannerMessage = $"CHIẾN THẮNG!  Nhận +{stage.rewardJenny} Jenny  &  +{stage.rewardNenCrystals} Đá Niệm";
            }
            else
            {
                _battleBannerMessage = "THẤT BẠI! Hãy nâng cấp đội hình hoặc quay thêm tướng mạnh.";
            }
            RefreshBattleHUD();
        }

        private void SpawnFloatingText(FloatingTextEvent evt)
        {
            if (_floatingTextLayer == null || Camera.main == null) return;
            Vector3 screenPos = Camera.main.WorldToScreenPoint(evt.worldPosition);
            if (screenPos.z < 0) return;

            var go = new GameObject("FloatingText", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(_floatingTextLayer, false);
            var rt = go.GetComponent<RectTransform>();
            rt.position = screenPos;
            rt.sizeDelta = new Vector2(280, 48);

            var txt = go.GetComponent<Text>();
            txt.font = UIBuilder.DefaultFont;
            txt.text = evt.text;
            txt.fontSize = 22;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = evt.color;

            StartCoroutine(AnimateFloatingText(rt, txt));
        }

        private IEnumerator AnimateFloatingText(RectTransform rt, Text txt)
        {
            float duration = 0.95f;
            float t = 0f;
            Vector3 start = rt.position;
            Color c = txt.color;

            while (t < duration && rt != null)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                rt.position = start + new Vector3(0f, u * 72f, 0f);
                txt.color = new Color(c.r, c.g, c.b, 1f - u * u);
                yield return null;
            }
            if (rt != null) Destroy(rt.gameObject);
        }
    }
}
