using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NIC2.Prototype
{
    /// <summary>
    /// Entry point and interaction controller for the NIC-2 minimal 3D sandbox prototype.
    /// Supports PC mouse/keyboard and mobile touch selection.
    /// </summary>
    public class SandboxController : MonoBehaviour
    {
        private SandboxBattlefield _battlefield;
        private SandboxBase _base;
        private SandboxBase _airbase;
        private SandboxBase _selectedBase;
        private SandboxBase _enemyBase;
        private bool _captureBaseCampaign;
        private bool _campaignWon;
        private const string CaptureCampaignName = "Chiếm căn cứ địch";
        private int[] _campaignStartPositions = new int[0];
        private readonly List<SandboxUnit> _playerUnits = new List<SandboxUnit>();
        private SandboxUnit _selectedUnit;
        private SandboxUnit _enemyUnit;
        private SandboxUI _ui;
        private SandboxCleaner _cleaner;
        private SandboxPlayerProfileManager _profileManager;

        private int _coins = 600;
        private const int CoinsPerTurn = 110;
        private const int UnitCost = 100;

        private bool _isUnitSelected;
        private bool _isAttackMode;
        private bool _isWeaponMenuOpen;
        private int _selectedWeaponRange = 1;
        private int _selectedWeaponDamage = 30;
        private int _selectedWeaponMinimumRange;
        private bool _selectedWeaponNeedsRadar;
        private bool _isEnemyTurn;
        public bool AmbushSandboxMode = true;
        private bool _ambushTriggeredThisTurn;
        private Dictionary<SandboxTile, SandboxTile> _reachableMap;
        private SandboxTile _hoveredTile;

        private Camera _cam;
        private Vector3 _camFocus = new Vector3(5.25f, 0f, 5.25f);
        private float _camYaw = 35f;
        private float _camPitch = 42f;
        private float _camDistance = 13f;

        private void Start()
        {
            _cleaner = GetComponent<SandboxCleaner>();
            if (_cleaner == null) _cleaner = gameObject.AddComponent<SandboxCleaner>();
            SetupCameraAndLight();
            EnsureEventSystem();
            SetupBackgroundMusic();

            GameObject bfObj = new GameObject("Battlefield");
            _battlefield = bfObj.AddComponent<SandboxBattlefield>();
            _battlefield.BuildGrid(8, 8, 1.5f);

            GameObject baseObj = new GameObject("NoobBase");
            _base = baseObj.AddComponent<SandboxBase>();
            _base.Initialize(_battlefield.GetTile(0, 0));
            GameObject airbaseObj = new GameObject("NoobAirbase");
            _airbase = airbaseObj.AddComponent<SandboxBase>();
            _airbase.Initialize(_battlefield.GetTile(0, 1), false, false, SandboxBaseType.Airbase);
            GameObject enemyBaseObj = new GameObject("EnemyBase");
            _enemyBase = enemyBaseObj.AddComponent<SandboxBase>();
            _enemyBase.Initialize(_battlefield.GetTile(7, 7), true);
            enemyBaseObj.SetActive(false);

            GameObject unitObj = new GameObject("AllRounder_1");
            SandboxUnit firstUnit = unitObj.AddComponent<SandboxUnit>();
            firstUnit.Initialize(_battlefield.GetTile(1, 1), false);
            firstUnit.OnTileEntered = HandlePlayerTileEntered;
            _playerUnits.Add(firstUnit);
            firstUnit.SetSquad(_playerUnits);

            GameObject enemyObj = new GameObject("GuestTestAI");
            _enemyUnit = enemyObj.AddComponent<SandboxUnit>();
            SandboxSoldierProfile enemyProfile = AmbushSandboxMode
                ? new SandboxSoldierProfile("Lính phục kích", 100, 100, 100, 0, 2, 20, false, 5, true)
                : SandboxSoldierProfile.GuestAi;
            _enemyUnit.Initialize(_battlefield.GetTile(5, 5), enemyProfile, true);
            _enemyUnit.SetSquad(new List<SandboxUnit> { _enemyUnit });

            GameObject uiObj = new GameObject("SandboxUI");
            _ui = uiObj.AddComponent<SandboxUI>();
            _ui.Initialize(
                HandleResetTurn,
                HandleToggleLowHp,
                HandleResetPosition,
                HandleEndTurn,
                HandleToggleAttackMode,
                HandleSelectNearGun,
                HandleSelectFarGun,
                HandleSelectArtillery,
                HandleProduceUnit,
                HandleProduceRadar,
                HandleProduceArtillery,
                HandleProduceTank
            );
            _ui.OnProduceUnitDefinition = def =>
            {
                if (def != null) ProducePlayerUnit(def.CreateProfile(), string.IsNullOrEmpty(def.displayName) ? def.name : def.displayName, def.cost);
            };

            Canvas uiCanvas = uiObj.GetComponentInChildren<Canvas>();
            if (uiCanvas != null)
            {
                SandboxPlayMenuUI playMenu = uiObj.AddComponent<SandboxPlayMenuUI>();
                playMenu.Initialize(_ui.GetHudTopBarTransform(), uiCanvas.transform, mapAsset =>
                {
                    StartCoroutine(LoadSelectedMapRoutine(mapAsset));
                });
                playMenu.SetStartMissionHandler(missionName => _ui.StartMissionFromRoom(missionName));
                _ui.SetPlayMenu(playMenu);
            }
            GameObject profileObj = new GameObject("PlayerProfileManager");
            _profileManager = profileObj.AddComponent<SandboxPlayerProfileManager>();
            _profileManager.ProfileChanged += HandleProfileChanged;
            _ui.SetProfileManager(_profileManager);
            _ui.SetCoins(_coins);
            _ui.SetDeployMissionHandler(DeployMission);

            UpdatePlayerVision();
            UpdateCameraTransform();
        }

        private void HandleProfileChanged()
        {
            if (_profileManager == null) return;
            _coins = Mathf.Max(_coins, _profileManager.Coins);
            _ui.SetCoins(_coins);
        }

        private void UpdateCoinBalance()
        {
            _ui.SetCoins(_coins);
            if (_profileManager != null) _profileManager.SetCoins(_coins);
        }

        private void Update()
        {
            HandleCameraControls();
            HandlePointerInteraction();
        }

        private void SetupCameraAndLight()
        {
            _cam = Camera.main;
            if (_cam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                _cam = camObj.AddComponent<Camera>();
            }
            _cam.backgroundColor = new Color(0.55f, 0.72f, 0.88f);
            _cam.clearFlags = CameraClearFlags.SolidColor;
            if (FindObjectOfType<AudioListener>() == null)
            {
                _cam.gameObject.AddComponent<AudioListener>();
            }

            if (FindObjectOfType<Light>() == null)
            {
                GameObject lightObj = new GameObject("Directional Light");
                Light light = lightObj.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.15f;
                light.shadows = LightShadows.None; // Lightweight for low-end Intel HD GPU
                lightObj.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.60f, 0.62f, 0.65f);
        }

        private void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                esObj.AddComponent<EventSystem>();
                esObj.AddComponent<StandaloneInputModule>();
            }
        }

        private void SetupBackgroundMusic()
        {
            AudioClip[] clips = Resources.LoadAll<AudioClip>("Song/Chapter 1 the great war/Last campaign");
            if (clips == null || clips.Length == 0) return;

            AudioSource audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.clip = clips[0];
            audioSource.loop = true;
            audioSource.volume = 0.35f;
            audioSource.Play();
        }

        private void HandleCameraControls()
        {
            float moveSpeed = 8f * Time.deltaTime;
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");

            if (Mathf.Abs(h) > 0.01f || Mathf.Abs(v) > 0.01f)
            {
                Vector3 forward = Vector3.ProjectOnPlane(_cam.transform.forward, Vector3.up).normalized;
                Vector3 right = Vector3.ProjectOnPlane(_cam.transform.right, Vector3.up).normalized;
                _camFocus += (forward * v + right * h) * moveSpeed;
                _camFocus.x = Mathf.Clamp(_camFocus.x, 0f, 12f);
                _camFocus.z = Mathf.Clamp(_camFocus.z, 0f, 12f);
            }

            if (Input.GetMouseButton(1))
            {
                _camYaw += Input.GetAxis("Mouse X") * 4f;
                _camPitch = Mathf.Clamp(_camPitch - Input.GetAxis("Mouse Y") * 3f, 20f, 75f);
            }

            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f)
            {
                _camDistance = Mathf.Clamp(_camDistance - scroll * 6f, 6f, 22f);
            }

            UpdateCameraTransform();
        }

        private void UpdateCameraTransform()
        {
            if (_cam == null) return;
            Quaternion rot = Quaternion.Euler(_camPitch, _camYaw, 0f);
            Vector3 offset = rot * new Vector3(0f, 0f, -_camDistance);
            _cam.transform.position = _camFocus + offset;
            _cam.transform.LookAt(_camFocus);
        }

        private void HandlePointerInteraction()
        {
            if (_isEnemyTurn || (_selectedUnit != null && _selectedUnit.IsMoving) || (_enemyUnit != null && _enemyUnit.IsMoving)) return;

            bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (!pointerOverUi)
            {
                UpdateTileHover();
            }

            if (Input.GetMouseButtonDown(0) && !pointerOverUi)
            {
                Ray ray = _cam.ScreenPointToRay(Input.mousePosition);
                RaycastHit hit;
                if (Physics.Raycast(ray, out hit, 100f))
                {
                    SandboxBase hitBase = hit.collider.GetComponentInParent<SandboxBase>();
                    if (hitBase != null)
                    {
                        if (hitBase.IsEnemyBase)
                        {
                            if (_captureBaseCampaign && _selectedUnit != null && hitBase.BaseTile.IsMoveReachable)
                                MoveSelectedUnitTo(hitBase.BaseTile);
                            else TryCaptureEnemyBase();
                            return;
                        }
                        SelectBase(hitBase);
                        return;
                    }

                    SandboxUnit hitUnit = hit.collider.GetComponentInParent<SandboxUnit>();
                    if (hitUnit != null)
                    {
                        if (!hitUnit.IsEnemy)
                        {
                            if (_isUnitSelected && _selectedUnit == hitUnit)
                            {
                                DeselectUnit();
                            }
                            else
                            {
                                SelectPlayerUnit(hitUnit);
                            }
                            return;
                        }
                        if (_isUnitSelected && _isAttackMode && hitUnit == _enemyUnit && _enemyUnit.CurrentTile.IsAttackable)
                        {
                            AttackEnemyUnit();
                            return;
                        }
                        InspectEnemyUnit();
                        return;
                    }

                    SandboxTile hitTile = hit.collider.GetComponent<SandboxTile>();
                    if (hitTile != null && _isUnitSelected)
                    {
                        if (_isAttackMode && hitTile.IsAttackable && _enemyUnit != null && hitTile == _enemyUnit.CurrentTile)
                        {
                            AttackEnemyUnit();
                            return;
                        }
                        if (!_isAttackMode && hitTile.IsMoveReachable && (_enemyUnit == null || hitTile != _enemyUnit.CurrentTile))
                        {
                            MoveSelectedUnitTo(hitTile);
                            return;
                        }
                    }
                }

                // Clicking empty space or non-reachable tile deselects.
                if (_isUnitSelected)
                {
                    DeselectUnit();
                }
            }
        }

        private void DeployMission(string missionName)
        {
            _captureBaseCampaign = missionName == CaptureCampaignName;
            if (_captureBaseCampaign) LoadCaptureCampaignV02();
            else
            {
                for (int i = 0; i < _playerUnits.Count; i++) _playerUnits[i].SetSandboxRespawnEnabled(true);
                if (_enemyUnit != null) _enemyUnit.SetSandboxRespawnEnabled(true);
            }
            _ui.SetBannerMessage(_captureBaseCampaign
                ? "CHIẾN DỊCH 0.2 | MỤC TIÊU: Đưa lính vào đúng ô căn cứ đỏ để chiếm."
                : "Đã triển khai: " + missionName);
        }

        private void LoadCaptureCampaignV02()
        {
            if (_battlefield != null) Destroy(_battlefield.gameObject);
            if (_base != null) Destroy(_base.gameObject);
            if (_airbase != null) Destroy(_airbase.gameObject);
            if (_enemyBase != null) Destroy(_enemyBase.gameObject);

            GameObject field = new GameObject("CampaignMap_CaptureBase_v02");
            _battlefield = field.AddComponent<SandboxBattlefield>();
            _battlefield.BuildGrid(10, 10, 1.5f, true);

            GameObject playerBaseObj = new GameObject("PlayerBase_Campaign_v02");
            _base = playerBaseObj.AddComponent<SandboxBase>();
            _base.Initialize(_battlefield.GetTile(0, 0));
            GameObject airbaseObj = new GameObject("PlayerAirbase_Campaign_v02");
            _airbase = airbaseObj.AddComponent<SandboxBase>();
            _airbase.Initialize(_battlefield.GetTile(0, 1), false, false, SandboxBaseType.Airbase);
            GameObject enemyBaseObj = new GameObject("EnemyBase_Campaign_v02");
            _enemyBase = enemyBaseObj.AddComponent<SandboxBase>();
            _enemyBase.Initialize(_battlefield.GetTile(9, 9), true);

            for (int i = 0; i < _playerUnits.Count; i++)
                if (_playerUnits[i] != null) Destroy(_playerUnits[i].gameObject);
            _playerUnits.Clear();
            string[] slots = _profileManager != null ? _profileManager.SquadSlots : new[] { "allrounder" };
            for (int i = 0; i < slots.Length; i++)
            {
                SandboxSoldierProfile profile = GetProfileForSlot(slots[i]);
                GameObject unitObj = new GameObject("CampaignPlayer_" + i);
                SandboxUnit unit = unitObj.AddComponent<SandboxUnit>();
                unit.Initialize(_battlefield.GetTile(1 + (i % 3), 1 + (i / 3)), profile, false);
                unit.SetSandboxRespawnEnabled(false);
                unit.OnTileEntered = HandlePlayerTileEntered;
                _playerUnits.Add(unit);
                unit.SetSquad(_playerUnits);
            }
            for (int i = 0; i < _playerUnits.Count; i++) _playerUnits[i].SetSquad(_playerUnits);
            _campaignStartPositions = new int[_playerUnits.Count * 2];
            for (int i = 0; i < _playerUnits.Count; i++)
            {
                _campaignStartPositions[i * 2] = _playerUnits[i].CurrentTile.GridX;
                _campaignStartPositions[i * 2 + 1] = _playerUnits[i].CurrentTile.GridZ;
            }
            if (_enemyUnit != null) Destroy(_enemyUnit.gameObject);
            GameObject defender = new GameObject("CampaignDefender_v02");
            _enemyUnit = defender.AddComponent<SandboxUnit>();
            SandboxSoldierProfile defenderProfile = new SandboxSoldierProfile("Lính phòng thủ", 100, 100, 80, 2, 2, 20, false, 5);
            _enemyUnit.Initialize(_battlefield.GetTile(8, 8), defenderProfile, true);
            _enemyUnit.SetSandboxRespawnEnabled(false);
            _enemyUnit.SetSquad(new List<SandboxUnit> { _enemyUnit });
            AmbushSandboxMode = false;
            _campaignWon = false;
            _camFocus = new Vector3(6.75f, 0f, 6.75f);
            if (_profileManager != null && _profileManager.IsGoogleSignedIn) SaveCampaignArchive(false);
            UpdatePlayerVision();
            UpdateCameraTransform();
        }

        private SandboxSoldierProfile GetProfileForSlot(string slot)
        {
            if (slot == "radar") return SandboxSoldierProfile.Radar;
            if (slot == "artillery") return SandboxSoldierProfile.Artillery;
            return SandboxSoldierProfile.AllRounder;
        }

        [System.Serializable]
        private class CampaignArchiveRecord
        {
            public string campaign = "capture_enemy_base_v02";
            public int mapWidth = 10;
            public int mapHeight = 10;
            public int playerBaseX;
            public int playerBaseZ;
            public int enemyBaseX;
            public int enemyBaseZ;
            public int[] playerStartPositions;
            public bool completed;
        }

        private void SaveCampaignArchive(bool completed)
        {
            CampaignArchiveRecord record = new CampaignArchiveRecord();
            record.playerBaseX = _base != null ? _base.BaseTile.GridX : 0;
            record.playerBaseZ = _base != null ? _base.BaseTile.GridZ : 0;
            record.enemyBaseX = _enemyBase != null ? _enemyBase.BaseTile.GridX : 9;
            record.enemyBaseZ = _enemyBase != null ? _enemyBase.BaseTile.GridZ : 9;
            record.completed = completed;
            record.playerStartPositions = _campaignStartPositions;
            string folder = Path.Combine(Application.persistentDataPath, "CampaignArchive");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "capture_enemy_base_v02.json"), JsonUtility.ToJson(record, true));
        }

        private void TryCaptureEnemyBase()
        {
            if (!_captureBaseCampaign || _campaignWon || _selectedUnit == null || _selectedUnit.IsEnemy || _selectedUnit.CurrentTile == null)
            {
                _ui.SetBannerMessage("Chọn một lính của bạn ở gần căn cứ đỏ để chiếm.");
                return;
            }
            int distance = Mathf.Abs(_selectedUnit.CurrentTile.GridX - _enemyBase.BaseTile.GridX) +
                           Mathf.Abs(_selectedUnit.CurrentTile.GridZ - _enemyBase.BaseTile.GridZ);
            if (distance != 0) { _ui.SetBannerMessage("Phải đưa lính vào đúng ô căn cứ đỏ để chiếm."); return; }
            _campaignWon = true;
            if (_profileManager != null && _profileManager.IsGoogleSignedIn)
            {
                SaveCampaignArchive(true);
                _profileManager.AddCampaignWin();
            }
            if (_ui != null) _ui.PlayTestCutscene();
            StartCoroutine(CleanupCampaignAfterVictory());
        }

        private IEnumerator LoadSelectedMapRoutine(SandboxMapAsset mapAsset)
        {
            if (mapAsset == null) yield break;
            _ui.HideMainMenuForMap();
            if (_cleaner != null) _cleaner.ExecuteClean(ref _coins, _ui);
            yield return null;

            _playerUnits.Clear();
            _selectedUnit = null;
            _selectedBase = null;
            _enemyUnit = null;
            _base = null;
            _airbase = null;
            _enemyBase = null;
            _coins = mapAsset.startingCoins;
            _ui.SetCoins(_coins);

            GameObject bfObj = new GameObject("Battlefield");
            _battlefield = bfObj.AddComponent<SandboxBattlefield>();
            _battlefield.BuildGrid(mapAsset.width, mapAsset.height, mapAsset.tileSize, mapAsset.isCampaignMap);

            GameObject baseObj = new GameObject("NoobBase");
            _base = baseObj.AddComponent<SandboxBase>();
            _base.Initialize(_battlefield.GetTile(0, 0));
            GameObject airbaseObj = new GameObject("NoobAirbase");
            _airbase = airbaseObj.AddComponent<SandboxBase>();
            _airbase.Initialize(_battlefield.GetTile(0, 1), false, false, SandboxBaseType.Airbase);

            GameObject unitObj = new GameObject("AllRounder_1");
            SandboxUnit firstUnit = unitObj.AddComponent<SandboxUnit>();
            firstUnit.Initialize(_battlefield.GetTile(1, 1), SandboxSoldierProfile.AllRounder, false);
            firstUnit.OnTileEntered = HandlePlayerTileEntered;
            _playerUnits.Add(firstUnit);
            firstUnit.SetSquad(_playerUnits);

            GameObject enemyObj = new GameObject("GuestTestAI");
            _enemyUnit = enemyObj.AddComponent<SandboxUnit>();
            _enemyUnit.Initialize(_battlefield.GetTile(Mathf.Max(2, mapAsset.width - 2), Mathf.Max(2, mapAsset.height - 2)), SandboxSoldierProfile.GuestAi, true);
            _enemyUnit.SetSquad(new List<SandboxUnit> { _enemyUnit });

            UpdatePlayerVision();
            _ui.SetBannerMessage(string.Format("Đã tải {0} (Chapter {1} - {2}x{3})",
                mapAsset.mapName, mapAsset.chapterNumber, mapAsset.width, mapAsset.height));
        }

        private IEnumerator CleanupCampaignAfterVictory()
        {
            _ui.SetBannerMessage("Đang dọn chiến trường...");
            if (_cleaner != null)
            {
                _cleaner.ExecuteClean(ref _coins, _ui);
            }
            yield return null;
            _playerUnits.Clear();
            UpdateCoinBalance();
            _selectedUnit = null;
            _enemyUnit = null;
            _base = null;
            _enemyBase = null;
            _battlefield = null;
            _ui.SetBannerMessage("CHIẾN THẮNG! Chiến trường và tiền đã được dọn sạch.");
            _ui.ShowMainMenu();
        }

        private void CleanupCampaignObjectsOnce()
        {
            SandboxUnit[] units = FindObjectsOfType<SandboxUnit>();
            for (int i = 0; i < units.Length; i++)
                if (units[i] != null) Destroy(units[i].gameObject);
            SandboxBase[] bases = FindObjectsOfType<SandboxBase>();
            for (int i = 0; i < bases.Length; i++)
                if (bases[i] != null) Destroy(bases[i].gameObject);
            SandboxBattlefield[] fields = FindObjectsOfType<SandboxBattlefield>();
            for (int i = 0; i < fields.Length; i++)
                if (fields[i] != null) Destroy(fields[i].gameObject);
        }

        private void UpdateTileHover()
        {
            if (_hoveredTile != null)
            {
                _hoveredTile.SetHovered(false);
                _hoveredTile = null;
            }

            if (!_isUnitSelected)
            {
                _battlefield.HidePathArrow();
                return;
            }

            Ray ray = _cam.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, 100f))
            {
                SandboxTile tile = hit.collider.GetComponent<SandboxTile>();
                if (tile != null && (tile.IsMoveReachable || tile.IsAttackable))
                {
                    _hoveredTile = tile;
                    _hoveredTile.SetHovered(true);
                    if (tile.IsMoveReachable)
                    {
                        List<SandboxTile> path = _battlefield.ReconstructPath(_reachableMap, tile);
                        _battlefield.ShowPathArrow(path);
                        return;
                    }
                }
            }

            _battlefield.HidePathArrow();
        }

        private void SelectBase(SandboxBase baseRef = null)
        {
            _selectedBase = baseRef != null ? baseRef : _base;
            _isUnitSelected = false;
            _isAttackMode = false;
            _isWeaponMenuOpen = false;
            if (_selectedUnit != null) _selectedUnit.SetSelected(false);
            if (_enemyUnit != null) _enemyUnit.SetSelected(false);
            _battlefield.ClearMoveRange();
            bool isAirbase = _selectedBase != null && _selectedBase.BaseType == SandboxBaseType.Airbase;
            _ui.ShowBasePanel(isAirbase);
        }

        private void SelectPlayerUnit(SandboxUnit unit)
        {
            if (_selectedUnit != null) _selectedUnit.SetSelected(false);
            _selectedUnit = unit;
            _isUnitSelected = true;
            _isAttackMode = false;
            _isWeaponMenuOpen = false;
            _selectedUnit.SetSelected(true);
            if (_enemyUnit != null) _enemyUnit.SetSelected(false);
            UpdatePlayerVision();
            RefreshMoveRange();
            _ui.ShowUnit(_selectedUnit);
            _ui.SetAttackModeVisual(false, false);
        }

        private void InspectEnemyUnit()
        {
            _isUnitSelected = false;
            _isAttackMode = false;
            _isWeaponMenuOpen = false;
            if (_selectedUnit != null) _selectedUnit.SetSelected(false);
            if (_enemyUnit != null) _enemyUnit.SetSelected(true);
            _battlefield.ClearMoveRange();
            _ui.ShowUnit(_enemyUnit);
        }

        private void DeselectUnit()
        {
            _isUnitSelected = false;
            _isAttackMode = false;
            _isWeaponMenuOpen = false;
            if (_selectedUnit != null) _selectedUnit.SetSelected(false);
            if (_enemyUnit != null) _enemyUnit.SetSelected(false);
            _battlefield.ClearMoveRange();
            _ui.ShowUnit(null);
        }

        private void RefreshMoveRange()
        {
            if (_selectedUnit == null) return;
            _battlefield.ClearMoveRange();
            _reachableMap = _battlefield.ComputeReachableTiles(_selectedUnit.CurrentTile,
                _selectedUnit.GetEffectiveMoveRange(), GetAllUnits(), _selectedUnit.IsAircraft);
            if (_selectedUnit.CurrentTile != null)
            {
                _selectedUnit.CurrentTile.SetSelectedAura(true);
            }
        }

        private void HandleToggleAttackMode()
        {
            if (!_isUnitSelected || _selectedUnit == null) return;

            if (_isAttackMode)
            {
                _isAttackMode = false;
                _isWeaponMenuOpen = false;
                RefreshMoveRange();
                _ui.SetAttackModeVisual(false, false);
                _ui.ShowUnit(_selectedUnit);
                return;
            }

            if (_selectedUnit.IsVehicle)
            {
                EnterAttackMode(_selectedUnit.AttackRange, _selectedUnit.AttackDamage, "Pháo xe tăng (Tank Cannon)");
                return;
            }

            _isWeaponMenuOpen = !_isWeaponMenuOpen;
            _ui.SetAttackModeVisual(false, _isWeaponMenuOpen);
        }

        private void HandleSelectNearGun()
        {
            EnterAttackMode(1, 30, "Near Gun");
        }

        private void HandleSelectFarGun()
        {
            EnterAttackMode(4, 20, "Far Gun");
        }

        private void HandleSelectArtillery()
        {
            if (_selectedUnit == null || !_selectedUnit.IsArtillery)
            {
                _ui.SetBannerMessage("Chỉ lính pháo mới dùng được vũ khí Pháo.");
                return;
            }
            EnterAttackMode(4, 20, "Pháo", 2, true);
        }

        private void EnterAttackMode(int range, int damage, string weaponName, int minimumRange = 0, bool needsRadar = false)
        {
            if (!_isUnitSelected || _selectedUnit == null) return;
            _isAttackMode = true;
            _isWeaponMenuOpen = false;
            _selectedWeaponRange = range;
            _selectedWeaponDamage = damage;
            _selectedWeaponMinimumRange = minimumRange;
            _selectedWeaponNeedsRadar = needsRadar;
            _battlefield.HighlightAttackRange(_selectedUnit.CurrentTile, _selectedWeaponRange, GetAllUnits(),
                _selectedWeaponMinimumRange, _selectedUnit, _selectedWeaponNeedsRadar);
            _selectedUnit.CurrentTile.SetSelectedAura(true);
            _ui.SetAttackModeVisual(true, false);
            _ui.SetBannerMessage(needsRadar
                ? string.Format("Pháo: tầm 2-4, 20 sát thương. Cần Radar đồng minh thấy mục tiêu; ô đỏ bắn được, ô xanh lá quá gần.")
                : string.Format("{0} ready (Range {1}, {2} DMG). Click red target.", weaponName, range, damage));
        }

        private void AttackEnemyUnit()
        {
            if (_selectedUnit != null && _enemyUnit != null && !_selectedUnit.CanAttackTarget(_enemyUnit))
            {
                _ui.SetBannerMessage("Đơn vị này không có vũ khí phòng không (AA) nên không thể bắn máy bay!");
                return;
            }
            if (_selectedUnit == null || _enemyUnit == null ||
                !_battlefield.CanAttackTile(_selectedUnit.CurrentTile, _enemyUnit.CurrentTile,
                    _selectedWeaponRange, _selectedWeaponMinimumRange, _selectedUnit, GetAllUnits(), _selectedWeaponNeedsRadar))
            {
                _ui.SetBannerMessage(_selectedWeaponNeedsRadar
                    ? "Không bắn được: cần mục tiêu trong tầm pháo, không ở vùng sát pháo và có Radar đồng minh phủ tới."
                    : "Đường bắn bị chặn hoặc mục tiêu ngoài tầm.");
                return;
            }
            _battlefield.ClearMoveRange();
            _selectedUnit.AttackTarget(_enemyUnit, _selectedWeaponDamage, dealt =>
            {
                _isAttackMode = false;
                _ui.SetAttackModeVisual(false, false);
                if (_isUnitSelected)
                {
                    RefreshMoveRange();
                    _ui.ShowUnit(_selectedUnit);
                }
                _ui.SetBannerMessage(string.Format("Player attacked {0} for {1} DMG! (Enemy HP: {2}/{3})",
                    _enemyUnit.UnitName, dealt, _enemyUnit.CurrentHp, _enemyUnit.MaxHp));
            });
        }

        private List<SandboxUnit> GetAllUnits()
        {
            List<SandboxUnit> units = new List<SandboxUnit>(_playerUnits);
            if (_enemyUnit != null) units.Add(_enemyUnit);
            return units;
        }

        private void HandleProduceUnit()
        {
            ProducePlayerUnit(SandboxSoldierProfile.AllRounder, "Lính toàn diện");
        }

        private void HandleProduceRadar()
        {
            ProducePlayerUnit(SandboxSoldierProfile.Radar, "Lính Radar");
        }

        private void HandleProduceArtillery()
        {
            ProducePlayerUnit(SandboxSoldierProfile.Artillery, "Lính pháo");
        }

        private void HandleProduceTank()
        {
            ProducePlayerUnit(SandboxSoldierProfile.Tank, "Xe tăng (Tank Test)");
        }

        private void ProducePlayerUnit(SandboxSoldierProfile profile, string unitLabel, int cost = -1)
        {
            int actualCost = cost >= 0 ? cost : UnitCost;
            if (_coins < actualCost)
            {
                _ui.SetBannerMessage(string.Format("Not enough coins! Need {0} Coin (Current: {1}).", actualCost, _coins));
                return;
            }

            bool targetIsAir = profile.IsAircraft;
            SandboxBase spawnBase = targetIsAir
                ? (_selectedBase != null && _selectedBase.BaseType == SandboxBaseType.Airbase ? _selectedBase : _airbase)
                : (_selectedBase != null && _selectedBase.BaseType == SandboxBaseType.LandBase ? _selectedBase : _base);
            if (spawnBase == null || spawnBase.BaseTile == null)
            {
                _ui.SetBannerMessage(targetIsAir
                    ? "Cần có Sân bay (Airbase) để triệu hồi máy bay!"
                    : "Không tìm thấy căn cứ mặt đất!");
                return;
            }
            if (_selectedBase != null && (_selectedBase.BaseType == SandboxBaseType.Airbase) != targetIsAir)
            {
                _ui.SetBannerMessage(targetIsAir
                    ? "Máy bay chỉ có thể triệu hồi tại Sân bay (Airbase)!"
                    : "Bộ binh và xe chỉ có thể triệu hồi tại căn cứ mặt đất!");
                return;
            }
            List<SandboxUnit> occupied = new List<SandboxUnit>(_playerUnits);
            if (_enemyUnit != null) occupied.Add(_enemyUnit);
            SandboxTile spawnTile = _battlefield.GetAdjacentFreeTile(spawnBase.BaseTile, occupied);
            if (spawnTile == null)
            {
                _ui.SetBannerMessage("No free adjacent tile next to Base!");
                return;
            }

            _coins -= actualCost;
            UpdateCoinBalance();

            GameObject unitObj = new GameObject(unitLabel.Replace(' ', '_') + "_" + (_playerUnits.Count + 1));
            SandboxUnit newUnit = unitObj.AddComponent<SandboxUnit>();
            newUnit.Initialize(spawnTile, profile, false);
            newUnit.OnTileEntered = HandlePlayerTileEntered;
            _playerUnits.Add(newUnit);
            newUnit.SetSquad(_playerUnits);
            for (int i = 0; i < _playerUnits.Count; i++) _playerUnits[i].SetSquad(_playerUnits);
            UpdatePlayerVision();
            _ui.SetBannerMessage(string.Format("{0} đã được triển khai tại ({1},{2}).", unitLabel, spawnTile.GridX, spawnTile.GridZ));
        }

        private void HandleEndTurn()
        {
            if (_isEnemyTurn || (_selectedUnit != null && _selectedUnit.IsMoving) || (_enemyUnit != null && _enemyUnit.IsMoving)) return;
            for (int i = 0; i < _playerUnits.Count; i++) _playerUnits[i].ApplySignalTurn();
            _isEnemyTurn = true;
            _isAttackMode = false;
            _battlefield.ClearMoveRange();
            _ui.SetBannerMessage("Enemy AI Turn...");

            if (_enemyUnit == null || _enemyUnit.IsDead)
            {
                if (_ui != null) _ui.PlayTestCutscene();
            StartCoroutine(CleanupCampaignAfterVictory());
                return;
            }

            SandboxUnit targetPlayer = GetNearestPlayerToEnemy();
            _enemyUnit.ResetTurn();
            bool isRetreating = false;
            List<SandboxTile> retreatPath = SandboxEnemyAI.ChoosePath(_battlefield, _enemyUnit, targetPlayer, out isRetreating);
            if (isRetreating)
            {
                _enemyUnit.MoveAlongPath(retreatPath, () =>
                {
                    FinishEnemyTurn("Guest AI yếu (<50% HP), đang rút lui! (+110 Coin)");
                });
                return;
            }
            if (AmbushSandboxMode)
            {
                if (!_ambushTriggeredThisTurn && targetPlayer != null && CanDetect(_enemyUnit, targetPlayer) &&
                    GetGridDistance(_enemyUnit, targetPlayer) <= _enemyUnit.AttackRange)
                {
                    _ambushTriggeredThisTurn = true;
                    _enemyUnit.AttackTarget(targetPlayer, _enemyUnit.AttackDamage, dealt =>
                    {
                        FinishEnemyTurn(string.Format("Phục kích gây {0} sát thương!", dealt));
                    });
                }
                else
                {
                    FinishEnemyTurn("Lính phục kích giữ vị trí.");
                }
                return;
            }

            List<SandboxTile> aiPath = targetPlayer != null
                ? _battlefield.ComputePathToward(_enemyUnit.CurrentTile, targetPlayer.CurrentTile,
                    _enemyUnit.MoveRange, _playerUnits, _enemyPreviousTile)
                : new List<SandboxTile>();

            _enemyPreviousTile = _enemyUnit.CurrentTile;

            _enemyUnit.MoveAlongPath(aiPath, () =>
            {
                if (targetPlayer != null)
                {
                    int dist = Mathf.Abs(_enemyUnit.CurrentTile.GridX - targetPlayer.CurrentTile.GridX)
                             + Mathf.Abs(_enemyUnit.CurrentTile.GridZ - targetPlayer.CurrentTile.GridZ);
                    if (dist <= _enemyUnit.AttackRange &&
                        _battlefield.HasLineOfSight(_enemyUnit.CurrentTile, targetPlayer.CurrentTile, GetAllUnits(), _enemyUnit))
                    {
                        _enemyUnit.AttackTarget(targetPlayer, _enemyUnit.AttackDamage, dealt =>
                        {
                            FinishEnemyTurn("Guest AI attacked Player for 0 DMG! (+110 Coin)");
                        });
                        return;
                    }
                }
                FinishEnemyTurn("Guest AI moved closer. Player Turn! (+110 Coin)");
            });
        }

        private SandboxTile _enemyPreviousTile;

        private SandboxUnit GetNearestPlayerToEnemy()
        {
            SandboxUnit nearest = null;
            int nearestDistance = int.MaxValue;
            for (int i = 0; i < _playerUnits.Count; i++)
            {
                SandboxUnit candidate = _playerUnits[i];
                if (candidate == null || candidate.CurrentTile == null) continue;
                int distance = Mathf.Abs(_enemyUnit.CurrentTile.GridX - candidate.CurrentTile.GridX) +
                               Mathf.Abs(_enemyUnit.CurrentTile.GridZ - candidate.CurrentTile.GridZ);
                if (distance < nearestDistance)
                {
                    nearest = candidate;
                    nearestDistance = distance;
                }
            }
            return nearest;
        }

        private void UpdateEnemyVisibility()
        {
            if (_enemyUnit == null || _enemyUnit.CurrentTile == null || _battlefield == null) return;

            bool visible = false;
            for (int i = 0; i < _playerUnits.Count; i++)
            {
                SandboxUnit observer = _playerUnits[i];
                if (observer == null || observer.CurrentTile == null) continue;
                if (CanDetect(observer, _enemyUnit))
                {
                    visible = true;
                    break;
                }
            }

            _enemyUnit.SetVisibleToPlayer(visible);
            if (!visible && !_isUnitSelected && _ui != null)
            {
                _enemyUnit.SetSelected(false);
                _ui.ShowUnit(null);
            }
        }

        private bool HandlePlayerTileEntered(SandboxUnit unit)
        {
            if (SandboxUI.LiveVisionUpdate)
            {
                UpdatePlayerVision();
            }
            if (!AmbushSandboxMode || _ambushTriggeredThisTurn || unit == null || _enemyUnit == null) return false;
            if (!CanDetect(_enemyUnit, unit)) return false;

            _ambushTriggeredThisTurn = true;
            _enemyUnit.AttackTarget(unit, _enemyUnit.AttackDamage, dealt =>
            {
                if (_ui != null) _ui.SetBannerMessage(string.Format("Bị phục kích! Nhận {0} sát thương.", dealt));
            });
            return true;
        }

        private bool CanDetect(SandboxUnit observer, SandboxUnit target)
        {
            if (observer == null || target == null || observer.CurrentTile == null || target.CurrentTile == null) return false;
            int distance = GetGridDistance(observer, target);
            if (distance <= 1) return true;
            if (distance > observer.VisionRange) return false;
            if (target.CurrentTile.Terrain == TerrainType.Tree || target.CurrentTile.Terrain == TerrainType.Mountain) return false;
            return _battlefield.HasLineOfSight(observer.CurrentTile, target.CurrentTile, GetAllUnits());
        }

        private int GetGridDistance(SandboxUnit a, SandboxUnit b)
        {
            return Mathf.Abs(a.CurrentTile.GridX - b.CurrentTile.GridX) +
                   Mathf.Abs(a.CurrentTile.GridZ - b.CurrentTile.GridZ);
        }

        private void UpdatePlayerVision()
        {
            if (_battlefield == null) return;
            _battlefield.HighlightCombinedVision(_playerUnits);
            UpdateEnemyVisibility();
        }

        private void FinishEnemyTurn(string msg)
        {
            _isEnemyTurn = false;
            _ambushTriggeredThisTurn = false;
            UpdatePlayerVision();
            _coins += CoinsPerTurn;
            UpdateCoinBalance();
            for (int i = 0; i < _playerUnits.Count; i++)
            {
                _playerUnits[i].ResetTurn();
            }
            if (_isUnitSelected && _selectedUnit != null)
            {
                RefreshMoveRange();
                _ui.ShowUnit(_selectedUnit);
                _ui.SetAttackModeVisual(false, false);
            }
            _ui.SetBannerMessage(msg);
        }

        private void MoveSelectedUnitTo(SandboxTile targetTile)
        {
            List<SandboxTile> path = _battlefield.ReconstructPath(_reachableMap, targetTile);
            _battlefield.ClearMoveRange();

            _selectedUnit.MoveAlongPath(path, () =>
            {
                if (_captureBaseCampaign && !_campaignWon && _selectedUnit.CurrentTile == _enemyBase.BaseTile)
                {
                    TryCaptureEnemyBase();
                    return;
                }
                UpdatePlayerVision();
                if (_isUnitSelected)
                {
                    RefreshMoveRange();
                    _ui.ShowUnit(_selectedUnit);
                }
            });
        }

        private void HandleResetTurn()
        {
            if (_selectedUnit == null) return;
            _selectedUnit.ResetTurn();
            if (_isUnitSelected)
            {
                RefreshMoveRange();
                _ui.ShowUnit(_selectedUnit);
            }
        }

        private void HandleToggleLowHp()
        {
            if (_selectedUnit == null) return;
            _selectedUnit.ToggleTestLowHp();
            if (_isUnitSelected)
            {
                _ui.ShowUnit(_selectedUnit);
            }
        }

        private void HandleResetPosition()
        {
            if (_selectedUnit == null || _selectedUnit.IsMoving) return;
            _selectedUnit.PlaceOnTile(_battlefield.GetTile(1, 1));
            _selectedUnit.ResetTurn();
            UpdatePlayerVision();
            if (_isUnitSelected)
            {
                RefreshMoveRange();
                _ui.ShowUnit(_selectedUnit);
            }
        }
    }
}
