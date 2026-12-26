using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace NIC2.Prototype
{
    /// <summary>
    /// Remade Roblox-inspired Lobby & Tactical Battle HUD for NIC-2.
    /// Zero external asset dependencies; responsive 1280x720 scaling.
    /// </summary>
    public class SandboxUI : MonoBehaviour
    {
        public Action<SandboxUnitDefinition> OnProduceUnitDefinition;
        public static bool LiveVisionUpdate = true;
        private Text _liveVisionBtnLabel;

        private GameObject _panelRoot;
        private GameObject _basePanelRoot;
        private Text _basePanelTitle;
        private Text _basePanelDesc;
        private bool _showingAirbase;
        private Transform _baseListContent;
        private GameObject _playerActionsGroup;
        private GameObject _weaponMenuGroup;
        private GameObject _farGunButton;
        private GameObject _artilleryButton;
        private Text _attackBtnLabel;
        private Image _attackBtnImage;
        private Text _coinText;
        private Image _portraitBg;
        private RawImage _portraitIcon;
        private Texture2D[] _infantryFrames;
        private Texture2D[] _vehicleFrames;
        private Text _portraitLabel;
        private SandboxUnit _portraitUnit;
        private string _portraitBaseText;
        private Text _unitTitleText;
        private Text _statusText;
        private Image _hpFill;
        private Text _hpText;
        private Text _statsText;
        private Text _hintText;

        private GameObject _mainMenuRoot;
        private GameObject _gameHudRoot;
        private Transform _hudTopBar;
        private CanvasGroup _menuCanvasGroup;
        private Coroutine _menuTransition;
        private bool _isMenuVisible = true;

        private Text _selectedMissionTitle;
        private Text _selectedMissionDescription;
        private Text _menuFeedback;
        private string _currentMission = "Trại huấn luyện";
        private Action<string> _onDeployMission;
        private GameObject _loadingOverlay;

        private GameObject _profilePanel;
        private SandboxProfileUI _profileUI;
        private GameObject _settingPanel;
        private SandboxPlayerProfileManager _profileManager;
        private Text _profileText;
        private Text[] _squadSlotLabels;
        private int _selectedSquadSlot = -1;
        private SandboxPlayMenuUI _playMenu;
        private SandboxCutscenePlayer _cutscene;
        private Text _qualityStatusText;
        private Font _font;

        public void Initialize(
            Action onResetTurn,
            Action onToggleLowHp,
            Action onResetPosition,
            Action onEndTurn,
            Action onToggleAttackMode,
            Action onSelectNearGun,
            Action onSelectFarGun,
            Action onSelectArtillery,
            Action onProduceUnit,
            Action onProduceRadar,
            Action onProduceArtillery,
            Action onProduceTank)
        {
            _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            _infantryFrames = LoadPortraitFrames("UnitIcons/Bo binh/noobs-in-combat-nic-gif-frames", "frame_");
            _vehicleFrames = LoadPortraitFrames("UnitIcons/Xe/nic-noobs-in-combat-gif-frames", "frame_");
            Debug.Log(string.Format("[SandboxUI] Loaded portrait frames: infantry={0}, vehicle={1}",
                _infantryFrames != null ? _infantryFrames.Length : 0,
                _vehicleFrames != null ? _vehicleFrames.Length : 0));

            GameObject canvasObj = new GameObject("SandboxCanvas");
            canvasObj.transform.SetParent(transform, false);

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();
            _cutscene = gameObject.AddComponent<SandboxCutscenePlayer>();

            // In-Game HUD
            _gameHudRoot = new GameObject("GameHUD");
            _gameHudRoot.transform.SetParent(canvasObj.transform, false);
            StretchFull(_gameHudRoot.AddComponent<RectTransform>(), 0f, 0f);

            BuildTopHudBar(_gameHudRoot.transform);
            BuildLeftUnitPanel(_gameHudRoot.transform, onResetTurn, onToggleLowHp, onResetPosition, onToggleAttackMode, onSelectNearGun, onSelectFarGun, onSelectArtillery);
            BuildBasePanel(_gameHudRoot.transform, onProduceUnit, onProduceRadar, onProduceArtillery, onProduceTank);
            BuildBottomRightEndTurn(_gameHudRoot.transform, onEndTurn);
            CreateButton("TestCutsceneHudBtn", _gameHudRoot.transform, "Test Cutscene", new Color(0.48f, 0.24f, 0.62f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f, 18f), new Vector2(168f, 40f),
                PlayTestCutscene);

            SetCoins(0);
            ShowUnit(null);

            // Main Menu Lobby
            BuildMainMenu(canvasObj.transform);
            BuildProfilePanel();
            BuildSettingPanel();

            _loadingOverlay = CreatePanel("CampaignLoadingOverlay", canvasObj.transform, new Color(0.04f, 0.05f, 0.07f, 0.96f));
            StretchFull(_loadingOverlay.GetComponent<RectTransform>(), 0f, 0f);
            Text loadingText = CreateText("LoadingCampaignText", _loadingOverlay.transform, "ĐANG CHUẨN BỊ CHIẾN TRƯỜNG...", 24, TextAnchor.MiddleCenter, Color.white);
            loadingText.fontStyle = FontStyle.Bold;
            StretchFull(loadingText.rectTransform, 20f, 20f);
            _loadingOverlay.SetActive(false);

            _gameHudRoot.SetActive(false);
        }

        public Transform GetHudTopBarTransform() { return _hudTopBar; }
        public void SetPlayMenu(SandboxPlayMenuUI playMenu) { _playMenu = playMenu; }
        public void SetDeployMissionHandler(Action<string> handler) { _onDeployMission = handler; }

        public void StartMissionFromRoom(string missionName)
        {
            if (!string.IsNullOrEmpty(missionName)) _currentMission = missionName;
            StartCoroutine(DeploySelectedMission());
        }

        public void HideMainMenuForMap()
        {
            if (_mainMenuRoot != null) _mainMenuRoot.SetActive(false);
            if (_gameHudRoot != null) _gameHudRoot.SetActive(true);
            _isMenuVisible = false;
        }

        public void ShowMainMenu()
        {
            SetMenuVisible(true);
        }

        public void SetProfileManager(SandboxPlayerProfileManager manager)
        {
            _profileManager = manager;
            RefreshProfilePanel();
        }

        public void SetCoins(int coins)
        {
            if (_coinText != null) _coinText.text = string.Format("{0} Coin (+110)", coins);
        }

        public void ShowBasePanel(bool isAirbase = false)
        {
            _showingAirbase = isAirbase;
            if (_panelRoot != null) _panelRoot.SetActive(false);
            if (_basePanelRoot != null) _basePanelRoot.SetActive(true);
            if (_basePanelTitle != null)
                _basePanelTitle.text = isAirbase ? "AIRBASE (MÁY BAY)" : "NOOB BASE (SẢN XUẤT)";
            if (_basePanelDesc != null)
                _basePanelDesc.text = isAirbase
                    ? "Sân bay chỉ triệu hồi đơn vị máy bay:"
                    : "Căn cứ mặt đất (bộ binh / xe / phòng không):";
            RefreshBasePanel();
            SetBannerMessage(isAirbase
                ? "Sân bay đã chọn. Chỉ gọi được đơn vị máy bay."
                : "Căn cứ đã chọn. Bấm tên đơn vị ở bảng trái để sản xuất.");
        }

        public void SetAttackModeVisual(bool inAttackMode, bool showWeaponChoices)
        {
            if (_weaponMenuGroup != null) _weaponMenuGroup.SetActive(showWeaponChoices);
            if (_attackBtnLabel != null) _attackBtnLabel.text = inAttackMode ? "Out Attack" : "Attack (Weapons)";
            if (_attackBtnImage != null)
            {
                _attackBtnImage.color = inAttackMode ? new Color(0.84f, 0.24f, 0.22f, 1f) : new Color(0.82f, 0.46f, 0.14f, 1f);
            }
        }

        public void PlayTestCutscene()
        {
            if (_cutscene != null) _cutscene.PlayTestCutscene();
        }

        public void SetBannerMessage(string message)
        {
            if (_hintText != null) _hintText.text = message;
        }

        // -------------------------------------------------------------------------
        // TOP HUD BAR (Zero overlap: Coin Left | Banner Center | Maps/Room & Menu Right)
        // -------------------------------------------------------------------------
        private void BuildTopHudBar(Transform parent)
        {
            GameObject topBar = CreatePanel("TopHudBar", parent, new Color(0.08f, 0.10f, 0.13f, 0.90f));
            RectTransform rt = topBar.GetComponent<RectTransform>();
            SetRect(rt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 44f));
            _hudTopBar = topBar.transform;

            GameObject coinPill = CreatePanel("CoinPill", topBar.transform, new Color(0.14f, 0.18f, 0.12f, 1f));
            SetRect(coinPill.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(178f, 30f));
            Outline coinOutline = coinPill.AddComponent<Outline>();
            coinOutline.effectColor = new Color(0.95f, 0.80f, 0.25f, 0.7f);
            coinOutline.effectDistance = new Vector2(1f, -1f);
            _coinText = CreateText("CoinText", coinPill.transform, "0 Coin (+110)", 14, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.35f));
            _coinText.fontStyle = FontStyle.Bold;
            StretchFull(_coinText.rectTransform, 6f, 2f);

            _hintText = CreateText("HintText", topBar.transform, "", 14, TextAnchor.MiddleCenter, Color.white);
            SetRect(_hintText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-42f, 0f), new Vector2(-480f, 0f));

            CreateButton("MenuButton", topBar.transform, "MENU", new Color(0.22f, 0.25f, 0.30f, 1f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(106f, 30f),
                () => SetMenuVisible(true));
        }

        // -------------------------------------------------------------------------
        // LEFT UNIT INSPECTOR PANEL (Roblox-inspired clean dark card)
        // -------------------------------------------------------------------------
        private void BuildLeftUnitPanel(
            Transform parent,
            Action onResetTurn,
            Action onToggleLowHp,
            Action onResetPosition,
            Action onToggleAttackMode,
            Action onSelectNearGun,
            Action onSelectFarGun,
            Action onSelectArtillery)
        {
            _panelRoot = CreatePanel("UnitInfoPanel", parent, new Color(0.09f, 0.11f, 0.15f, 0.92f));
            RectTransform rt = _panelRoot.GetComponent<RectTransform>();
            SetRect(rt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, -18f), new Vector2(278f, 520f));

            Outline outline = _panelRoot.AddComponent<Outline>();
            outline.effectColor = new Color(0.32f, 0.58f, 0.88f, 0.45f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            _unitTitleText = CreateText("UnitTitle", _panelRoot.transform, "Unit", 17, TextAnchor.MiddleLeft, Color.white);
            _unitTitleText.fontStyle = FontStyle.Bold;
            SetRect(_unitTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(12f, -12f), new Vector2(-24f, 26f));

            GameObject portraitObj = CreatePanel("PortraitBox", _panelRoot.transform, new Color(0.18f, 0.36f, 0.58f, 1f));
            _portraitBg = portraitObj.GetComponent<Image>();
            SetRect(portraitObj.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -44f), new Vector2(84f, 84f));

            GameObject iconObj = new GameObject("PortraitIcon");
            iconObj.transform.SetParent(portraitObj.transform, false);
            _portraitIcon = iconObj.AddComponent<RawImage>();
            StretchFull(_portraitIcon.rectTransform, 3f, 3f);
            iconObj.SetActive(false);

            _portraitLabel = CreateText("PortraitLabel", portraitObj.transform, "NOOB", 13, TextAnchor.MiddleCenter, Color.white);
            _portraitLabel.fontStyle = FontStyle.Bold;
            StretchFull(_portraitLabel.rectTransform, 4f, 4f);

            _statusText = CreateText("StatusText", _panelRoot.transform, "Status: Ready", 13, TextAnchor.UpperLeft, Color.white);
            SetRect(_statusText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(106f, -46f), new Vector2(-118f, 82f));

            GameObject hpBg = CreatePanel("HpBarBg", _panelRoot.transform, new Color(0.20f, 0.22f, 0.26f, 1f));
            SetRect(hpBg.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(-24f, 22f));

            GameObject hpFillObj = CreatePanel("HpFill", hpBg.transform, new Color(0.22f, 0.78f, 0.35f, 1f));
            _hpFill = hpFillObj.GetComponent<Image>();
            StretchFull(_hpFill.rectTransform, 0f, 0f);

            _hpText = CreateText("HpText", hpBg.transform, "HP: 100 / 100", 12, TextAnchor.MiddleCenter, Color.white);
            _hpText.fontStyle = FontStyle.Bold;
            StretchFull(_hpText.rectTransform, 4f, 0f);

            _statsText = CreateText("StatsText", _panelRoot.transform, "", 13, TextAnchor.UpperLeft, new Color(0.90f, 0.93f, 0.96f));
            SetRect(_statsText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -168f), new Vector2(-24f, 118f));

            _playerActionsGroup = new GameObject("PlayerActions");
            _playerActionsGroup.transform.SetParent(_panelRoot.transform, false);
            StretchFull(_playerActionsGroup.AddComponent<RectTransform>(), 0f, 0f);

            GameObject atkBtnObj = CreateLeftButton("AttackModeBtn", _playerActionsGroup.transform, "Attack (Weapons)", new Color(0.82f, 0.46f, 0.14f, 1f), -294f, onToggleAttackMode);
            _attackBtnImage = atkBtnObj.GetComponent<Image>();
            _attackBtnLabel = atkBtnObj.GetComponentInChildren<Text>();

            _weaponMenuGroup = new GameObject("WeaponMenu");
            _weaponMenuGroup.transform.SetParent(_playerActionsGroup.transform, false);
            StretchFull(_weaponMenuGroup.AddComponent<RectTransform>(), 0f, 0f);
            CreateLeftButton("NearGunBtn", _weaponMenuGroup.transform, "Near Gun (Range 1, 30 DMG)", new Color(0.62f, 0.24f, 0.22f, 1f), -332f, onSelectNearGun);
            _farGunButton = CreateLeftButton("FarGunBtn", _weaponMenuGroup.transform, "Far Gun (Range 4, 20 DMG)", new Color(0.52f, 0.22f, 0.42f, 1f), -370f, onSelectFarGun);
            _artilleryButton = CreateLeftButton("ArtilleryBtn", _weaponMenuGroup.transform, "Pháo (Range 2-4, cần Radar)", new Color(0.22f, 0.46f, 0.76f, 1f), -370f, onSelectArtillery);
            _artilleryButton.SetActive(false);
            _weaponMenuGroup.SetActive(false);

            CreateLeftButton("ResetTurnBtn", _playerActionsGroup.transform, "Reset Turn (Moves)", new Color(0.18f, 0.50f, 0.82f, 1f), -412f, onResetTurn);
            CreateLeftButton("ToggleHpBtn", _playerActionsGroup.transform, "Test <50% HP State", new Color(0.45f, 0.34f, 0.20f, 1f), -448f, onToggleLowHp);
            CreateLeftButton("ResetPosBtn", _playerActionsGroup.transform, "Reset Unit Position", new Color(0.28f, 0.32f, 0.38f, 1f), -484f, onResetPosition);
        }

        // -------------------------------------------------------------------------
        // BASE PRODUCTION PANEL (Scrollable, icon cards, filtered by Loadout)
        // -------------------------------------------------------------------------
        private void BuildBasePanel(Transform parent, Action onProduceUnit, Action onProduceRadar, Action onProduceArtillery, Action onProduceTank)
        {
            _basePanelRoot = CreatePanel("BasePanel", parent, new Color(0.09f, 0.13f, 0.11f, 0.96f));
            RectTransform rt = _basePanelRoot.GetComponent<RectTransform>();
            SetRect(rt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, -18f), new Vector2(304f, 400f));

            Outline outline = _basePanelRoot.AddComponent<Outline>();
            outline.effectColor = new Color(0.25f, 0.85f, 0.35f, 0.65f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            Text title = CreateText("BaseTitle", _basePanelRoot.transform, "NOOB BASE (SẢN XUẤT)", 16, TextAnchor.MiddleLeft, Color.white);
            _basePanelTitle = title;
            title.fontStyle = FontStyle.Bold;
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(12f, -12f), new Vector2(-24f, 26f));

            Text desc = CreateText("BaseDesc", _basePanelRoot.transform, "Đơn vị theo đội hình (Loadout):", 12, TextAnchor.UpperLeft, new Color(0.78f, 0.90f, 0.82f));
            _basePanelDesc = desc;
            SetRect(desc.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(12f, -38f), new Vector2(-24f, 20f));

            // ScrollRect container
            GameObject scrollObj = new GameObject("BaseScroll");
            scrollObj.transform.SetParent(_basePanelRoot.transform, false);
            RectTransform scrollRt = scrollObj.AddComponent<RectTransform>();
            SetRect(scrollRt, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -28f), new Vector2(-16f, -72f));
            ScrollRect sr = scrollObj.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 24f;

            GameObject viewport = new GameObject("Viewport");
            viewport.transform.SetParent(scrollObj.transform, false);
            StretchFull(viewport.AddComponent<RectTransform>(), 0f, 0f);
            viewport.AddComponent<RectMask2D>();
            sr.viewport = viewport.GetComponent<RectTransform>();

            GameObject content = new GameObject("Content");
            content.transform.SetParent(viewport.transform, false);
            RectTransform contentRt = content.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;

            VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.padding = new RectOffset(2, 2, 2, 4);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = contentRt;

            _baseListContent = content.transform;
            RefreshBasePanel();
            _basePanelRoot.SetActive(false);
        }

        public void RefreshBasePanel()
        {
            if (_baseListContent == null) return;
            for (int i = _baseListContent.childCount - 1; i >= 0; i--)
                Destroy(_baseListContent.GetChild(i).gameObject);

            SandboxUnitDefinition[] defs = SandboxUnit.LoadNoobUnitDefinitions();
            if (defs == null || defs.Length == 0) return;

            // Filter by player's current SquadSlots loadout
            System.Collections.Generic.HashSet<string> allowed = null;
            if (_profileManager != null && _profileManager.SquadSlots != null && _profileManager.SquadSlots.Length > 0)
            {
                allowed = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < _profileManager.SquadSlots.Length; i++)
                {
                    if (!string.IsNullOrEmpty(_profileManager.SquadSlots[i]))
                        allowed.Add(_profileManager.SquadSlots[i]);
                }
            }

            int added = 0;
            for (int i = 0; i < defs.Length; i++)
            {
                SandboxUnitDefinition def = defs[i];
                if (def == null) continue;
                if (_showingAirbase)
                {
                    if (!def.isAircraft) continue;
                }
                else
                {
                    if (def.isAircraft) continue;
                    if (allowed != null && allowed.Count > 0 && !allowed.Contains(def.name)) continue;
                }

                CreateBaseUnitCard(_baseListContent, def);
                added++;
            }

            if (added == 0)
            {
                Text empty = CreateText("EmptyLoadoutHint", _baseListContent,
                    _showingAirbase
                        ? "Chưa có file unit máy bay (isAircraft = true)\ntrong Resources/Units/Noob."
                        : "Chưa có đơn vị trong đội hình.\nMở Hồ sơ để gắn unit vào ô [?].",
                    12, TextAnchor.MiddleCenter, new Color(0.75f, 0.80f, 0.78f));
                empty.rectTransform.sizeDelta = new Vector2(0f, 64f);
            }
        }

        private void CreateBaseUnitCard(Transform parent, SandboxUnitDefinition def)
        {
            Color bgColor = def.isVehicle
                ? new Color(0.42f, 0.32f, 0.14f, 0.96f)
                : new Color(0.14f, 0.38f, 0.26f, 0.96f);

            GameObject row = CreatePanel("BaseUnit_" + def.name, parent, bgColor);
            RectTransform rowRt = row.GetComponent<RectTransform>();
            rowRt.sizeDelta = new Vector2(0f, 54f);
            Outline o = row.AddComponent<Outline>();
            o.effectColor = new Color(0.08f, 0.10f, 0.09f, 0.9f);
            o.effectDistance = new Vector2(1f, -1f);

            Button btn = row.AddComponent<Button>();
            btn.targetGraphic = row.GetComponent<Image>();
            btn.onClick.AddListener(() =>
            {
                if (OnProduceUnitDefinition != null) OnProduceUnitDefinition(def);
            });

            // Unit icon thumbnail box on the left
            GameObject iconBox = CreatePanel("IconBox", row.transform, new Color(0.10f, 0.12f, 0.14f, 0.9f));
            SetRect(iconBox.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(42f, 42f));

            Texture2D iconTex = Resources.Load<Texture2D>("UnitIcons/unit_" + def.name);
            if (iconTex == null)
            {
                iconTex = def.isVehicle
                    ? (_vehicleFrames != null && _vehicleFrames.Length > 0 ? _vehicleFrames[0] : null)
                    : (_infantryFrames != null && _infantryFrames.Length > 0 ? _infantryFrames[0] : null);
            }

            if (iconTex != null)
            {
                GameObject rawObj = new GameObject("IconImg");
                rawObj.transform.SetParent(iconBox.transform, false);
                RawImage raw = rawObj.AddComponent<RawImage>();
                raw.texture = iconTex;
                StretchFull(raw.rectTransform, 2f, 2f);
            }
            else
            {
                Text badge = CreateText("Badge", iconBox.transform, def.isVehicle ? "XE" : "BỘ", 12, TextAnchor.MiddleCenter, Color.white);
                badge.fontStyle = FontStyle.Bold;
                StretchFull(badge.rectTransform, 0f, 0f);
            }

            // Unit Name
            string uName = string.IsNullOrEmpty(def.displayName) ? def.name : def.displayName;
            Text nameText = CreateText("Name", row.transform, uName, 14, TextAnchor.MiddleLeft, Color.white);
            nameText.fontStyle = FontStyle.Bold;
            SetRect(nameText.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(56f, -6f), new Vector2(-64f, 22f));

            // Cost (Coin)
            Text costText = CreateText("Cost", row.transform, def.cost + " Coin", 13, TextAnchor.MiddleLeft, new Color(1f, 0.84f, 0.28f));
            costText.fontStyle = FontStyle.Bold;
            SetRect(costText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(0f, 0f), new Vector2(56f, 6f), new Vector2(-64f, 20f));
        }

        private void BuildBottomRightEndTurn(Transform parent, Action onEndTurn)
        {
            GameObject go = CreateButton("EndTurnBtn", parent, "END TURN (AI)", new Color(0.76f, 0.22f, 0.24f, 0.96f),
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-18f, 18f), new Vector2(188f, 48f),
                onEndTurn);
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.45f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        // -------------------------------------------------------------------------
        // MAIN MENU LOBBY (Roblox Tactical Strategy Lobby)
        // -------------------------------------------------------------------------
        private void BuildMainMenu(Transform parent)
        {
            _mainMenuRoot = new GameObject("MainMenu");
            _mainMenuRoot.transform.SetParent(parent, false);
            StretchFull(_mainMenuRoot.AddComponent<RectTransform>(), 0f, 0f);
            _menuCanvasGroup = _mainMenuRoot.AddComponent<CanvasGroup>();

            GameObject backdrop = CreatePanel("MenuBackdrop", _mainMenuRoot.transform, new Color(0.05f, 0.06f, 0.08f, 0.92f));
            StretchFull(backdrop.GetComponent<RectTransform>(), 0f, 0f);

            // Top Lobby Bar
            GameObject topBar = CreatePanel("MenuTopBar", _mainMenuRoot.transform, new Color(0.11f, 0.13f, 0.16f, 1f));
            SetRect(topBar.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 56f));
            Text gameTitle = CreateText("GameTitle", topBar.transform, "NIC-2  v0.6.1  |  NOOBS IN COMBAT 2", 20, TextAnchor.MiddleLeft, Color.white);
            gameTitle.fontStyle = FontStyle.Bold;
            SetRect(gameTitle.rectTransform, new Vector2(0f, 0f), new Vector2(0.6f, 1f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), Vector2.zero);

            Text resources = CreateText("ResourceReadout", topBar.transform, "GEM 41   |   DANH DỰ 830   |   VÉ 600", 15, TextAnchor.MiddleRight, new Color(1f, 0.80f, 0.28f));
            resources.fontStyle = FontStyle.Bold;
            SetRect(resources.rectTransform, new Vector2(0.5f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-20f, 0f), Vector2.zero);

            // Left Sidebar Navigation
            GameObject nav = CreatePanel("MenuNavigation", _mainMenuRoot.transform, new Color(0.10f, 0.12f, 0.15f, 0.98f));
            SetRect(nav.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(16f, 16f), new Vector2(210f, -86f));
            CreateText("LobbyLabel", nav.transform, "SẢNH CHÍNH", 15, TextAnchor.MiddleLeft, new Color(0.68f, 0.74f, 0.80f)).rectTransform.anchoredPosition = Vector2.zero;
            SetRect(nav.transform.Find("LobbyLabel").GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(14f, -20f), new Vector2(-28f, 28f));

            AddNavButton(nav.transform, "Story Mode", new Color(0.20f, 0.50f, 0.28f, 1f), -56f, () => SetCategory("Chiến dịch"));
            AddNavButton(nav.transform, "Map Thư Mục", new Color(0.18f, 0.40f, 0.65f, 1f), -108f, () => { if (_playMenu != null) _playMenu.OpenMapTab(); });
            AddNavButton(nav.transform, "Phòng (v1.0 PvP)", new Color(0.22f, 0.34f, 0.52f, 1f), -160f, () => { if (_playMenu != null) _playMenu.OpenRoomTab(); });
            AddNavButton(nav.transform, "Loadout / Hồ sơ", new Color(0.24f, 0.27f, 0.33f, 1f), -212f, OpenProfilePanel);
            AddNavButton(nav.transform, "Shop", new Color(0.24f, 0.27f, 0.33f, 1f), -264f, () => SetCategory("Shop (Sắp ra mắt)"));
            AddNavButton(nav.transform, "Setting", new Color(0.24f, 0.27f, 0.33f, 1f), -316f, OpenSettingPanel);
            AddNavButton(nav.transform, "Test Cutscene", new Color(0.48f, 0.24f, 0.62f, 1f), -368f, PlayTestCutscene);

            // Center Missions Grid
            GameObject missions = CreatePanel("MissionPanel", _mainMenuRoot.transform, new Color(0.12f, 0.14f, 0.18f, 0.96f));
            SetRect(missions.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(238f, 16f), new Vector2(-542f, -86f));

            Text mHeader = CreateText("MissionHeader", missions.transform, "CHỌN CHIẾN DỊCH", 22, TextAnchor.MiddleLeft, Color.white);
            mHeader.fontStyle = FontStyle.Bold;
            SetRect(mHeader.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(16f, -22f), new Vector2(-32f, 34f));

            Text mSub = CreateText("MissionSub", missions.transform, "Chọn nhiệm vụ hoặc bấm Map Thư Mục bên trái để tải file map.", 14, TextAnchor.MiddleLeft, new Color(0.75f, 0.78f, 0.82f));
            SetRect(mSub.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(16f, -52f), new Vector2(-32f, 24f));

            AddMissionCard(missions.transform, "TrainingCard", "TRẠI HUẤN LUYỆN", "Cơ bản • Dễ", new Color(0.17f, 0.36f, 0.25f), 0, 0, "Trại huấn luyện", "Làm quen di chuyển, trinh sát và chiến đấu theo lượt.");
            AddMissionCard(missions.transform, "CaptureEnemyBaseCard", "CHIẾM CĂN CỨ ĐỊCH", "Mục tiêu • Dễ", new Color(0.44f, 0.20f, 0.18f), 1, 0, "Chiếm căn cứ địch", "Đưa một đơn vị vào đúng ô căn cứ đỏ để chiếm đóng.");

            // Right Mission Details Panel
            GameObject details = CreatePanel("MissionDetails", _mainMenuRoot.transform, new Color(0.10f, 0.12f, 0.16f, 0.98f));
            SetRect(details.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(-16f, 16f), new Vector2(276f, -86f));

            Text ey = CreateText("DetailEyebrow", details.transform, "NHIỆM VỤ ĐÃ CHỌN", 12, TextAnchor.MiddleLeft, new Color(0.68f, 0.74f, 0.80f));
            SetRect(ey.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(16f, -20f), new Vector2(-32f, 22f));

            _selectedMissionTitle = CreateText("SelectedMissionTitle", details.transform, _currentMission, 20, TextAnchor.UpperLeft, Color.white);
            _selectedMissionTitle.fontStyle = FontStyle.Bold;
            SetRect(_selectedMissionTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(16f, -52f), new Vector2(-32f, 58f));

            _selectedMissionDescription = CreateText("SelectedMissionDescription", details.transform, "Làm quen di chuyển, trinh sát và chiến đấu theo lượt.", 14, TextAnchor.UpperLeft, new Color(0.82f, 0.85f, 0.88f));
            SetRect(_selectedMissionDescription.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(16f, -120f), new Vector2(-32f, 110f));

            Text rewards = CreateText("MissionRewards", details.transform, "PHẦN THƯỞNG DỰ KIẾN\n• 150 Danh dự\n• 25 Vé", 14, TextAnchor.UpperLeft, new Color(1f, 0.80f, 0.28f));
            SetRect(rewards.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(16f, -245f), new Vector2(-32f, 90f));

            _menuFeedback = CreateText("MenuFeedback", details.transform, "Sẵn sàng triển khai.", 13, TextAnchor.MiddleCenter, new Color(0.75f, 0.85f, 0.78f));
            SetRect(_menuFeedback.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 76f), new Vector2(-24f, 26f));

            CreateButton("DeployButton", details.transform, "VÀO PHÒNG CHỜ", new Color(0.18f, 0.62f, 0.28f, 1f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(240f, 48f),
                () =>
                {
                    if (_playMenu != null) _playMenu.OpenRoomWithMission(_currentMission);
                    else StartCoroutine(DeploySelectedMission());
                });
        }

        private void AddNavButton(Transform parent, string label, Color color, float yPos, Action onClick)
        {
            CreateButton("Nav_" + label, parent, label, color,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, yPos), new Vector2(186f, 42f),
                onClick);
        }

        private void AddMissionCard(Transform parent, string objectName, string title, string subtitle, Color color, int col, int row, string mission, string description)
        {
            GameObject card = CreatePanel(objectName, parent, color);
            RectTransform rt = card.GetComponent<RectTransform>();
            float x = col == 0 ? 16f : 360f;
            float y = -94f - row * 124f;
            SetRect(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, y), new Vector2(328f, 110f));

            Button button = card.AddComponent<Button>();
            button.targetGraphic = card.GetComponent<Image>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(Mathf.Min(1f, color.r + 0.12f), Mathf.Min(1f, color.g + 0.12f), Mathf.Min(1f, color.b + 0.12f), 1f);
            button.colors = colors;
            button.onClick.AddListener(() => SelectMission(mission, description));

            Text heading = CreateText("Title", card.transform, title, 16, TextAnchor.MiddleLeft, Color.white);
            heading.fontStyle = FontStyle.Bold;
            SetRect(heading.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(12f, -14f), new Vector2(-24f, 42f));

            Text sub = CreateText("Subtitle", card.transform, subtitle, 13, TextAnchor.MiddleLeft, new Color(0.86f, 0.88f, 0.90f));
            SetRect(sub.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(12f, 16f), new Vector2(-24f, 24f));

            GameObject accent = CreatePanel("AccentLine", card.transform, new Color(0.90f, 0.68f, 0.22f, 1f));
            SetRect(accent.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 4f));
        }

        // -------------------------------------------------------------------------
        // PROFILE & SETTINGS MODALS
        // -------------------------------------------------------------------------
        private void BuildProfilePanel()
        {
            _profileUI = gameObject.AddComponent<SandboxProfileUI>();
            _profileUI.Initialize(_mainMenuRoot.transform, _font, _profileManager, OpenSettingPanel);
        }

        private void BuildSettingPanel()
        {
            _settingPanel = CreatePanel("SettingPanel", _mainMenuRoot.transform, new Color(0.08f, 0.10f, 0.14f, 0.98f));
            SetRect(_settingPanel.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 355f));
            Outline o = _settingPanel.AddComponent<Outline>();
            o.effectColor = new Color(0.32f, 0.58f, 0.88f, 0.55f);
            o.effectDistance = new Vector2(2f, -2f);

            Text title = CreateText("SettingTitle", _settingPanel.transform, "CÀI ĐẶT HỆ THỐNG", 18, TextAnchor.MiddleCenter, Color.white);
            title.fontStyle = FontStyle.Bold;
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(-28f, 30f));

            _qualityStatusText = CreateText("QualityStatus", _settingPanel.transform, "Đồ họa: Optimized (Khuyên dùng)", 14, TextAnchor.MiddleCenter, new Color(0.75f, 0.90f, 0.80f));
            SetRect(_qualityStatusText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(-28f, 26f));

            CreateButton("QualSimple", _settingPanel.transform, "Simple (Nhẹ nhất)", new Color(0.20f, 0.45f, 0.34f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(300f, 36f),
                () => { QualitySettings.SetQualityLevel(0); _qualityStatusText.text = "Đồ họa: Simple (Nhẹ nhất)"; });

            CreateButton("QualOpt", _settingPanel.transform, "Optimized (Chuẩn máy yếu)", new Color(0.18f, 0.46f, 0.68f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -146f), new Vector2(300f, 36f),
                () => { QualitySettings.SetQualityLevel(Mathf.Min(1, QualitySettings.names.Length - 1)); _qualityStatusText.text = "Đồ họa: Optimized"; });

            CreateButton("QualFancy", _settingPanel.transform, "Fancy (Đầy đủ)", new Color(0.42f, 0.32f, 0.56f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -188f), new Vector2(300f, 36f),
                () => { QualitySettings.SetQualityLevel(QualitySettings.names.Length - 1); _qualityStatusText.text = "Đồ họa: Fancy"; });

            GameObject liveVisionBtn = CreateButton("LiveVisionToggleBtn", _settingPanel.transform,
                "Tầm nhìn liên tục khi đi: BẬT", new Color(0.18f, 0.55f, 0.36f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -238f), new Vector2(300f, 38f),
                () =>
                {
                    LiveVisionUpdate = !LiveVisionUpdate;
                    if (_liveVisionBtnLabel != null)
                        _liveVisionBtnLabel.text = LiveVisionUpdate ? "Tầm nhìn liên tục khi đi: BẬT" : "Tầm nhìn liên tục khi đi: TẮT";
                });
            _liveVisionBtnLabel = liveVisionBtn.GetComponentInChildren<Text>();

            CreateButton("CloseSettingBtn", _settingPanel.transform, "ĐÓNG", new Color(0.55f, 0.22f, 0.22f, 1f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(140f, 36f),
                () => _settingPanel.SetActive(false));

            _settingPanel.SetActive(false);
        }

        private void OpenProfilePanel()
        {
            if (_settingPanel != null) _settingPanel.SetActive(false);
            if (_profileUI != null)
            {
                _profileUI.SetProfileManager(_profileManager);
                _profileUI.Open();
            }
        }

        private void OpenSettingPanel()
        {
            if (_profileUI != null) _profileUI.Close();
            if (_settingPanel != null) _settingPanel.SetActive(true);
        }

        private void SetSelectedSquadType(string unitType)
        {
            if (_profileManager == null || _selectedSquadSlot < 0)
            {
                if (_profileManager != null) _profileManager.SetProfileStatus("Chọn một ô đội quân trước.");
                RefreshProfilePanel();
                return;
            }
            _profileManager.SetSquadSlot(_selectedSquadSlot, unitType);
        }

        private void RefreshProfilePanel()
        {
            if (_profileUI != null)
            {
                _profileUI.SetProfileManager(_profileManager);
                _profileUI.Refresh();
            }
        }

        // -------------------------------------------------------------------------
        // RUNTIME UNIT DISPLAY & MENU TRANSITIONS
        // -------------------------------------------------------------------------
        public void ShowUnit(SandboxUnit unit)
        {
            if (_panelRoot == null) return;
            if (_basePanelRoot != null) _basePanelRoot.SetActive(false);

            if (unit == null)
            {
                _portraitUnit = null;
                _panelRoot.SetActive(false);
                SetAttackModeVisual(false, false);
                SetBannerMessage("NIC-2 | Chọn Lính hoặc Căn cứ xanh lá. Giữ chuột phải / WASD xoay & di chuyển camera.");
                return;
            }

            _panelRoot.SetActive(true);
            _portraitUnit = unit;
            _unitTitleText.text = unit.UnitName;

            float hpRatio = Mathf.Clamp01((float)unit.CurrentHp / Mathf.Max(1, unit.MaxHp));
            _hpFill.rectTransform.anchorMax = new Vector2(hpRatio, 1f);
            _hpFill.color = unit.IsWoundedOrPressured ? new Color(0.90f, 0.25f, 0.22f) : new Color(0.22f, 0.78f, 0.35f);
            _hpText.text = string.Format("HP: {0} / {1}", unit.CurrentHp, unit.MaxHp);

            if (unit.IsEnemy)
            {
                _portraitBg.color = new Color(0.55f, 0.16f, 0.16f, 1f);
                _portraitLabel.text = string.Format("ĐỊCH\n[{0} DMG]", unit.AttackDamage);
                _statusText.text = unit.HasAmbushPassive ? "Nội tại: PHỤC KÍCH" : "Địch | AI Tactical";
                _statusText.color = new Color(1f, 0.65f, 0.55f);
            }
            else if (unit.IsWoundedOrPressured)
            {
                _portraitBg.color = new Color(0.55f, 0.18f, 0.18f, 1f);
                _portraitLabel.text = "NOOB\n[ÁP LỰC]";
                _statusText.text = "Trạng thái: Bị thương / Tinh thần yếu";
                _statusText.color = new Color(1f, 0.55f, 0.45f);
            }
            else if (unit.HasRadar)
            {
                _portraitBg.color = new Color(0.20f, 0.66f, 0.88f, 1f);
                _portraitLabel.text = "RADAR\n[HỖ TRỢ]";
                _statusText.text = "Mở tầm nhìn & hỗ trợ pháo";
                _statusText.color = new Color(0.62f, 0.88f, 1f);
            }
            else if (unit.IsArtillery)
            {
                _portraitBg.color = new Color(0.36f, 0.48f, 0.72f, 1f);
                _portraitLabel.text = "PHÁO\n[2-4]";
                _statusText.text = "Cần Radar để bắn tầm xa";
                _statusText.color = new Color(0.72f, 0.82f, 1f);
            }
            else if (unit.IsVehicle)
            {
                _portraitBg.color = new Color(0.55f, 0.42f, 0.18f, 1f);
                _portraitLabel.text = "TANK\n[GIÁP]";
                _statusText.text = "Phương tiện bọc thép";
                _statusText.color = new Color(1f, 0.88f, 0.52f);
            }
            else
            {
                _portraitBg.color = new Color(0.18f, 0.36f, 0.58f, 1f);
                _portraitLabel.text = "NOOB\n[SẴN SÀNG]";
                _statusText.text = "Sẵn sàng chiến đấu";
                _statusText.color = new Color(0.65f, 0.95f, 0.72f);
            }

            if (_playerActionsGroup != null) _playerActionsGroup.SetActive(!unit.IsEnemy);
            if (_farGunButton != null) _farGunButton.SetActive(!unit.IsArtillery);
            if (_artilleryButton != null) _artilleryButton.SetActive(unit.IsArtillery);

            string terrainLabel = "Thường";
            if (unit.CurrentTile != null)
            {
                if (unit.CurrentTile.Terrain == TerrainType.Mountain) terrainLabel = "Núi (-40% ST)";
                else if (unit.CurrentTile.Terrain == TerrainType.Tree) terrainLabel = "Cây (-20% ST)";
                else if (unit.CurrentTile.Terrain == TerrainType.Slope) terrainLabel = "Dốc";
            }

            _statsText.text = string.Format(
                "Morale: {0}% | Ability: {1}%\nTín hiệu: {9}% {10}\nMove: {2}/{3} | Tầm: {7} | ST: {8}\nNội tại: {11}\nVị trí: ({4},{5}) | Địa hình: {6}",
                unit.Morale, unit.CombatAbilityPercent, unit.GetEffectiveMoveRange(), unit.MoveRange,
                unit.CurrentTile != null ? unit.CurrentTile.GridX : 0,
                unit.CurrentTile != null ? unit.CurrentTile.GridZ : 0,
                terrainLabel, unit.VisionRange, unit.AttackDamage,
                Mathf.RoundToInt(unit.SignalPercent),
                unit.IsSignalCommander ? "[CHỈ HUY]" : SignalBar(unit.SignalPercent),
                unit.GetPassiveIconsText()
            );

            _portraitBaseText = _portraitLabel.text;
            if (_portraitIcon != null)
            {
                Texture2D[] frames = unit.IsVehicle ? _vehicleFrames : _infantryFrames;
                if (frames != null && frames.Length > 0)
                {
                    _portraitIcon.texture = frames[0];
                    _portraitIcon.color = Color.white;
                    _portraitIcon.gameObject.SetActive(true);
                    _portraitLabel.text = "";
                }
                else
                {
                    Texture2D customIcon = LoadUnitIconForUnit(unit);
                    if (customIcon != null)
                    {
                        _portraitIcon.texture = customIcon;
                        _portraitIcon.color = Color.white;
                        _portraitIcon.gameObject.SetActive(true);
                        _portraitLabel.text = "";
                    }
                    else
                    {
                        _portraitIcon.gameObject.SetActive(false);
                    }
                }
            }
            SetBannerMessage(unit.RemainingMoves > 0
                ? "Rê chuột lên ô trắng để vẽ mũi tên và click để di chuyển."
                : "Hết lượt đi. Chọn 'Attack' hoặc bấm 'END TURN (AI)'.");
        }

        private void Update()
        {
            if (_portraitUnit != null && _hpFill != null && _hpText != null)
            {
                float hpRatio = Mathf.Clamp01((float)_portraitUnit.CurrentHp / Mathf.Max(1, _portraitUnit.MaxHp));
                _hpFill.rectTransform.anchorMax = new Vector2(hpRatio, 1f);
                _hpText.text = string.Format("HP: {0} / {1}", _portraitUnit.CurrentHp, _portraitUnit.MaxHp);
            }
            RefreshProfilePanel();

            bool noSignal = _portraitUnit != null && !_portraitUnit.IsSignalCommander && _portraitUnit.SignalPercent <= 0f;
            bool hasIconTex = _portraitIcon != null && _portraitIcon.gameObject.activeSelf && _portraitIcon.texture != null;
            if (hasIconTex && _portraitUnit != null)
            {
                Texture2D[] frames = _portraitUnit.IsVehicle ? _vehicleFrames : _infantryFrames;
                if (frames != null && frames.Length > 1)
                {
                    int frameIdx = Mathf.FloorToInt(Time.unscaledTime * 24f) % frames.Length;
                    _portraitIcon.texture = frames[frameIdx];
                }

                RectTransform iconRt = _portraitIcon.rectTransform;
                iconRt.anchoredPosition = Vector2.zero;
                iconRt.localRotation = Quaternion.identity;
                iconRt.localScale = Vector3.one;
            }
            if (noSignal)
            {
                _portraitLabel.text = "KHÔNG\nTÍN HIỆU";
                _portraitLabel.color = new Color(0.72f, 0.74f, 0.77f);
                _portraitBg.color = new Color(0.28f, 0.30f, 0.33f, 1f);
                if (hasIconTex) _portraitIcon.color = new Color(0.25f, 0.25f, 0.25f, 0.85f);
                _hpFill.color = new Color(0.48f, 0.50f, 0.53f, 1f);
                _hpText.text = "KHÔNG TÍN HIỆU";
            }
            else if (_portraitUnit != null && !_portraitUnit.IsSignalCommander && _portraitUnit.SignalPercent < 60f && _portraitLabel != null)
            {
                bool glitch = Mathf.Sin(Time.unscaledTime * (12f + (60f - _portraitUnit.SignalPercent) * 0.25f)) > 0.25f;
                _portraitLabel.text = glitch ? "NO SIGNAL" : (hasIconTex ? "" : _portraitBaseText);
                _portraitLabel.color = Color.white;
                if (hasIconTex) _portraitIcon.color = glitch ? new Color(0.35f, 0.85f, 0.95f, 0.75f) : Color.white;
                _portraitBg.color = glitch ? new Color(0.12f, 0.78f, 0.90f, 1f) : new Color(0.12f, 0.16f, 0.24f, 1f);
            }
            else if (_portraitUnit != null)
            {
                _portraitLabel.color = Color.white;
                if (hasIconTex)
                {
                    _portraitLabel.text = "";
                    _portraitIcon.color = Color.white;
                }
            }

            if (Input.GetKeyDown(KeyCode.Escape) && _mainMenuRoot != null)
            {
                SetMenuVisible(!_isMenuVisible);
            }
        }

        private string SignalBar(float percent)
        {
            int filled = Mathf.RoundToInt(Mathf.Clamp01(percent / 100f) * 8f);
            return "[" + new string('|', filled) + new string('.', 8 - filled) + "]";
        }

        private Texture2D[] LoadPortraitFrames(string folder, string prefix)
        {
            Texture2D[] all = Resources.LoadAll<Texture2D>(folder);
            if (all == null || all.Length == 0) return new Texture2D[0];
            System.Collections.Generic.List<Texture2D> matched = new System.Collections.Generic.List<Texture2D>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    matched.Add(all[i]);
            }
            matched.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return matched.ToArray();
        }

        private Texture2D LoadUnitIconForUnit(SandboxUnit unit)
        {
            if (unit == null) return null;
            string n = unit.UnitName ?? "";
            string key = null;
            if (unit.HasRadar || n.IndexOf("Radar", StringComparison.OrdinalIgnoreCase) >= 0) key = "radar";
            else if (unit.IsArtillery || n.IndexOf("pháo", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("artillery", StringComparison.OrdinalIgnoreCase) >= 0) key = "artillery";
            else if (n.IndexOf("Halftrack", StringComparison.OrdinalIgnoreCase) >= 0) key = "halftrack";
            else if (n.IndexOf("Trinh sát", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("recon", StringComparison.OrdinalIgnoreCase) >= 0) key = "recon";
            else if (n.IndexOf("Cung cấp", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("supply", StringComparison.OrdinalIgnoreCase) >= 0) key = "supply";
            else if (n.IndexOf("Tank", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Xe tăng", StringComparison.OrdinalIgnoreCase) >= 0) key = "tank";
            else if (n.IndexOf("toàn diện", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("allrounder", StringComparison.OrdinalIgnoreCase) >= 0) key = "allrounder";

            if (!string.IsNullOrEmpty(key))
            {
                Texture2D exact = Resources.Load<Texture2D>("UnitIcons/unit_" + key);
                if (exact != null) return exact;
            }
            return null;
        }

        private IEnumerator DeploySelectedMission()
        {
            if (_loadingOverlay != null) _loadingOverlay.SetActive(true);
            yield return new WaitForSecondsRealtime(0.5f);
            if (_onDeployMission != null) _onDeployMission(_currentMission);
            if (_loadingOverlay != null) _loadingOverlay.SetActive(false);
            SetMenuVisible(false);
        }

        private void SetMenuVisible(bool visible)
        {
            if (_mainMenuRoot == null || _gameHudRoot == null) return;
            _isMenuVisible = visible;
            if (_menuTransition != null) StopCoroutine(_menuTransition);
            if (visible)
            {
                _mainMenuRoot.SetActive(true);
                _gameHudRoot.SetActive(false);
                _menuCanvasGroup.blocksRaycasts = true;
                _menuCanvasGroup.interactable = true;
            }
            _menuTransition = StartCoroutine(AnimateMenu(visible));
        }

        private IEnumerator AnimateMenu(bool visible)
        {
            float startAlpha = _menuCanvasGroup.alpha;
            float endAlpha = visible ? 1f : 0f;
            float elapsed = 0f;
            const float duration = 0.18f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                _menuCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            _menuCanvasGroup.alpha = endAlpha;
            if (!visible)
            {
                _menuCanvasGroup.blocksRaycasts = false;
                _menuCanvasGroup.interactable = false;
                _mainMenuRoot.SetActive(false);
                _gameHudRoot.SetActive(true);
            }
            _menuTransition = null;
        }

        private void SelectMission(string mission, string description)
        {
            _currentMission = mission;
            if (_selectedMissionTitle != null) _selectedMissionTitle.text = mission;
            if (_selectedMissionDescription != null) _selectedMissionDescription.text = description;
            if (_menuFeedback != null) _menuFeedback.text = "Đã chọn: " + mission;
        }

        private void SetCategory(string category)
        {
            if (_menuFeedback != null)
            {
                _menuFeedback.text = category == "Chiến dịch" ? "Sẵn sàng triển khai." : category;
            }
        }

        // -------------------------------------------------------------------------
        // UI PRIMITIVE HELPERS
        // -------------------------------------------------------------------------
        private GameObject CreatePanel(string objName, Transform parent, Color color)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>().color = color;
            return go;
        }

        private Text CreateText(string objName, Transform parent, string content, int fontSize, TextAnchor alignment, Color color)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.font = _font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private GameObject CreateLeftButton(string objName, Transform parent, string label, Color bgColor, float yPos, Action onClick)
        {
            return CreateButton(objName, parent, label, bgColor,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, yPos), new Vector2(-24f, 32f), onClick);
        }

        private GameObject CreateButton(string objName, Transform parent, string label, Color bgColor,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, Action onClick)
        {
            GameObject go = CreatePanel(objName, parent, bgColor);
            SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, pivot, pos, size);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            ColorBlock cb = btn.colors;
            cb.highlightedColor = new Color(Mathf.Min(1f, bgColor.r + 0.12f), Mathf.Min(1f, bgColor.g + 0.12f), Mathf.Min(1f, bgColor.b + 0.12f), 1f);
            btn.colors = cb;
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            Text txt = CreateText("Label", go.transform, label, 13, TextAnchor.MiddleCenter, Color.white);
            txt.fontStyle = FontStyle.Bold;
            StretchFull(txt.rectTransform, 6f, 2f);
            return go;
        }

        private void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
        }

        private void StretchFull(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }
    }
}
