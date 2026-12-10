using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace NIC2.Prototype
{
    /// <summary>
    /// Roblox-inspired left-side unit information panel and sandbox test controls.
    /// Built purely via Unity UI at runtime with zero external asset dependencies.
    /// </summary>
    public class SandboxUI : MonoBehaviour
    {
        private GameObject _panelRoot;
        private GameObject _basePanelRoot;
        private GameObject _playerActionsGroup;
        private GameObject _weaponMenuGroup;
        private Text _attackBtnLabel;
        private Image _attackBtnImage;
        private Text _coinText;
        private Image _portraitBg;
        private Text _portraitLabel;
        private Text _unitTitleText;
        private Text _statusText;
        private Image _hpFill;
        private Text _hpText;
        private Text _statsText;
        private Text _hintText;
        private GameObject _mainMenuRoot;
        private GameObject _gameHudRoot;
        private CanvasGroup _menuCanvasGroup;
        private Coroutine _menuTransition;
        private bool _isMenuVisible = true;
        private Text _selectedMissionTitle;
        private Text _selectedMissionDescription;
        private Text _menuFeedback;
        private string _currentMission = "Trại huấn luyện";

        private Font _font;

        public void Initialize(
            Action onResetTurn,
            Action onToggleLowHp,
            Action onResetPosition,
            Action onEndTurn,
            Action onToggleAttackMode,
            Action onSelectNearGun,
            Action onSelectFarGun,
            Action onProduceUnit)
        {
            _font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            GameObject canvasObj = new GameObject("SandboxCanvas");
            canvasObj.transform.SetParent(transform, false);

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            _gameHudRoot = new GameObject("GameHUD");
            _gameHudRoot.transform.SetParent(canvasObj.transform, false);
            StretchFull(_gameHudRoot.AddComponent<RectTransform>(), 0f, 0f);
            BuildTopBanner(_gameHudRoot.transform);
            BuildCoinBadge(_gameHudRoot.transform);
            BuildLeftUnitPanel(_gameHudRoot.transform, onResetTurn, onToggleLowHp, onResetPosition, onToggleAttackMode, onSelectNearGun, onSelectFarGun);
            BuildBasePanel(_gameHudRoot.transform, onProduceUnit);
            BuildBottomRightEndTurn(_gameHudRoot.transform, onEndTurn);
            SetCoins(0);
            ShowUnit(null);
            BuildMainMenu(canvasObj.transform);
            _gameHudRoot.SetActive(false);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && _mainMenuRoot != null)
            {
                SetMenuVisible(!_isMenuVisible);
            }
        }

        public void SetCoins(int coins)
        {
            if (_coinText != null)
            {
                _coinText.text = string.Format("{0} Coin (+110)", coins);
            }
        }

        public void ShowBasePanel()
        {
            if (_panelRoot != null) _panelRoot.SetActive(false);
            if (_basePanelRoot != null) _basePanelRoot.SetActive(true);
            SetBannerMessage("Base selected. Deploy a Lính toàn diện unit for 100 coins.");
        }

        public void SetAttackModeVisual(bool inAttackMode, bool showWeaponChoices)
        {
            if (_weaponMenuGroup != null)
            {
                _weaponMenuGroup.SetActive(showWeaponChoices);
            }
            if (_attackBtnLabel != null)
            {
                _attackBtnLabel.text = inAttackMode ? "Out Attack" : "Attack (Weapons)";
            }
            if (_attackBtnImage != null)
            {
                _attackBtnImage.color = inAttackMode
                    ? new Color(0.85f, 0.25f, 0.22f, 1f)
                    : new Color(0.80f, 0.45f, 0.15f, 1f);
            }
        }

        public void SetBannerMessage(string message)
        {
            if (_hintText != null)
            {
                _hintText.text = message;
            }
        }

        private void BuildMainMenu(Transform parent)
        {
            // Direction: a compact military strategy lobby, using the references' charcoal panels,
            // white typography, muted map backdrop, and green/yellow action colors.
            _mainMenuRoot = new GameObject("MainMenu");
            _mainMenuRoot.transform.SetParent(parent, false);
            StretchFull(_mainMenuRoot.AddComponent<RectTransform>(), 0f, 0f);
            _menuCanvasGroup = _mainMenuRoot.AddComponent<CanvasGroup>();

            GameObject backdrop = CreatePanel("MenuBackdrop", _mainMenuRoot.transform, new Color(0.04f, 0.05f, 0.06f, 0.84f));
            StretchFull(backdrop.GetComponent<RectTransform>(), 0f, 0f);

            GameObject topBar = CreatePanel("MenuTopBar", _mainMenuRoot.transform, new Color(0.12f, 0.13f, 0.15f, 0.98f));
            SetRect(topBar.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 62f));
            Text gameTitle = CreateText("GameTitle", topBar.transform, "NIC-2  |  NHỮNG KẺ MỚI CHƠI TRONG CHIẾN ĐẤU", 21, TextAnchor.MiddleLeft, Color.white);
            gameTitle.fontStyle = FontStyle.Bold;
            SetRect(gameTitle.rectTransform, new Vector2(0f, 0f), new Vector2(0.72f, 1f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), Vector2.zero);

            Text resources = CreateText("ResourceReadout", topBar.transform, "GEM 41     DANH DỰ 830     VÉ 600", 17, TextAnchor.MiddleRight, new Color(1f, 0.78f, 0.22f));
            resources.fontStyle = FontStyle.Bold;
            SetRect(resources.rectTransform, new Vector2(0.72f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-22f, 0f), Vector2.zero);

            GameObject nav = CreatePanel("MenuNavigation", _mainMenuRoot.transform, new Color(0.10f, 0.11f, 0.13f, 0.94f));
            SetRect(nav.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(18f, 18f), new Vector2(204f, -82f));
            AddMenuLabel("LobbyLabel", nav.transform, "SẢNH CHÍNH", 17, TextAnchor.MiddleLeft, new Color(0.72f, 0.76f, 0.80f), new Vector2(14f, -16f), new Vector2(174f, 36f));
            AddMenuButton("CampaignNav", nav.transform, "01   Chiến dịch", new Color(0.22f, 0.48f, 0.27f), new Vector2(12f, -62f), new Vector2(180f, 46f), () => SetCategory("Chiến dịch"));
            AddMenuButton("PvpNav", nav.transform, "02   Trận PvP", new Color(0.20f, 0.21f, 0.24f), new Vector2(12f, -116f), new Vector2(180f, 46f), () => SetCategory("Trận PvP"));
            AddMenuButton("CommunityNav", nav.transform, "03   Cộng đồng", new Color(0.20f, 0.21f, 0.24f), new Vector2(12f, -170f), new Vector2(180f, 46f), () => SetCategory("Cộng đồng"));
            AddMenuButton("WorkshopNav", nav.transform, "04   Thử nghiệm", new Color(0.20f, 0.21f, 0.24f), new Vector2(12f, -224f), new Vector2(180f, 46f), () => SetCategory("Thử nghiệm"));
            AddMenuButton("LoadoutNav", nav.transform, "05   Quân đội", new Color(0.20f, 0.21f, 0.24f), new Vector2(12f, -278f), new Vector2(180f, 46f), () => SetCategory("Quân đội"));
            AddMenuButton("ProfileNav", nav.transform, "06   Hồ sơ", new Color(0.20f, 0.21f, 0.24f), new Vector2(12f, -332f), new Vector2(180f, 46f), () => SetCategory("Hồ sơ"));
            AddMenuLabel("NavHint", nav.transform, "Sẵn sàng triển khai\n\nĐiểm danh dự: 830\nVé khởi đầu: 600", 14, TextAnchor.UpperLeft, new Color(0.74f, 0.77f, 0.80f), new Vector2(14f, -408f), new Vector2(174f, 110f));

            GameObject missions = CreatePanel("MissionPanel", _mainMenuRoot.transform, new Color(0.13f, 0.14f, 0.16f, 0.96f));
            SetRect(missions.GetComponent<RectTransform>(), new Vector2(0.19f, 0.05f), new Vector2(0.76f, 0.91f), new Vector2(0f, 0f), new Vector2(12f, 8f), Vector2.zero);
            AddMenuLabel("MissionHeader", missions.transform, "CHỌN CHIẾN DỊCH", 25, TextAnchor.MiddleLeft, Color.white, new Vector2(16f, -14f), new Vector2(680f, 42f));
            AddMenuLabel("MissionSubheader", missions.transform, "Chọn một chiến trường để xem mục tiêu và triển khai.", 15, TextAnchor.MiddleLeft, new Color(0.75f, 0.77f, 0.80f), new Vector2(16f, -56f), new Vector2(680f, 28f));

            AddMissionCard(missions.transform, "TrainingCard", "TRẠI HUẤN LUYỆN", "Điều khiển cơ bản  •  Dễ", new Color(0.17f, 0.34f, 0.24f), new Vector2(14f, -98f), "Trại huấn luyện", "Làm quen với di chuyển, trinh sát và chiến đấu theo lượt.");
            AddMissionCard(missions.transform, "GuestRisingCard", "CUỘC NỔI DẬY CỦA KHÁCH MỜI", "Phòng thủ  •  Trung bình", new Color(0.30f, 0.25f, 0.16f), new Vector2(356f, -98f), "Cuộc nổi dậy của khách mời", "Giữ vững căn cứ trước các đợt tấn công liên tiếp.");
            AddMissionCard(missions.transform, "NorthAfricaCard", "BẮC PHI", "Chiến dịch  •  Trung bình", new Color(0.28f, 0.23f, 0.17f), new Vector2(14f, -228f), "Bắc Phi", "Đưa lực lượng vượt địa hình mở và kiểm soát tuyến tiếp tế.");
            AddMissionCard(missions.transform, "GuestWarCard", "CUỘC CHIẾN KHÁCH MỜI", "Chiến dịch  •  Khó", new Color(0.28f, 0.19f, 0.19f), new Vector2(356f, -228f), "Cuộc chiến khách mời", "Đối đầu lực lượng đông đảo trong trận đánh kéo dài.");
            AddMissionCard(missions.transform, "FamilyCard", "SỰ ĐIÊN RỒ TẠI GIA ĐÌNH", "Nhiệm vụ đặc biệt  •  Trung bình", new Color(0.21f, 0.24f, 0.31f), new Vector2(14f, -358f), "Sự điên rồ tại gia đình", "Bảo vệ khu dân cư và hoàn thành mục tiêu trong một lượt.");
            AddMissionCard(missions.transform, "WesternFrontCard", "MẶT TRẬN PHÍA TÂY", "Chiến dịch  •  Khó", new Color(0.29f, 0.19f, 0.20f), new Vector2(356f, -358f), "Mặt trận phía Tây", "Chiến trường rộng, nhiều chướng ngại và hỏa lực mạnh.");

            GameObject details = CreatePanel("MissionDetails", _mainMenuRoot.transform, new Color(0.12f, 0.13f, 0.15f, 0.98f));
            SetRect(details.GetComponent<RectTransform>(), new Vector2(0.77f, 0.05f), new Vector2(0.99f, 0.91f), new Vector2(0f, 0f), new Vector2(8f, 8f), Vector2.zero);
            AddMenuLabel("DetailEyebrow", details.transform, "NHIỆM VỤ ĐÃ CHỌN", 13, TextAnchor.MiddleLeft, new Color(0.68f, 0.73f, 0.77f), new Vector2(16f, -16f), new Vector2(240f, 28f));
            _selectedMissionTitle = AddMenuLabel("SelectedMissionTitle", details.transform, _currentMission, 22, TextAnchor.UpperLeft, Color.white, new Vector2(16f, -52f), new Vector2(238f, 72f));
            _selectedMissionTitle.fontStyle = FontStyle.Bold;
            _selectedMissionDescription = AddMenuLabel("SelectedMissionDescription", details.transform, "Làm quen với di chuyển, trinh sát và chiến đấu theo lượt.", 15, TextAnchor.UpperLeft, new Color(0.82f, 0.84f, 0.87f), new Vector2(16f, -132f), new Vector2(238f, 112f));
            AddMenuLabel("MissionRewards", details.transform, "ĐỘ KHÓ     DỄ\n\nPHẦN THƯỞNG\n150 danh dự\n25 vé", 15, TextAnchor.UpperLeft, new Color(1f, 0.79f, 0.26f), new Vector2(16f, -262f), new Vector2(238f, 130f));
            _menuFeedback = AddMenuLabel("MenuFeedback", details.transform, "Sẵn sàng triển khai.", 13, TextAnchor.MiddleCenter, new Color(0.76f, 0.82f, 0.76f), new Vector2(14f, -505f), new Vector2(242f, 32f));

            AddMenuButton("DeployButton", details.transform, "VÀO TRẬN", new Color(0.20f, 0.62f, 0.29f), new Vector2(16f, -548f), new Vector2(238f, 48f), () => SetMenuVisible(false));
            AddMenuButton("MenuButton", _gameHudRoot.transform, "MENU", new Color(0.12f, 0.13f, 0.15f, 0.94f), new Vector2(-22f, -60f), new Vector2(132f, 36f), () => SetMenuVisible(true), true);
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
            RectTransform rect = _mainMenuRoot.GetComponent<RectTransform>();
            float startAlpha = _menuCanvasGroup.alpha;
            float endAlpha = visible ? 1f : 0f;
            float startOffset = rect.anchoredPosition.y;
            float endOffset = visible ? 0f : -14f;
            float elapsed = 0f;
            const float duration = 0.22f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                _menuCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, t);
                rect.anchoredPosition = new Vector2(0f, Mathf.Lerp(startOffset, endOffset, t));
                yield return null;
            }

            _menuCanvasGroup.alpha = endAlpha;
            rect.anchoredPosition = new Vector2(0f, endOffset);
            if (!visible)
            {
                _menuCanvasGroup.blocksRaycasts = false;
                _menuCanvasGroup.interactable = false;
                _mainMenuRoot.SetActive(false);
                _gameHudRoot.SetActive(true);
            }
            _menuTransition = null;
        }

        private void AddMissionCard(Transform parent, string objectName, string title, string subtitle, Color color, Vector2 position, string mission, string description)
        {
            GameObject card = CreatePanel(objectName, parent, color);
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), position, new Vector2(324f, 112f));
            Button button = card.AddComponent<Button>();
            button.targetGraphic = card.GetComponent<Image>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(Mathf.Min(1f, color.r + 0.12f), Mathf.Min(1f, color.g + 0.12f), Mathf.Min(1f, color.b + 0.12f), 1f);
            colors.pressedColor = new Color(color.r * 0.8f, color.g * 0.8f, color.b * 0.8f, 1f);
            button.colors = colors;
            button.onClick.AddListener(() => SelectMission(mission, description));
            Text heading = AddMenuLabel("Title", card.transform, title, 17, TextAnchor.MiddleLeft, Color.white, new Vector2(12f, -10f), new Vector2(300f, 54f));
            heading.fontStyle = FontStyle.Bold;
            AddMenuLabel("Subtitle", card.transform, subtitle, 14, TextAnchor.MiddleLeft, new Color(0.85f, 0.87f, 0.89f), new Vector2(12f, -68f), new Vector2(300f, 28f));
            GameObject accent = CreatePanel("AccentLine", card.transform, new Color(0.82f, 0.62f, 0.20f, 1f));
            SetRect(accent.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(0f, 4f));
        }

        private void SelectMission(string mission, string description)
        {
            _currentMission = mission;
            if (_selectedMissionTitle != null) _selectedMissionTitle.text = mission;
            if (_selectedMissionDescription != null) _selectedMissionDescription.text = description;
            if (_menuFeedback != null) _menuFeedback.text = "Đã chọn chiến dịch.";
        }

        private void SetCategory(string category)
        {
            if (_menuFeedback != null)
            {
                _menuFeedback.text = category == "Chiến dịch"
                    ? "Sẵn sàng triển khai."
                    : category + " đang được chuẩn bị.";
            }
        }

        private Text AddMenuLabel(string name, Transform parent, string value, int size, TextAnchor alignment, Color color, Vector2 position, Vector2 dimensions)
        {
            Text label = CreateText(name, parent, value, size, alignment, color);
            SetRect(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), position, dimensions);
            return label;
        }

        private GameObject AddMenuButton(string name, Transform parent, string label, Color color, Vector2 position, Vector2 dimensions, Action onClick, bool bottomRight = false)
        {
            GameObject buttonObject = CreatePanel(name, parent, color);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            if (bottomRight)
            {
                SetRect(rect, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), position, dimensions);
            }
            else
            {
                SetRect(rect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), position, dimensions);
            }
            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            button.onClick.AddListener(() => onClick());
            Text text = CreateText("Label", buttonObject.transform, label, 15, TextAnchor.MiddleCenter, Color.white);
            text.fontStyle = FontStyle.Bold;
            StretchFull(text.rectTransform, 6f, 2f);
            return buttonObject;
        }

        public void ShowUnit(SandboxUnit unit)
        {
            if (_panelRoot == null) return;

            if (_basePanelRoot != null) _basePanelRoot.SetActive(false);
            if (unit == null)
            {
                _panelRoot.SetActive(false);
                SetAttackModeVisual(false, false);
                _hintText.text = "NIC-2 SANDBOX | Click Unit or Green Base. Right-drag/WASD to move camera.";
                return;
            }

            _panelRoot.SetActive(true);
            _unitTitleText.text = unit.UnitName;

            float hpRatio = Mathf.Clamp01((float)unit.CurrentHp / unit.MaxHp);
            _hpFill.rectTransform.anchorMax = new Vector2(hpRatio, 1f);
            _hpFill.color = unit.IsWoundedOrPressured
                ? new Color(0.90f, 0.25f, 0.22f)
                : new Color(0.22f, 0.78f, 0.35f);

            _hpText.text = string.Format("HP: {0} / {1}", unit.CurrentHp, unit.MaxHp);

            if (unit.IsEnemy)
            {
                _portraitBg.color = new Color(0.55f, 0.16f, 0.16f, 1f);
                _portraitLabel.text = "GUEST AI\n[0 DMG]";
                _statusText.text = "Status: Enemy AI (0 Damage)";
                _statusText.color = new Color(1f, 0.65f, 0.55f);
            }
            else if (unit.IsWoundedOrPressured)
            {
                _portraitBg.color = new Color(0.55f, 0.18f, 0.18f, 1f);
                _portraitLabel.text = "NOOB\n[PRESSURED]";
                _statusText.text = "Status: Wounded / Low Morale (<50%)";
                _statusText.color = new Color(1f, 0.55f, 0.45f);
            }
            else
            {
                _portraitBg.color = new Color(0.18f, 0.36f, 0.58f, 1f);
                _portraitLabel.text = "NOOB\n[READY]";
                _statusText.text = "Status: Combat Ready";
                _statusText.color = new Color(0.65f, 0.95f, 0.72f);
            }

            if (_playerActionsGroup != null)
            {
                _playerActionsGroup.SetActive(!unit.IsEnemy);
            }

            string terrainLabel = "Normal";
            if (unit.CurrentTile != null)
            {
                if (unit.CurrentTile.Terrain == TerrainType.Mountain) terrainLabel = "Mountain (-40% DMG, 1 Move)";
                else if (unit.CurrentTile.Terrain == TerrainType.Tree) terrainLabel = "Tree (-20% DMG)";
            }

            _statsText.text = string.Format(
                "Morale: {0}% | Ability: {1}%\nMove: {2}/{3} | Vision: {7}\nPos: ({4},{5}) | Terrain: {6}",
                unit.Morale,
                unit.CombatAbilityPercent,
                unit.GetEffectiveMoveRange(),
                unit.MoveRange,
                unit.CurrentTile != null ? unit.CurrentTile.GridX : 0,
                unit.CurrentTile != null ? unit.CurrentTile.GridZ : 0,
                terrainLabel,
                unit.VisionRange
            );

            _hintText.text = unit.RemainingMoves > 0
                ? "Blue tiles show vision; cover blocks sight. Click a white tile to move."
                : "No moves left this turn. Press 'Reset Turn' in the left panel.";
        }

        private void BuildTopBanner(Transform parent)
        {
            GameObject banner = CreatePanel("TopBanner", parent, new Color(0.08f, 0.10f, 0.13f, 0.82f));
            RectTransform rt = banner.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0f, 42f);
            rt.anchoredPosition = Vector2.zero;

            _hintText = CreateText("HintText", banner.transform, "", 16, TextAnchor.MiddleCenter, Color.white);
            StretchFull(_hintText.rectTransform, 12f, 4f);
        }

        private void BuildCoinBadge(Transform parent)
        {
            GameObject badge = CreatePanel("CoinBadge", parent, new Color(0.10f, 0.14f, 0.10f, 0.90f));
            RectTransform rt = badge.GetComponent<RectTransform>();
            SetRect(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -52f), new Vector2(210f, 36f));

            Outline outline = badge.AddComponent<Outline>();
            outline.effectColor = new Color(0.95f, 0.80f, 0.25f, 0.75f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            _coinText = CreateText("CoinText", badge.transform, "0 Coin (+110)", 16, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.35f));
            _coinText.fontStyle = FontStyle.Bold;
            StretchFull(_coinText.rectTransform, 6f, 2f);
        }

        private void BuildBasePanel(Transform parent, Action onProduceUnit)
        {
            _basePanelRoot = CreatePanel("BasePanel", parent, new Color(0.10f, 0.14f, 0.12f, 0.90f));
            RectTransform rt = _basePanelRoot.GetComponent<RectTransform>();
            SetRect(rt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, -10f), new Vector2(280f, 180f));

            Outline outline = _basePanelRoot.AddComponent<Outline>();
            outline.effectColor = new Color(0.25f, 0.85f, 0.35f, 0.65f);
            outline.effectDistance = new Vector2(2f, -2f);

            Text title = CreateText("BaseTitle", _basePanelRoot.transform, "Noob Base (Production)", 18, TextAnchor.MiddleLeft, Color.white);
            title.fontStyle = FontStyle.Bold;
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(14f, -16f), new Vector2(-28f, 28f));

            Text desc = CreateText("BaseDesc", _basePanelRoot.transform, "Produce units to deploy on an adjacent tile.", 14, TextAnchor.UpperLeft, new Color(0.85f, 0.92f, 0.85f));
            SetRect(desc.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(14f, -52f), new Vector2(-28f, 44f));

            CreateButton("ProduceUnitBtn", _basePanelRoot.transform, "Produce Lính toàn diện (100 Coin)", new Color(0.18f, 0.62f, 0.28f, 1f), -114f, onProduceUnit);
            _basePanelRoot.SetActive(false);
        }

        private void BuildLeftUnitPanel(
            Transform parent,
            Action onResetTurn,
            Action onToggleLowHp,
            Action onResetPosition,
            Action onToggleAttackMode,
            Action onSelectNearGun,
            Action onSelectFarGun)
        {
            // Roblox-inspired crisp dark slate panel on the left side.
            _panelRoot = CreatePanel("UnitInfoPanel", parent, new Color(0.10f, 0.12f, 0.16f, 0.88f));
            RectTransform rt = _panelRoot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(280f, 510f);
            rt.anchoredPosition = new Vector2(18f, -22f);

            Outline outline = _panelRoot.AddComponent<Outline>();
            outline.effectColor = new Color(0.85f, 0.88f, 0.92f, 0.45f);
            outline.effectDistance = new Vector2(2f, -2f);

            // Header badge
            _unitTitleText = CreateText("UnitTitle", _panelRoot.transform, "Lính toàn diện", 18, TextAnchor.MiddleLeft, Color.white);
            _unitTitleText.fontStyle = FontStyle.Bold;
            SetRect(_unitTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(14f, -12f), new Vector2(-28f, 28f));

            // Portrait box
            GameObject portraitObj = CreatePanel("PortraitBox", _panelRoot.transform, new Color(0.18f, 0.36f, 0.58f, 1f));
            _portraitBg = portraitObj.GetComponent<Image>();
            SetRect(portraitObj.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -48f), new Vector2(96f, 96f));
            _portraitLabel = CreateText("PortraitLabel", portraitObj.transform, "NOOB", 14, TextAnchor.MiddleCenter, Color.white);
            _portraitLabel.fontStyle = FontStyle.Bold;
            StretchFull(_portraitLabel.rectTransform, 4f, 4f);

            // Status next to portrait
            _statusText = CreateText("StatusText", _panelRoot.transform, "Status: Ready", 14, TextAnchor.UpperLeft, Color.white);
            SetRect(_statusText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(120f, -52f), new Vector2(-134f, 56f));

            // HP Bar background
            GameObject hpBg = CreatePanel("HpBarBg", _panelRoot.transform, new Color(0.22f, 0.22f, 0.25f, 1f));
            SetRect(hpBg.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -156f), new Vector2(-28f, 24f));

            GameObject hpFillObj = CreatePanel("HpFill", hpBg.transform, new Color(0.22f, 0.78f, 0.35f, 1f));
            _hpFill = hpFillObj.GetComponent<Image>();
            RectTransform fillRt = _hpFill.rectTransform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;

            _hpText = CreateText("HpText", hpBg.transform, "HP: 100 / 100", 13, TextAnchor.MiddleCenter, Color.white);
            _hpText.fontStyle = FontStyle.Bold;
            StretchFull(_hpText.rectTransform, 4f, 0f);

            // Stats block
            _statsText = CreateText("StatsText", _panelRoot.transform, "", 15, TextAnchor.UpperLeft, new Color(0.90f, 0.93f, 0.96f));
            SetRect(_statsText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(-28f, 100f));

            // Touch-friendly action buttons (only for player unit)
            _playerActionsGroup = new GameObject("PlayerActions");
            _playerActionsGroup.transform.SetParent(_panelRoot.transform, false);
            StretchFull(_playerActionsGroup.AddComponent<RectTransform>(), 0f, 0f);

            GameObject atkBtnObj = CreateButton("AttackModeBtn", _playerActionsGroup.transform, "Attack (Weapons)", new Color(0.80f, 0.45f, 0.15f, 1f), -292f, onToggleAttackMode);
            _attackBtnImage = atkBtnObj.GetComponent<Image>();
            _attackBtnLabel = atkBtnObj.GetComponentInChildren<Text>();

            _weaponMenuGroup = new GameObject("WeaponMenu");
            _weaponMenuGroup.transform.SetParent(_playerActionsGroup.transform, false);
            StretchFull(_weaponMenuGroup.AddComponent<RectTransform>(), 0f, 0f);
            CreateButton("NearGunBtn", _weaponMenuGroup.transform, "Near Gun (Range 1, 30 DMG)", new Color(0.62f, 0.25f, 0.22f, 1f), -330f, onSelectNearGun);
            CreateButton("FarGunBtn", _weaponMenuGroup.transform, "Far Gun (Range 4, 20 DMG)", new Color(0.55f, 0.22f, 0.42f, 1f), -368f, onSelectFarGun);
            _weaponMenuGroup.SetActive(false);

            CreateButton("ResetTurnBtn", _playerActionsGroup.transform, "Reset Turn (Moves)", new Color(0.18f, 0.52f, 0.85f, 1f), -410f, onResetTurn);
            CreateButton("ToggleHpBtn", _playerActionsGroup.transform, "Test <50% HP State", new Color(0.45f, 0.36f, 0.22f, 1f), -448f, onToggleLowHp);
            CreateButton("ResetPosBtn", _playerActionsGroup.transform, "Reset Unit Position", new Color(0.32f, 0.36f, 0.42f, 1f), -486f, onResetPosition);
        }

        private void BuildBottomRightEndTurn(Transform parent, Action onEndTurn)
        {
            GameObject go = CreatePanel("EndTurnBtn", parent, new Color(0.75f, 0.22f, 0.24f, 0.95f));
            RectTransform rt = go.GetComponent<RectTransform>();
            SetRect(rt, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-22f, 22f), new Vector2(190f, 48f));

            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.45f);
            outline.effectDistance = new Vector2(2f, -2f);

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            if (onEndTurn != null)
            {
                btn.onClick.AddListener(() => onEndTurn());
            }

            Text txt = CreateText("Label", go.transform, "END TURN (AI)", 16, TextAnchor.MiddleCenter, Color.white);
            txt.fontStyle = FontStyle.Bold;
            StretchFull(txt.rectTransform, 8f, 4f);
        }

        private GameObject CreatePanel(string objName, Transform parent, Color color)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = color;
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

        private GameObject CreateButton(string objName, Transform parent, string label, Color bgColor, float yPos, Action onClick)
        {
            GameObject go = CreatePanel(objName, parent, bgColor);
            SetRect(go.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, yPos), new Vector2(-28f, 34f));

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            if (onClick != null)
            {
                btn.onClick.AddListener(() => onClick());
            }

            Text txt = CreateText("Label", go.transform, label, 14, TextAnchor.MiddleCenter, Color.white);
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
