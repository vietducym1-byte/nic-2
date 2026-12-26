using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NIC2.Prototype
{
    /// <summary>
    /// 3D soldier unit used by the NIC-2 prototype.
    /// </summary>
    public class SandboxUnit : MonoBehaviour
    {
        public string UnitName { get; private set; }
        public bool IsEnemy { get; private set; }
        public int MaxHp { get; private set; }
        public int CurrentHp { get; private set; }
        public int Morale { get; private set; }
        public int CombatAbilityPercent { get; private set; }
        public int MoveRange { get; private set; }
        public int RemainingMoves { get; private set; }
        public int AttackRange { get; private set; }
        public int AttackDamage { get; private set; }
        public float SignalPercent { get; private set; }
        public bool IsSignalCommander { get; private set; }
        public bool HasActiveRadar { get { return HasRadar && (IsSignalCommander || SignalPercent > 0f); } }
        public int VisionRange { get; private set; }
        public bool HasAmbushPassive { get; private set; }
        public bool HasRadar { get; private set; }
        public int RadarLevel { get; private set; }
        public bool IsArtillery { get; private set; }
        public bool IsVehicle { get; private set; }
        public bool IsAircraft { get; private set; }
        public bool CanAttackAir { get; private set; }
        public bool HasAttackedThisTurn { get; private set; }

        public bool CanAttackTarget(SandboxUnit target)
        {
            if (target == null) return false;
            if (target.IsAircraft) return CanAttackAir || IsAircraft;
            return true;
        }
        public SandboxTile CurrentTile { get; private set; }
        public bool IsMoving { get; private set; }
        public bool IsDead { get; private set; }
        public System.Func<SandboxUnit, bool> OnTileEntered;

        // New NIC mechanics
        public int Ammo { get; private set; }
        public int MaxAmmo { get; private set; }
        public int Fuel { get; private set; }
        public int Armor { get; private set; }
        public int AP { get; private set; }
        public int Suppression { get; private set; }

        public bool IsWoundedOrPressured
        {
            get { return CurrentHp < (MaxHp * 0.5f) || Morale < 50; }
        }

        private GameObject _selectionRing;
        private Renderer _headRenderer;
        private Color _normalHeadColor = new Color(0.95f, 0.80f, 0.25f);
        private Color _woundedHeadColor = new Color(0.85f, 0.42f, 0.35f);
        private Coroutine _moveCoroutine;
        private Transform _visualRoot;
        private Transform _leftLeg;
        private Transform _rightLeg;
        private Transform _leftArm;
        private Transform _rightArm;
        private Transform _torso;
        private Vector3 _visualBaseLocalPosition;
        private float _animationClock;
        private Vector3 _lastMotionPosition;
        private bool _walkAnimationActive;
        private Renderer[] _visibilityRenderers;
        private Collider[] _visibilityColliders;
        private bool _visibleToPlayer = true;
        private bool _allowSandboxRespawn = true;
        private List<SandboxUnit> _squad;
        private int _baseCombatAbility;

        public static SandboxUnitDefinition[] LoadNoobUnitDefinitions()
        {
            SandboxUnitDefinition[] defs = Resources.LoadAll<SandboxUnitDefinition>("Units/Noob");
            if (defs == null || defs.Length == 0)
            {
                Debug.LogError("[NIC-2] Không tìm thấy Unit nào trong Resources/Units/Noob!");
            }
            return defs;
        }

        public void Initialize(SandboxTile startTile, bool isEnemy = false)
        {
            Initialize(startTile, isEnemy ? SandboxSoldierProfile.GuestAi : SandboxSoldierProfile.AllRounder, isEnemy);
        }

        public void Initialize(SandboxTile startTile, SandboxSoldierProfile profile, bool isEnemy = false, string modelResourcePath = null, bool isVehicle = false)
        {
            if (profile == null) throw new ArgumentNullException("profile");
            IsEnemy = isEnemy;
            IsDead = false;
            UnitName = profile.DisplayName;
            MaxHp = profile.MaxHp;
            CurrentHp = profile.MaxHp;
            Morale = profile.Morale;
            CombatAbilityPercent = profile.CombatAbilityPercent;
            _baseCombatAbility = profile.CombatAbilityPercent;
            IsSignalCommander = profile.DisplayName.IndexOf("Noob Lv 4", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                profile.DisplayName.IndexOf("Noob cấp 4", StringComparison.OrdinalIgnoreCase) >= 0;
            SignalPercent = 100f;
            MoveRange = profile.MoveRange;
            RemainingMoves = MoveRange;
            AttackRange = profile.AttackRange;
            AttackDamage = profile.AttackDamage;
            VisionRange = profile.VisionRange;
            HasAmbushPassive = profile.HasAmbushPassive;
            HasRadar = profile.HasRadar;
            RadarLevel = profile.HasRadar ? (profile.VisionRange >= 6 ? 2 : 1) : 0;
            IsArtillery = profile.IsArtillery;
            IsVehicle = profile.IsVehicle;
            IsAircraft = profile.IsAircraft;
            CanAttackAir = profile.CanAttackAir;
            HasAttackedThisTurn = false;

            // New NIC mechanics
            Ammo = profile.Ammo;
            MaxAmmo = profile.MaxAmmo;
            Fuel = profile.Fuel;
            Armor = profile.Armor;
            AP = profile.AP;
            Suppression = profile.Suppression;

            if (isEnemy)
            {
                _normalHeadColor = new Color(0.85f, 0.25f, 0.25f);
            }
            else if (HasRadar)
            {
                _normalHeadColor = new Color(0.20f, 0.82f, 0.96f);
            }
            else if (IsArtillery)
            {
                _normalHeadColor = new Color(0.88f, 0.68f, 0.34f);
            }

            if (!isEnemy && !string.IsNullOrEmpty(modelResourcePath) && TryBuildResourceModel(modelResourcePath, isVehicle ? 1.1f : 1.55f))
            {
            }
            if (IsAircraft)
            {
                BuildLowPolyAircraftModel();
            }
            else if (IsVehicle && TryBuildVehicleModel("Model by owner/Noob slide/vehicle slide/thank"))
            {
                // Loaded vehicle model from Resources/Model by owner/Noob slide/vehicle slide/thank.obj
            }
            else if (!isEnemy && TryBuildCustomNoobModel())
            {
                // Loaded from Resources/Model by owner/Noob slide/Noob_soldier/noob lv 1/noob
            }
            else
            {
                BuildLowPolyNoobModel();
            }
            PlaceOnTile(startTile);
            _visibilityRenderers = GetComponentsInChildren<Renderer>(true);
            _visibilityColliders = GetComponentsInChildren<Collider>(true);
            SetSelected(false);
            if (_visualRoot != null) _visualBaseLocalPosition = _visualRoot.localPosition;
            _lastMotionPosition = transform.position;
        }

        private void Update()
        {
            if (_visualRoot == null) return;
            float frameDistance = (transform.position - _lastMotionPosition).sqrMagnitude;
            _walkAnimationActive = IsMoving && frameDistance > 0.000001f;
            _lastMotionPosition = transform.position;

            _animationClock += Time.deltaTime * (_walkAnimationActive ? 9f : 2.5f);
            float wave = Mathf.Sin(_animationClock);
            float bob = _walkAnimationActive ? Mathf.Abs(wave) * 0.055f : wave * 0.018f;
            _visualRoot.localPosition = _visualBaseLocalPosition + Vector3.up * bob;

            if (_leftLeg != null && _rightLeg != null)
            {
                float stride = _walkAnimationActive ? wave * 28f : wave * 3f;
                _leftLeg.localRotation = Quaternion.Euler(stride, 0f, 0f);
                _rightLeg.localRotation = Quaternion.Euler(-stride, 0f, 0f);
            }
            if (_leftArm != null && _rightArm != null)
            {
                float swing = _walkAnimationActive ? -wave * 24f : wave * 4f;
                _leftArm.localRotation = Quaternion.Euler(swing, 0f, 0f);
                _rightArm.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            }
            if (_torso != null)
            {
                _torso.localRotation = Quaternion.Euler(0f, 0f, _walkAnimationActive ? wave * 2.5f : wave * 0.8f);
            }
        }

        public string GetPassiveIconsText()
        {
            List<string> icons = new List<string>();
            if (HasRadar) icons.Add(RadarLevel >= 2 ? "📡2" : "📡1");
            if (HasAmbushPassive) icons.Add("🌿");
            if (IsArtillery) icons.Add("🎯");
            if (IsVehicle) icons.Add("🛡️");
            if (IsAircraft) icons.Add("✈️");
            if (CanAttackAir) icons.Add("AA");
            return icons.Count > 0 ? string.Join(" ", icons.ToArray()) : "Không có";
        }

        public void SetSquad(List<SandboxUnit> squad)
        {
            _squad = squad;
        }

        public void EndPlayerTurnUpdate()
        {
            if (Morale < 100) Morale = Mathf.Min(100, Morale + 10);
            if (Fuel > 0) Fuel--;
            ApplySignalTurn();
        }

        public void ApplySignalTurn()
        {
            if (IsSignalCommander) { SignalPercent = 100f; return; }

            bool hasNearbyAlly = false;
            if (_squad != null && CurrentTile != null)
            {
                for (int i = 0; i < _squad.Count; i++)
                {
                    SandboxUnit ally = _squad[i];
                    if (ally == null || ally == this || ally.CurrentTile == null || ally.IsEnemy != IsEnemy) continue;
                    int distance = Mathf.Abs(ally.CurrentTile.GridX - CurrentTile.GridX) + Mathf.Abs(ally.CurrentTile.GridZ - CurrentTile.GridZ);
                    if (distance <= 3) { hasNearbyAlly = true; break; }
                }
            }

            float signalChange = hasNearbyAlly ? 20f : (HasRadar ? -7.5f : -15f);
            if (CurrentHp < MaxHp * 0.5f) signalChange -= HasRadar ? 5f : 10f;
            SignalPercent = Mathf.Clamp(SignalPercent + signalChange, 0f, 100f);
            CombatAbilityPercent = Mathf.RoundToInt(_baseCombatAbility * (0.5f + 0.5f * SignalPercent / 100f));
        }

        public void PlaceOnTile(SandboxTile tile)
        {
            if (tile == null || IsDead) return;
            CurrentTile = tile;
            transform.position = tile.GetWorldCenter(0f);
        }

        public void SetSelected(bool selected)
        {
            if (_selectionRing != null)
            {
                _selectionRing.SetActive(selected);
            }
        }

        public void SetVisibleToPlayer(bool visible)
        {
            if (_visibleToPlayer == visible) return;
            _visibleToPlayer = visible;

            if (_visibilityRenderers != null)
            {
                for (int i = 0; i < _visibilityRenderers.Length; i++)
                {
                    if (_visibilityRenderers[i] != null) _visibilityRenderers[i].enabled = visible;
                }
            }
            if (_visibilityColliders != null)
            {
                for (int i = 0; i < _visibilityColliders.Length; i++)
                {
                    if (_visibilityColliders[i] != null) _visibilityColliders[i].enabled = visible;
                }
            }
        }

        public void ToggleTestLowHp()
        {
            if (CurrentHp >= 50)
            {
                CurrentHp = 35;
                Morale = 40;
            }
            else
            {
                CurrentHp = MaxHp;
                Morale = 100;
            }
            UpdateConditionVisual();
        }

        public int GetEffectiveMoveRange()
        {
            if (CurrentTile != null && CurrentTile.Terrain == TerrainType.Mountain)
            {
                return Mathf.Min(RemainingMoves, 1);
            }
            return RemainingMoves;
        }

        public void ResetTurn()
        {
            if (IsDead) return;
            RemainingMoves = MoveRange;
            HasAttackedThisTurn = false;
            // Reset ammo/fuel after supply check at turn start
            if (Ammo < MaxAmmo) Ammo = MaxAmmo; // fully resupplied at turn start if not maxed
            if (Fuel < 1) Fuel = 1; // minimum fuel to allow movement
            Suppression = Mathf.Max(0, Suppression - 2); // partial suppression reset
        }

        public void SetSandboxRespawnEnabled(bool enabled)
        {
            _allowSandboxRespawn = enabled;
        }

        /// <summary>
        /// Consume 1 ammo when attacking. Returns true if ammo remains.
        /// </summary>
        public bool ConsumeAmmo()
        {
            if (Ammo <= 0) return false;
            Ammo--;
            return true;
        }

        /// <summary>
        /// Consume 1 fuel when moving. Returns true if movement allowed.
        /// </summary>
        public bool ConsumeFuel()
        {
            if (Fuel <= 0) return false;
            Fuel--;
            return true;
        }

        /// <summary>
        /// Apply suppression (6 points for infantry/towed). Pinned if suppression >= 6.
        /// </summary>
        public void ApplySuppression(int amount = 6)
        {
            Suppression += amount;
            if (Suppression >= 6 && IsEnemy == false) // only player units get pinned
            {
                // Pinned: cannot move next turn, will reset at turn start
            }
        }

        /// <summary>
        /// Heal suppression and morale at end of turn (called by controller).
        /// </summary>
        public void ResetSuppression()
        {
            Suppression = 0;
        }

        public int TakeDamage(int rawDamage)
        {
            if (rawDamage <= 0) return 0;
            if (!IsSignalCommander) SignalPercent = Mathf.Max(0f, SignalPercent - (HasRadar ? 4f : 8f));

            // NIC-2 Armor/AP formula: Base − 2×(Armor−AP), minimum 1 damage
            int armorEffect = Mathf.Max(0, Armor - AP);
            int reducedDamage = Mathf.Max(1, rawDamage - 2 * armorEffect);

            // Apply terrain damage reduction as additional modifier
            int tileReduction = CurrentTile != null ? CurrentTile.DamageReductionPercent : 0;
            if (tileReduction > 0)
            {
                reducedDamage = Mathf.RoundToInt(reducedDamage * (100 - tileReduction) / 100f);
            }

            int finalDamage = Mathf.Max(1, reducedDamage);
            CurrentHp = Mathf.Max(0, CurrentHp - finalDamage);
            if (CurrentHp == 0)
            {
                if (_allowSandboxRespawn)
                {
                    CurrentHp = MaxHp;
                }
                else
                {
                    IsDead = true;
                    CurrentTile = null;
                    Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
                    for (int i = 0; i < renderers.Length; i++) renderers[i].enabled = false;
                    Collider[] colliders = GetComponentsInChildren<Collider>(true);
                    for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = false;
                }
            }
            UpdateConditionVisual();
            return finalDamage;
        }

        public void AttackTarget(SandboxUnit target, int damage, Action<int> onCompleted)
        {
            if (IsMoving || target == null || HasAttackedThisTurn)
            {
                if (onCompleted != null) onCompleted(0);
                return;
            }

            HasAttackedThisTurn = true;
            if (!IsSignalCommander) damage = Mathf.RoundToInt(damage * (0.5f + 0.5f * SignalPercent / 100f));
            StartCoroutine(AttackRoutine(target, damage, onCompleted));
        }

        private IEnumerator AttackRoutine(SandboxUnit target, int damage, Action<int> onCompleted)
        {
            IsMoving = true;
            Vector3 startPos = transform.position;
            Vector3 targetPos = target.transform.position;
            Vector3 dir = targetPos - startPos;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(dir);
            }

            Vector3 muzzlePos = startPos + Vector3.up * (IsVehicle ? 0.75f : 0.95f) + dir.normalized * 0.45f;
            Vector3 hitPos = targetPos + Vector3.up * 0.65f;
            bool impactDone = false;
            int dealt = 0;

            SandboxEffects.PlayProjectileHit(muzzlePos, hitPos, IsVehicle, () =>
            {
                dealt = target.TakeDamage(damage);
                impactDone = true;
            });

            while (!impactDone)
            {
                yield return null;
            }

            IsMoving = false;
            if (onCompleted != null) onCompleted(dealt);
        }

        public void MoveAlongPath(List<SandboxTile> path, Action onCompleted)
        {
            if (IsMoving || path == null || path.Count < 2)
            {
                if (onCompleted != null) onCompleted();
                return;
            }

            if (_moveCoroutine != null) StopCoroutine(_moveCoroutine);
            _moveCoroutine = StartCoroutine(MoveRoutine(path, onCompleted));
        }

        private IEnumerator MoveRoutine(List<SandboxTile> path, Action onCompleted)
        {
            IsMoving = true;
            float speed = 4.5f;

            for (int i = 1; i < path.Count; i++)
            {
                SandboxTile nextTile = path[i];
                Vector3 targetPos = nextTile.GetWorldCenter(0f);
                Vector3 dir = targetPos - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                {
                    transform.rotation = Quaternion.LookRotation(dir);
                }

                float stalledFor = 0f;
                while ((transform.position - targetPos).sqrMagnitude > 0.002f)
                {
                    Vector3 beforeMove = transform.position;
                    transform.position = Vector3.MoveTowards(transform.position, targetPos, speed * Time.unscaledDeltaTime);
                    if ((transform.position - beforeMove).sqrMagnitude < 0.0000001f)
                    {
                        stalledFor += Time.unscaledDeltaTime;
                        if (stalledFor >= 0.75f)
                        {
                            // Recover the logical position if another component prevents
                            // continuous motion, rather than aborting the whole AI path.
                            transform.position = targetPos;
                            break;
                        }
                    }
                    else
                    {
                        stalledFor = 0f;
                    }
                    yield return null;
                }

                transform.position = targetPos;
                CurrentTile = nextTile;
                RemainingMoves = Mathf.Max(0, RemainingMoves - 1);

                // Vehicles must stop when entering a Slope tile (NIC-2 v0.6 rule).
                if (IsVehicle && nextTile.Terrain == TerrainType.Slope)
                {
                    RemainingMoves = 0;
                    break;
                }

                if (OnTileEntered != null && OnTileEntered(this))
                {
                    IsMoving = false;
                    _moveCoroutine = null;
                    if (onCompleted != null) onCompleted();
                    yield break;
                }
            }

            IsMoving = false;
            _moveCoroutine = null;
            if (onCompleted != null) onCompleted();
        }

        private void UpdateConditionVisual()
        {
            if (_headRenderer != null)
            {
                _headRenderer.material.color = IsWoundedOrPressured ? _woundedHeadColor : _normalHeadColor;
            }
        }

        private bool TryBuildVehicleModel(string resourcePath)
        {
            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null) return false;

            GameObject instance = Instantiate(prefab, transform, false);
            instance.name = "VehicleModel";

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }

                float maxDim = Mathf.Max(0.01f, Mathf.Max(bounds.size.x, bounds.size.z));
                float scale = 1.45f / maxDim;
                instance.transform.localScale = Vector3.one * scale;
                instance.transform.localPosition = new Vector3(-bounds.center.x * scale, -bounds.min.y * scale, -bounds.center.z * scale);
                _headRenderer = renderers[0];
            }

            BoxCollider col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.5f, 0f);
            col.size = new Vector3(1.2f, 1.0f, 1.4f);

            CreateSelectionRing();
            return true;
        }

        private bool TryBuildCustomNoobModel()
        {
            return TryBuildResourceModel("Model by owner/Noob slide/Noob_soldier/noob lv 1/noob", 1.55f, true);
        }

        private bool TryBuildResourceModel(string resourcePath, float desiredSize, bool recolor = false)
        {
            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null) return false;

            GameObject instance = Instantiate(prefab, transform, false);
            instance.name = "NoobModel";
            _visualRoot = instance.transform;
            // Fix 90-degree orientation offset from .obj export
            instance.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            Shader std = Shader.Find("Standard");
            Material noobMat = recolor ? MakeMat(std, _normalHeadColor) : null;

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (recolor) renderers[i].sharedMaterial = noobMat;
                }

                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }

                float height = Mathf.Max(0.01f, bounds.size.y);
                float scale = desiredSize / height;
                instance.transform.localScale = Vector3.one * scale;
                instance.transform.localPosition = new Vector3(-bounds.center.x * scale, -bounds.min.y * scale, -bounds.center.z * scale);
                _headRenderer = renderers[0];
            }

            BoxCollider col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.8f, 0f);
            col.size = new Vector3(0.8f, 1.6f, 0.8f);

            CreateSelectionRing();
            return true;
        }

        private void CreateSelectionRing()
        {
            Material ringMat = new Material(Shader.Find("Sprites/Default"));
            ringMat.color = new Color(0.25f, 0.9f, 1f, 0.85f);

            _selectionRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _selectionRing.name = "SelectionRing";
            _selectionRing.transform.SetParent(transform, false);
            _selectionRing.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            _selectionRing.transform.localScale = new Vector3(1.1f, 0.02f, 1.1f);
            Destroy(_selectionRing.GetComponent<Collider>());
            Renderer ringRenderer = _selectionRing.GetComponent<Renderer>();
            ringRenderer.sharedMaterial = ringMat;
            ringRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void BuildLowPolyAircraftModel()
        {
            GameObject root = new GameObject("VisualRoot");
            root.transform.SetParent(transform, false);
            _visualRoot = root.transform;

            Shader shader = Shader.Find("Standard");
            Shader fallback = shader != null ? shader : Shader.Find("Diffuse");
            Material bodyMat = new Material(fallback);
            bodyMat.color = IsEnemy ? new Color(0.82f, 0.24f, 0.24f) : new Color(0.24f, 0.56f, 0.88f);
            Material wingMat = new Material(fallback);
            wingMat.color = IsEnemy ? new Color(0.45f, 0.16f, 0.16f) : new Color(0.82f, 0.88f, 0.94f);
            Material cockpitMat = new Material(fallback);
            cockpitMat.color = new Color(0.18f, 0.86f, 0.96f);

            float alt = 1.65f;
            CreatePart("Fuselage", new Vector3(0f, alt, 0f), new Vector3(0.26f, 0.22f, 1.05f), bodyMat, true);
            CreatePart("MainWing", new Vector3(0f, alt, -0.05f), new Vector3(1.25f, 0.06f, 0.34f), wingMat, true);
            CreatePart("TailWing", new Vector3(0f, alt, -0.45f), new Vector3(0.55f, 0.05f, 0.18f), wingMat, false);
            CreatePart("TailFin", new Vector3(0f, alt + 0.16f, -0.44f), new Vector3(0.06f, 0.30f, 0.22f), bodyMat, false);
            GameObject cockpit = CreatePart("Cockpit", new Vector3(0f, alt + 0.14f, 0.18f), new Vector3(0.18f, 0.12f, 0.26f), cockpitMat, false);
            _headRenderer = cockpit.GetComponent<Renderer>();
        }

        private void BuildLowPolyNoobModel()
        {
            GameObject visualContainer = new GameObject("VisualRoot");
            visualContainer.transform.SetParent(transform, false);
            _visualRoot = visualContainer.transform;

            Shader std = Shader.Find("Standard");
            Material yellow = MakeMat(std, _normalHeadColor);
            Material blue = MakeMat(std, HasRadar
                ? new Color(0.08f, 0.62f, 0.82f)
                : (IsArtillery ? new Color(0.48f, 0.38f, 0.24f) : new Color(0.16f, 0.45f, 0.85f)));
            Material green = MakeMat(std, new Color(0.28f, 0.65f, 0.25f));
            Material ringMat = new Material(Shader.Find("Sprites/Default"));
            ringMat.color = new Color(0.25f, 0.9f, 1f, 0.85f);

            // Legs
            _leftLeg = CreatePart("LeftLeg", new Vector3(-0.14f, 0.28f, 0f), new Vector3(0.22f, 0.56f, 0.24f), green, false).transform;
            _rightLeg = CreatePart("RightLeg", new Vector3(0.14f, 0.28f, 0f), new Vector3(0.22f, 0.56f, 0.24f), green, false).transform;

            // Torso
            _torso = CreatePart("Torso", new Vector3(0f, 0.84f, 0f), new Vector3(0.52f, 0.56f, 0.28f), blue, true).transform;

            // Arms
            _leftArm = CreatePart("LeftArm", new Vector3(-0.38f, 0.84f, 0f), new Vector3(0.20f, 0.52f, 0.22f), yellow, false).transform;
            _rightArm = CreatePart("RightArm", new Vector3(0.38f, 0.84f, 0f), new Vector3(0.20f, 0.52f, 0.22f), yellow, false).transform;

            // Head
            GameObject head = CreatePart("Head", new Vector3(0f, 1.32f, 0f), new Vector3(0.36f, 0.36f, 0.36f), yellow, true);
            _headRenderer = head.GetComponent<Renderer>();

            if (HasRadar)
            {
                Material radarMat = MakeMat(std, new Color(0.20f, 0.88f, 1f));
                CreatePart("RadarAntenna", new Vector3(0f, 1.60f, -0.12f), new Vector3(0.055f, 0.36f, 0.055f), radarMat, false);
                CreatePart("RadarDish", new Vector3(0f, 1.78f, -0.12f), new Vector3(0.34f, 0.08f, 0.34f), radarMat, false);
            }

            // Selection Ring
            _selectionRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _selectionRing.name = "SelectionRing";
            _selectionRing.transform.SetParent(_visualRoot, false);
            _selectionRing.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            _selectionRing.transform.localScale = new Vector3(1.1f, 0.02f, 1.1f);
            Destroy(_selectionRing.GetComponent<Collider>());
            Renderer ringRenderer = _selectionRing.GetComponent<Renderer>();
            ringRenderer.sharedMaterial = ringMat;
            ringRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private GameObject CreatePart(string partName, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = partName;
            go.transform.SetParent(_visualRoot != null ? _visualRoot : transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider)
            {
                Destroy(go.GetComponent<Collider>());
            }
            return go;
        }

        private Material MakeMat(Shader shader, Color color)
        {
            Material mat = new Material(shader != null ? shader : Shader.Find("Diffuse"));
            mat.color = color;
            return mat;
        }
    }
}
