using UnityEngine;

namespace NIC2.Prototype
{
    public enum SandboxBaseType
    {
        LandBase = 0,
        Airbase = 1
    }

    /// <summary>
    /// Base / Airbase for producing units in the NIC-2 sandbox.
    /// Land bases summon infantry/vehicles; Airbases summon aircraft only.
    /// </summary>
    public class SandboxBase : MonoBehaviour
    {
        public SandboxTile BaseTile { get; private set; }
        public bool IsEnemyBase { get; private set; }
        public bool IsNeutralBase { get; private set; }
        public SandboxBaseType BaseType { get; private set; }
        private Renderer _baseRenderer;

        public void Initialize(SandboxTile tile, bool isEnemyBase = false, bool isNeutralBase = false,
            SandboxBaseType baseType = SandboxBaseType.LandBase)
        {
            IsEnemyBase = isEnemyBase;
            IsNeutralBase = isNeutralBase;
            BaseType = baseType;
            BaseTile = tile;
            if (tile != null)
            {
                transform.position = tile.GetWorldCenter(0f);
            }

            Shader std = Shader.Find("Standard");
            Shader fallback = std != null ? std : Shader.Find("Diffuse");

            if (baseType == SandboxBaseType.Airbase)
            {
                GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pad.name = "AirbasePad";
                pad.transform.SetParent(transform, false);
                pad.transform.localPosition = new Vector3(0f, 0.14f, 0f);
                pad.transform.localScale = new Vector3(1.38f, 0.28f, 1.38f);
                Renderer r = pad.GetComponent<Renderer>();
                Material mat = new Material(fallback);
                mat.color = isEnemyBase ? new Color(0.55f, 0.18f, 0.22f)
                    : (isNeutralBase ? new Color(0.45f, 0.45f, 0.35f) : new Color(0.18f, 0.42f, 0.62f));
                r.sharedMaterial = mat;
                _baseRenderer = r;

                GameObject stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                stripe.name = "RunwayStripe";
                stripe.transform.SetParent(transform, false);
                stripe.transform.localPosition = new Vector3(0f, 0.29f, 0f);
                stripe.transform.localScale = new Vector3(0.18f, 0.04f, 1.15f);
                Collider stripeCol = stripe.GetComponent<Collider>();
                if (stripeCol != null) Destroy(stripeCol);
                Material stripeMat = new Material(fallback);
                stripeMat.color = new Color(0.95f, 0.85f, 0.25f);
                stripe.GetComponent<Renderer>().sharedMaterial = stripeMat;

                GameObject tower = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tower.name = "ControlTower";
                tower.transform.SetParent(transform, false);
                tower.transform.localPosition = new Vector3(0.42f, 0.65f, 0.42f);
                tower.transform.localScale = new Vector3(0.28f, 0.9f, 0.28f);
                Collider towerCol = tower.GetComponent<Collider>();
                if (towerCol != null) Destroy(towerCol);
                Material towerMat = new Material(fallback);
                towerMat.color = new Color(0.82f, 0.88f, 0.94f);
                tower.GetComponent<Renderer>().sharedMaterial = towerMat;
                return;
            }

            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "BaseBox";
            box.transform.SetParent(transform, false);
            box.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            box.transform.localScale = new Vector3(1.1f, 1.1f, 1.1f);

            Renderer baseR = box.GetComponent<Renderer>();
            Material baseMat = new Material(fallback);
            baseMat.color = isEnemyBase ? new Color(0.82f, 0.18f, 0.16f)
                : (isNeutralBase ? new Color(0.86f, 0.70f, 0.20f) : new Color(0.16f, 0.75f, 0.25f));
            baseR.sharedMaterial = baseMat;
            _baseRenderer = baseR;
        }

        public void CaptureForPlayer()
        {
            IsNeutralBase = false;
            IsEnemyBase = false;
            if (_baseRenderer != null)
            {
                _baseRenderer.material.color = BaseType == SandboxBaseType.Airbase
                    ? new Color(0.18f, 0.42f, 0.62f)
                    : new Color(0.16f, 0.75f, 0.25f);
            }
        }
    }
}
