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
        public bool IsArtillery { get; private set; }
        public bool HasAttackedThisTurn { get; private set; }
        public SandboxTile CurrentTile { get; private set; }
        public bool IsMoving { get; private set; }
        public bool IsDead { get; private set; }
        public System.Func<SandboxUnit, bool> OnTileEntered;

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

        public void Initialize(SandboxTile startTile, bool isEnemy = false)
        {
            Initialize(startTile, isEnemy ? SandboxSoldierProfile.GuestAi : SandboxSoldierProfile.AllRounder, isEnemy);
        }

        public void Initialize(SandboxTile startTile, SandboxSoldierProfile profile, bool isEnemy = false)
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
            IsArtillery = profile.IsArtillery;
            HasAttackedThisTurn = false;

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

            if (!isEnemy && TryBuildCustomNoobModel())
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

        public void SetSquad(List<SandboxUnit> squad)
        {
            _squad = squad;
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
        }

        public void SetSandboxRespawnEnabled(bool enabled)
        {
            _allowSandboxRespawn = enabled;
        }

        public int TakeDamage(int rawDamage)
        {
            if (rawDamage <= 0) return 0;
            if (!IsSignalCommander) SignalPercent = Mathf.Max(0f, SignalPercent - (HasRadar ? 4f : 8f));
            int reduction = CurrentTile != null ? CurrentTile.DamageReductionPercent : 0;
            int finalDamage = Mathf.Max(1, Mathf.RoundToInt(rawDamage * (100 - reduction) / 100f));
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

            Vector3 lungePos = startPos + dir.normalized * 0.45f;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 8f;
                transform.position = Vector3.Lerp(startPos, lungePos, t);
                yield return null;
            }

            int dealt = target.TakeDamage(damage);

            t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 8f;
                transform.position = Vector3.Lerp(lungePos, startPos, t);
                yield return null;
            }

            transform.position = startPos;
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

        private bool TryBuildCustomNoobModel()
        {
            GameObject prefab = Resources.Load<GameObject>("Model by owner/Noob slide/Noob_soldier/noob lv 1/noob");
            if (prefab == null) return false;

            GameObject instance = Instantiate(prefab, transform, false);
            instance.name = "NoobModel";
            _visualRoot = instance.transform;
            // Fix 90-degree orientation offset from .obj export
            instance.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            Shader std = Shader.Find("Standard");
            Material noobMat = MakeMat(std, _normalHeadColor);

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    renderers[i].sharedMaterial = noobMat;
                }

                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }

                float height = Mathf.Max(0.01f, bounds.size.y);
                float scale = 1.55f / height;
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
