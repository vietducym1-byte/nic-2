using System.Collections.Generic;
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
        private readonly List<SandboxUnit> _playerUnits = new List<SandboxUnit>();
        private SandboxUnit _selectedUnit;
        private SandboxUnit _enemyUnit;
        private SandboxUI _ui;

        private int _coins = 0;
        private const int CoinsPerTurn = 110;
        private const int UnitCost = 100;

        private bool _isUnitSelected;
        private bool _isAttackMode;
        private bool _isWeaponMenuOpen;
        private int _selectedWeaponRange = 1;
        private int _selectedWeaponDamage = 30;
        private bool _isEnemyTurn;
        private Dictionary<SandboxTile, SandboxTile> _reachableMap;
        private SandboxTile _hoveredTile;

        private Camera _cam;
        private Vector3 _camFocus = new Vector3(5.25f, 0f, 5.25f);
        private float _camYaw = 35f;
        private float _camPitch = 42f;
        private float _camDistance = 13f;

        private void Start()
        {
            SetupCameraAndLight();
            EnsureEventSystem();
            SetupBackgroundMusic();

            GameObject bfObj = new GameObject("Battlefield");
            _battlefield = bfObj.AddComponent<SandboxBattlefield>();
            _battlefield.BuildGrid(8, 8, 1.5f);

            GameObject baseObj = new GameObject("NoobBase");
            _base = baseObj.AddComponent<SandboxBase>();
            _base.Initialize(_battlefield.GetTile(0, 0));

            GameObject unitObj = new GameObject("AllRounder_1");
            SandboxUnit firstUnit = unitObj.AddComponent<SandboxUnit>();
            firstUnit.Initialize(_battlefield.GetTile(1, 1), false);
            _playerUnits.Add(firstUnit);

            GameObject enemyObj = new GameObject("GuestTestAI");
            _enemyUnit = enemyObj.AddComponent<SandboxUnit>();
            _enemyUnit.Initialize(_battlefield.GetTile(5, 5), true);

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
                HandleProduceUnit
            );

            UpdateEnemyVisibility();
            UpdateCameraTransform();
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
                light.intensity = 1.05f;
                light.shadows = LightShadows.None; // Lightweight for low-end Intel HD GPU
                lightObj.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            }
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
                        SelectBase();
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

        private void SelectBase()
        {
            _isUnitSelected = false;
            _isAttackMode = false;
            _isWeaponMenuOpen = false;
            if (_selectedUnit != null) _selectedUnit.SetSelected(false);
            if (_enemyUnit != null) _enemyUnit.SetSelected(false);
            _battlefield.ClearMoveRange();
            _ui.ShowBasePanel();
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
            UpdateEnemyVisibility();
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
            _reachableMap = _battlefield.ComputeReachableTiles(_selectedUnit.CurrentTile, _selectedUnit.GetEffectiveMoveRange());
            _battlefield.HighlightVisionRange(_selectedUnit.CurrentTile, _selectedUnit.VisionRange);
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

        private void EnterAttackMode(int range, int damage, string weaponName)
        {
            if (!_isUnitSelected || _selectedUnit == null) return;
            _isAttackMode = true;
            _isWeaponMenuOpen = false;
            _selectedWeaponRange = range;
            _selectedWeaponDamage = damage;
            _battlefield.HighlightAttackRange(_selectedUnit.CurrentTile, _selectedWeaponRange);
            _battlefield.HighlightVisionRange(_selectedUnit.CurrentTile, _selectedUnit.VisionRange);
            _selectedUnit.CurrentTile.SetSelectedAura(true);
            _ui.SetAttackModeVisual(true, false);
            _ui.SetBannerMessage(string.Format("{0} ready (Range {1}, {2} DMG). Click red target or 'Out Attack'.", weaponName, range, damage));
        }

        private void AttackEnemyUnit()
        {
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

        private void HandleProduceUnit()
        {
            if (_coins < UnitCost)
            {
                _ui.SetBannerMessage(string.Format("Not enough coins! Need {0} Coin (Current: {1}).", UnitCost, _coins));
                return;
            }

            List<SandboxUnit> occupied = new List<SandboxUnit>(_playerUnits);
            if (_enemyUnit != null) occupied.Add(_enemyUnit);
            SandboxTile spawnTile = _battlefield.GetAdjacentFreeTile(_base.BaseTile, occupied);
            if (spawnTile == null)
            {
                _ui.SetBannerMessage("No free adjacent tile next to Base!");
                return;
            }

            _coins -= UnitCost;
            _ui.SetCoins(_coins);

            GameObject unitObj = new GameObject("AllRounder_" + (_playerUnits.Count + 1));
            SandboxUnit newUnit = unitObj.AddComponent<SandboxUnit>();
            newUnit.Initialize(spawnTile, false);
            _playerUnits.Add(newUnit);
            UpdateEnemyVisibility();
            _ui.SetBannerMessage(string.Format("Lính toàn diện deployed at ({0},{1})!", spawnTile.GridX, spawnTile.GridZ));
        }

        private void HandleEndTurn()
        {
            if (_isEnemyTurn || (_selectedUnit != null && _selectedUnit.IsMoving) || (_enemyUnit != null && _enemyUnit.IsMoving)) return;
            _isEnemyTurn = true;
            _isAttackMode = false;
            _battlefield.ClearMoveRange();
            _ui.SetBannerMessage("Enemy AI Turn...");

            SandboxUnit targetPlayer = GetNearestPlayerToEnemy();
            _enemyUnit.ResetTurn();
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
                    if (dist <= _enemyUnit.AttackRange && _battlefield.HasLineOfSight(_enemyUnit.CurrentTile, targetPlayer.CurrentTile))
                    {
                        _enemyUnit.AttackTarget(targetPlayer, 0, dealt =>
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
                int distance = Mathf.Abs(observer.CurrentTile.GridX - _enemyUnit.CurrentTile.GridX) +
                               Mathf.Abs(observer.CurrentTile.GridZ - _enemyUnit.CurrentTile.GridZ);
                if (distance <= observer.VisionRange &&
                    _battlefield.HasLineOfSight(observer.CurrentTile, _enemyUnit.CurrentTile))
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

        private void FinishEnemyTurn(string msg)
        {
            _isEnemyTurn = false;
            UpdateEnemyVisibility();
            _coins += CoinsPerTurn;
            _ui.SetCoins(_coins);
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
                UpdateEnemyVisibility();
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
            UpdateEnemyVisibility();
            if (_isUnitSelected)
            {
                RefreshMoveRange();
                _ui.ShowUnit(_selectedUnit);
            }
        }
    }
}
