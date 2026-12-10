using UnityEngine;

namespace NIC2.Prototype
{
    public enum TerrainType
    {
        Normal,
        Mountain,
        Tree,
        Wall
    }

    /// <summary>
    /// Represents a single tactical tile on the sandbox test battlefield.
    /// </summary>
    public class SandboxTile : MonoBehaviour
    {
        public int GridX { get; private set; }
        public int GridZ { get; private set; }
        public TerrainType Terrain { get; private set; }
        public bool IsBlocked { get { return Terrain == TerrainType.Wall; } }
        public bool IsMoveReachable { get; private set; }
        public bool IsAttackable { get; private set; }
        public bool IsSelectedAura { get; private set; }
        public bool IsVisionVisible { get; private set; }
        public bool IsRadarCovered { get; private set; }
        public bool IsArtilleryDeadZone { get; private set; }

        public int DamageReductionPercent
        {
            get
            {
                if (Terrain == TerrainType.Mountain) return 40;
                if (Terrain == TerrainType.Tree) return 20;
                return 0;
            }
        }

        private Renderer _overlayRenderer;
        private Material _overlayMaterial;

        private static readonly Color ColorHidden = new Color(1f, 1f, 1f, 0f);
        // Translucent white as specified in READ ME FIRST.md for reachable movement tiles.
        private static readonly Color ColorMoveRange = new Color(1f, 1f, 1f, 0.38f);
        private static readonly Color ColorHover = new Color(1f, 1f, 0.65f, 0.6f);
        // Red cells/tiles indicate valid attack targets (READ ME FIRST.md).
        private static readonly Color ColorAttackRange = new Color(1f, 0.12f, 0.10f, 0.72f);
        private static readonly Color ColorSelectedAura = new Color(1f, 0.85f, 0.15f, 0.65f);
        private static readonly Color ColorRadar = new Color(0.30f, 0.78f, 1f, 0.34f);
        private static readonly Color ColorArtilleryDeadZone = new Color(0.20f, 0.86f, 0.34f, 0.58f);

        public void Initialize(int x, int z, TerrainType terrain, Renderer overlayRenderer)
        {
            GridX = x;
            GridZ = z;
            Terrain = terrain;
            _overlayRenderer = overlayRenderer;

            if (_overlayRenderer != null)
            {
                _overlayMaterial = _overlayRenderer.material;
                SetMoveReachable(false);
            }
        }

        public Vector3 GetWorldCenter(float yOffset = 0f)
        {
            Vector3 pos = transform.position;
            return new Vector3(pos.x, pos.y + yOffset, pos.z);
        }

        public void SetSelectedAura(bool selected)
        {
            IsSelectedAura = selected && !IsBlocked;
            UpdateOverlayVisual(false);
        }

        public void SetVisionVisible(bool visible)
        {
            IsVisionVisible = visible && !IsBlocked;
            UpdateOverlayVisual(false);
        }

        public void SetRadarCovered(bool covered)
        {
            IsRadarCovered = covered && !IsBlocked;
            UpdateOverlayVisual(false);
        }

        public void SetArtilleryDeadZone(bool inDeadZone)
        {
            IsArtilleryDeadZone = inDeadZone && !IsBlocked;
            UpdateOverlayVisual(false);
        }

        public void SetMoveReachable(bool reachable)
        {
            IsMoveReachable = reachable && !IsBlocked;
            if (IsMoveReachable) IsAttackable = false;
            UpdateOverlayVisual(false);
        }

        public void SetAttackable(bool attackable)
        {
            IsAttackable = attackable && !IsBlocked;
            if (IsAttackable) IsMoveReachable = false;
            UpdateOverlayVisual(false);
        }

        public void SetHovered(bool hovered)
        {
            if (!IsMoveReachable && !IsAttackable) return;
            UpdateOverlayVisual(hovered);
        }

        private void UpdateOverlayVisual(bool hovered)
        {
            if (_overlayRenderer == null || _overlayMaterial == null) return;

            if (!IsMoveReachable && !IsAttackable && !IsSelectedAura && !IsRadarCovered && !IsArtilleryDeadZone)
            {
                _overlayRenderer.enabled = false;
                _overlayMaterial.color = ColorHidden;
                return;
            }

            _overlayRenderer.enabled = true;
            if (IsSelectedAura)
            {
                _overlayMaterial.color = ColorSelectedAura;
            }
            else if (IsAttackable)
            {
                _overlayMaterial.color = hovered ? new Color(1f, 0.35f, 0.35f, 0.72f) : ColorAttackRange;
            }
            else if (IsArtilleryDeadZone)
            {
                _overlayMaterial.color = ColorArtilleryDeadZone;
            }
            else if (IsMoveReachable)
            {
                _overlayMaterial.color = hovered ? ColorHover : ColorMoveRange;
            }
            else if (IsRadarCovered)
            {
                _overlayMaterial.color = ColorRadar;
            }
        }
    }
}
