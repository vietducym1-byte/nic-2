using UnityEngine;

namespace NIC2.Prototype
{
    /// <summary>
    /// Simple green-box Base for producing test units in the NIC-2 sandbox.
    /// </summary>
    public class SandboxBase : MonoBehaviour
    {
        public SandboxTile BaseTile { get; private set; }
        public bool IsEnemyBase { get; private set; }

        public void Initialize(SandboxTile tile, bool isEnemyBase = false)
        {
            IsEnemyBase = isEnemyBase;
            BaseTile = tile;
            if (tile != null)
            {
                transform.position = tile.GetWorldCenter(0f);
            }

            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "BaseBox";
            box.transform.SetParent(transform, false);
            box.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            box.transform.localScale = new Vector3(1.1f, 1.1f, 1.1f);

            Renderer r = box.GetComponent<Renderer>();
            Shader std = Shader.Find("Standard");
            Material mat = new Material(std != null ? std : Shader.Find("Diffuse"));
            mat.color = isEnemyBase ? new Color(0.82f, 0.18f, 0.16f) : new Color(0.16f, 0.75f, 0.25f);
            r.sharedMaterial = mat;
        }
    }
}
