using System.Collections.Generic;
using UnityEngine;

namespace NIC2.Prototype
{
    /// <summary>
    /// Generates and manages a small, low-poly 8x8 test battlefield for NIC-2 sandbox verification.
    /// </summary>
    public class SandboxBattlefield : MonoBehaviour
    {
        public int Width { get; private set; }
        public int Height { get; private set; }
        public float TileSize { get; private set; }

        private SandboxTile[,] _tiles;
        private Shader _unlitTransparentShader;
        private Shader _diffuseShader;
        private LineRenderer _pathLine;
        private GameObject _arrowHead;
        private GameObject _visionOutline;
        private Mesh _visionOutlineMesh;
        private Material _visionOutlineMaterial;
        private GameObject _attackPreviewRoot;
        private Mesh _clearShotMesh;
        private Mesh _blockedShotMesh;

        public void BuildGrid(int width = 8, int height = 8, float tileSize = 1.5f, bool campaignMap = false)
        {
            Width = width;
            Height = height;
            TileSize = tileSize;
            _tiles = new SandboxTile[width, height];

            _unlitTransparentShader = Shader.Find("Sprites/Default");
            _diffuseShader = Shader.Find("Standard");
            CreatePathArrow();
            CreateVisionOutline();
            CreateAttackPreview();

            // Fixed terrain layout for testing: Walls (obstacles), Mountains (-40% DMG, 1 move), Trees (-20% DMG).
            Dictionary<Vector2Int, TerrainType> terrainMap = campaignMap
                ? new Dictionary<Vector2Int, TerrainType>
                {
                    { new Vector2Int(2, 2), TerrainType.Tree }, { new Vector2Int(2, 3), TerrainType.Tree },
                    { new Vector2Int(4, 2), TerrainType.Mountain }, { new Vector2Int(4, 3), TerrainType.Mountain },
                    { new Vector2Int(5, 5), TerrainType.Wall }, { new Vector2Int(5, 6), TerrainType.Wall },
                    { new Vector2Int(7, 3), TerrainType.Tree }, { new Vector2Int(8, 5), TerrainType.Mountain }
                }
                : new Dictionary<Vector2Int, TerrainType>
            {
                { new Vector2Int(3, 3), TerrainType.Wall },
                { new Vector2Int(3, 4), TerrainType.Wall },
                { new Vector2Int(5, 2), TerrainType.Wall },
                { new Vector2Int(2, 2), TerrainType.Mountain },
                { new Vector2Int(4, 5), TerrainType.Mountain },
                { new Vector2Int(2, 5), TerrainType.Tree },
                { new Vector2Int(4, 2), TerrainType.Tree },
                { new Vector2Int(6, 4), TerrainType.Tree }
            };

            Material matEven = CreateSimpleMaterial(new Color(0.28f, 0.42f, 0.27f));
            Material matOdd = CreateSimpleMaterial(new Color(0.24f, 0.37f, 0.24f));
            Material matWall = CreateSimpleMaterial(new Color(0.45f, 0.45f, 0.48f));
            Material matMountain = CreateSimpleMaterial(new Color(0.48f, 0.36f, 0.26f));
            Material matTrunk = CreateSimpleMaterial(new Color(0.42f, 0.26f, 0.14f));
            Material matLeaves = CreateSimpleMaterial(new Color(0.14f, 0.52f, 0.18f));

            for (int x = 0; x < width; x++)
            {
                for (int z = 0; z < height; z++)
                {
                    Vector2Int coord = new Vector2Int(x, z);
                    TerrainType terrain = terrainMap.ContainsKey(coord) ? terrainMap[coord] : TerrainType.Normal;
                    Vector3 worldPos = new Vector3(x * tileSize, 0f, z * tileSize);

                    GameObject tileObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tileObj.name = string.Format("Tile_{0}_{1}_{2}", x, z, terrain);
                    tileObj.transform.SetParent(transform, false);
                    tileObj.transform.position = worldPos + new Vector3(0f, -0.1f, 0f);
                    tileObj.transform.localScale = new Vector3(tileSize * 0.96f, 0.2f, tileSize * 0.96f);

                    Renderer baseRenderer = tileObj.GetComponent<Renderer>();
                    baseRenderer.sharedMaterial = terrain == TerrainType.Mountain
                        ? matMountain
                        : (((x + z) % 2 == 0) ? matEven : matOdd);

                    // Overlay quad for translucent white movement range / red attack range.
                    GameObject overlayObj = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    overlayObj.name = "MoveOverlay";
                    overlayObj.transform.SetParent(tileObj.transform, false);
                    overlayObj.transform.localPosition = new Vector3(0f, 0.55f, 0f);
                    overlayObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    overlayObj.transform.localScale = new Vector3(0.92f, 0.92f, 1f);
                    Destroy(overlayObj.GetComponent<Collider>());

                    Renderer overlayRenderer = overlayObj.GetComponent<Renderer>();
                    overlayRenderer.sharedMaterial = new Material(_unlitTransparentShader);
                    overlayRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    overlayRenderer.receiveShadows = false;

                    if (terrain == TerrainType.Wall)
                    {
                        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        wall.name = "WallObstacle";
                        wall.transform.SetParent(tileObj.transform, false);
                        wall.transform.localPosition = new Vector3(0f, 3.0f, 0f);
                        wall.transform.localScale = new Vector3(0.88f, 5.0f, 0.88f);
                        wall.GetComponent<Renderer>().sharedMaterial = matWall;
                    }
                    else if (terrain == TerrainType.Mountain)
                    {
                        GameObject peak = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        peak.name = "MountainProp";
                        peak.transform.SetParent(tileObj.transform, false);
                        peak.transform.localPosition = new Vector3(0.28f, 1.2f, 0.28f);
                        peak.transform.localScale = new Vector3(0.32f, 1.6f, 0.32f);
                        Destroy(peak.GetComponent<Collider>());
                        peak.GetComponent<Renderer>().sharedMaterial = matMountain;
                    }
                    else if (terrain == TerrainType.Tree)
                    {
                        GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        trunk.name = "TreeTrunk";
                        trunk.transform.SetParent(tileObj.transform, false);
                        trunk.transform.localPosition = new Vector3(-0.28f, 1.5f, -0.28f);
                        trunk.transform.localScale = new Vector3(0.14f, 2.2f, 0.14f);
                        Destroy(trunk.GetComponent<Collider>());
                        trunk.GetComponent<Renderer>().sharedMaterial = matTrunk;

                        GameObject leaves = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        leaves.name = "TreeLeaves";
                        leaves.transform.SetParent(tileObj.transform, false);
                        leaves.transform.localPosition = new Vector3(-0.28f, 3.0f, -0.28f);
                        leaves.transform.localScale = new Vector3(0.42f, 1.8f, 0.42f);
                        Destroy(leaves.GetComponent<Collider>());
                        leaves.GetComponent<Renderer>().sharedMaterial = matLeaves;
                    }

                    SandboxTile tile = tileObj.AddComponent<SandboxTile>();
                    tile.Initialize(x, z, terrain, overlayRenderer);
                    _tiles[x, z] = tile;
                }
            }
        }

        public SandboxTile GetTile(int x, int z)
        {
            if (x < 0 || z < 0 || x >= Width || z >= Height) return null;
            return _tiles[x, z];
        }

        public void ClearMoveRange()
        {
            if (_tiles == null) return;
            for (int x = 0; x < Width; x++)
            {
                for (int z = 0; z < Height; z++)
                {
                    _tiles[x, z].SetMoveReachable(false);
                    _tiles[x, z].SetAttackable(false);
                    _tiles[x, z].SetSelectedAura(false);
                    _tiles[x, z].SetArtilleryDeadZone(false);
                }
            }
            HidePathArrow();
            if (_attackPreviewRoot != null) _attackPreviewRoot.SetActive(false);
        }

        public void HighlightAttackRange(SandboxTile center, int range, List<SandboxUnit> units = null,
            int minimumRange = 0, SandboxUnit attacker = null, bool requiresRadarSupport = false)
        {
            ClearMoveRange();
            if (center == null || range <= 0) return;

            List<Vector3> clearVertices = new List<Vector3>();
            List<int> clearTriangles = new List<int>();
            List<Vector3> blockedVertices = new List<Vector3>();
            List<int> blockedTriangles = new List<int>();

            for (int x = 0; x < Width; x++)
            {
                for (int z = 0; z < Height; z++)
                {
                    int dist = Mathf.Abs(x - center.GridX) + Mathf.Abs(z - center.GridZ);
                    SandboxTile target = _tiles[x, z];
                    if (dist <= 0 || dist > range) continue;

                    if (dist < minimumRange)
                    {
                        target.SetArtilleryDeadZone(true);
                        continue;
                    }

                    // Artillery is guided by allied radar and ignores cover along the shot path.
                    bool clearShot = !target.IsBlocked &&
                        (requiresRadarSupport || HasLineOfSight(center, target, units, attacker));
                    bool radarSupport = !requiresRadarSupport || HasRadarCoverage(target, attacker, units);
                    if (clearShot && radarSupport)
                    {
                        target.SetAttackable(true);
                        Vector3 from = center.GetWorldCenter(0.9f);
                        Vector3 to = target.GetWorldCenter(0.16f);
                        AddLineQuad(clearVertices, clearTriangles, from, to, TileSize * 0.012f);
                    }
                    else if (!clearShot)
                    {
                        Vector3 markCenter = target.GetWorldCenter(0.035f);
                        float half = TileSize * 0.22f;
                        AddLineQuad(blockedVertices, blockedTriangles,
                            markCenter + new Vector3(-half, 0f, -half), markCenter + new Vector3(half, 0f, half), TileSize * 0.035f);
                        AddLineQuad(blockedVertices, blockedTriangles,
                            markCenter + new Vector3(-half, 0f, half), markCenter + new Vector3(half, 0f, -half), TileSize * 0.035f);
                    }
                }
            }

            SetMesh(_clearShotMesh, clearVertices, clearTriangles);
            SetMesh(_blockedShotMesh, blockedVertices, blockedTriangles);
            _attackPreviewRoot.SetActive(clearVertices.Count > 0 || blockedVertices.Count > 0);
        }

        public bool CanAttackTile(SandboxTile center, SandboxTile target, int range, int minimumRange,
            SandboxUnit attacker, List<SandboxUnit> units, bool requiresRadarSupport)
        {
            if (center == null || target == null || target.IsBlocked) return false;
            int distance = Mathf.Abs(center.GridX - target.GridX) + Mathf.Abs(center.GridZ - target.GridZ);
            if (distance < Mathf.Max(1, minimumRange) || distance > range) return false;

            if (attacker != null && units != null)
            {
                for (int i = 0; i < units.Count; i++)
                {
                    SandboxUnit occupant = units[i];
                    if (occupant == null || occupant.IsDead || occupant.CurrentTile != target || occupant.IsEnemy == attacker.IsEnemy)
                        continue;
                    if (!attacker.CanAttackTarget(occupant)) return false;
                }
            }

            if (!requiresRadarSupport && !HasLineOfSight(center, target, units, attacker)) return false;
            return !requiresRadarSupport || HasRadarCoverage(target, attacker, units);
        }

        private bool HasRadarCoverage(SandboxTile target, SandboxUnit attacker, List<SandboxUnit> units)
        {
            if (target == null || attacker == null || units == null) return false;
            for (int i = 0; i < units.Count; i++)
            {
                SandboxUnit radar = units[i];
                if (radar == null || !radar.HasActiveRadar || radar.IsEnemy != attacker.IsEnemy || radar.CurrentTile == null)
                    continue;
                if (IsInRadarRange(radar, target) && HasLineOfSight(radar.CurrentTile, target)) return true;
            }
            return false;
        }

        private bool IsInRadarRange(SandboxUnit radar, SandboxTile target)
        {
            if (radar == null || radar.CurrentTile == null || target == null) return false;
            int dx = Mathf.Abs(radar.CurrentTile.GridX - target.GridX);
            int dz = Mathf.Abs(radar.CurrentTile.GridZ - target.GridZ);
            int manhattan = dx + dz;
            if (manhattan == 0) return false;
            if (radar.RadarLevel >= 2)
            {
                // Radar 2: extends 1 more tile (range 2) and opens 1 diagonal tile (dx=1, dz=1 -> manhattan=2)
                return manhattan <= 2;
            }
            // Radar 1: adjacent to unit (range 1)
            return manhattan == 1;
        }

        private void CreateAttackPreview()
        {
            _attackPreviewRoot = new GameObject("AttackLineOfSightPreview");
            _attackPreviewRoot.transform.SetParent(transform, false);
            _clearShotMesh = CreatePreviewMesh("ClearShotRays", new Color(1f, 0.12f, 0.08f, 0.92f));
            _blockedShotMesh = CreatePreviewMesh("BlockedShotX", new Color(0.025f, 0.025f, 0.03f, 1f));
            _attackPreviewRoot.SetActive(false);
        }

        private Mesh CreatePreviewMesh(string objectName, Color color)
        {
            GameObject child = new GameObject(objectName);
            child.transform.SetParent(_attackPreviewRoot.transform, false);
            Mesh mesh = new Mesh();
            mesh.name = objectName;
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = child.AddComponent<MeshRenderer>();
            Material material = new Material(_unlitTransparentShader);
            material.color = color;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            return mesh;
        }

        private void SetMesh(Mesh mesh, List<Vector3> vertices, List<int> triangles)
        {
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        private void AddLineQuad(List<Vector3> vertices, List<int> triangles, Vector3 start, Vector3 end, float halfWidth)
        {
            Vector3 side = Vector3.Cross(end - start, Vector3.up).normalized * halfWidth;
            int first = vertices.Count;
            vertices.Add(start - side);
            vertices.Add(start + side);
            vertices.Add(end + side);
            vertices.Add(end - side);
            triangles.Add(first);
            triangles.Add(first + 1);
            triangles.Add(first + 2);
            triangles.Add(first);
            triangles.Add(first + 2);
            triangles.Add(first + 3);
        }

        public void HighlightVisionRange(SandboxTile center, int range)
        {
            if (_tiles == null || center == null || range <= 0) return;

            bool[,] visibleTiles = new bool[Width, Height];

            for (int x = 0; x < Width; x++)
            {
                for (int z = 0; z < Height; z++)
                {
                    SandboxTile tile = _tiles[x, z];
                    int distance = Mathf.Abs(x - center.GridX) + Mathf.Abs(z - center.GridZ);
                    bool visible = distance <= range && HasLineOfSight(center, tile);
                    tile.SetVisionVisible(visible);
                    visibleTiles[x, z] = visible;
                }
            }
            RebuildVisionOutline(visibleTiles);
        }

        public void HighlightCombinedVision(List<SandboxUnit> observers)
        {
            if (_tiles == null) return;
            bool[,] visibleTiles = new bool[Width, Height];

            for (int x = 0; x < Width; x++)
            {
                for (int z = 0; z < Height; z++)
                {
                    SandboxTile tile = _tiles[x, z];
                    bool visible = false;
                    bool radarCovered = false;
                    if (observers != null)
                    {
                        for (int i = 0; i < observers.Count; i++)
                        {
                            SandboxUnit observer = observers[i];
                            if (observer == null || observer.CurrentTile == null) continue;
                            int distance = Mathf.Abs(x - observer.CurrentTile.GridX) + Mathf.Abs(z - observer.CurrentTile.GridZ);
                            bool hasSight = distance <= observer.VisionRange && HasLineOfSight(observer.CurrentTile, tile);
                            if (hasSight)
                            {
                                visible = true;
                                if (observer.HasActiveRadar) radarCovered = true;
                            }
                        }
                    }
                    tile.SetVisionVisible(visible);
                    tile.SetRadarCovered(radarCovered);
                    visibleTiles[x, z] = visible;
                }
            }

            RebuildVisionOutline(visibleTiles);
        }

        private void CreateVisionOutline()
        {
            _visionOutline = new GameObject("VisionRangeOutline");
            _visionOutline.transform.SetParent(transform, false);
            MeshFilter filter = _visionOutline.AddComponent<MeshFilter>();
            MeshRenderer renderer = _visionOutline.AddComponent<MeshRenderer>();
            _visionOutlineMesh = new Mesh();
            _visionOutlineMesh.name = "Vision Range Border";
            filter.sharedMesh = _visionOutlineMesh;
            _visionOutlineMaterial = new Material(_unlitTransparentShader);
            _visionOutlineMaterial.color = new Color(0.08f, 0.55f, 1f, 0.95f);
            renderer.sharedMaterial = _visionOutlineMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _visionOutline.SetActive(false);
        }

        private void RebuildVisionOutline(bool[,] visibleTiles)
        {
            if (_visionOutline == null || _visionOutlineMesh == null) return;

            List<Vector3> vertices = new List<Vector3>();
            List<int> triangles = new List<int>();
            float half = TileSize * 0.5f;
            float lineHalfWidth = TileSize * 0.018f;
            float y = 0.035f;

            for (int x = 0; x < Width; x++)
            {
                for (int z = 0; z < Height; z++)
                {
                    if (!visibleTiles[x, z]) continue;
                    Vector3 center = _tiles[x, z].transform.position;
                    center.y = y;
                    if (!IsVisibleAt(visibleTiles, x, z + 1)) AddBorderSegment(vertices, triangles, center + new Vector3(-half, 0f, half), center + new Vector3(half, 0f, half), lineHalfWidth);
                    if (!IsVisibleAt(visibleTiles, x + 1, z)) AddBorderSegment(vertices, triangles, center + new Vector3(half, 0f, half), center + new Vector3(half, 0f, -half), lineHalfWidth);
                    if (!IsVisibleAt(visibleTiles, x, z - 1)) AddBorderSegment(vertices, triangles, center + new Vector3(half, 0f, -half), center + new Vector3(-half, 0f, -half), lineHalfWidth);
                    if (!IsVisibleAt(visibleTiles, x - 1, z)) AddBorderSegment(vertices, triangles, center + new Vector3(-half, 0f, -half), center + new Vector3(-half, 0f, half), lineHalfWidth);
                }
            }

            _visionOutlineMesh.Clear();
            _visionOutlineMesh.SetVertices(vertices);
            _visionOutlineMesh.SetTriangles(triangles, 0);
            _visionOutlineMesh.RecalculateBounds();
            _visionOutline.SetActive(vertices.Count > 0);
        }

        private bool IsVisibleAt(bool[,] visibleTiles, int x, int z)
        {
            return x >= 0 && z >= 0 && x < Width && z < Height && visibleTiles[x, z];
        }

        private void AddBorderSegment(List<Vector3> vertices, List<int> triangles, Vector3 start, Vector3 end, float halfWidth)
        {
            Vector3 side = Vector3.Cross(end - start, Vector3.up).normalized * halfWidth;
            int first = vertices.Count;
            vertices.Add(start - side);
            vertices.Add(start + side);
            vertices.Add(end + side);
            vertices.Add(end - side);
            triangles.Add(first);
            triangles.Add(first + 1);
            triangles.Add(first + 2);
            triangles.Add(first);
            triangles.Add(first + 2);
            triangles.Add(first + 3);
        }

        public bool HasLineOfSight(SandboxTile from, SandboxTile to, List<SandboxUnit> units = null, SandboxUnit shooter = null)
        {
            if (from == null || to == null) return false;

            int dx = to.GridX - from.GridX;
            int dz = to.GridZ - from.GridZ;
            int nx = Mathf.Abs(dx);
            int nz = Mathf.Abs(dz);
            int stepX = dx == 0 ? 0 : (dx > 0 ? 1 : -1);
            int stepZ = dz == 0 ? 0 : (dz > 0 ? 1 : -1);
            int x = from.GridX;
            int z = from.GridZ;
            int ix = 0;
            int iz = 0;

            while (ix < nx || iz < nz)
            {
                int decision = (1 + 2 * ix) * nz - (1 + 2 * iz) * nx;
                if (decision == 0)
                {
                    // A diagonal ray touches both side cells at the corner; either can block it.
                    if (ix < nx && IsShotBlockedAt(x + stepX, z, to, units, shooter)) return false;
                    if (iz < nz && IsShotBlockedAt(x, z + stepZ, to, units, shooter)) return false;
                    x += stepX;
                    z += stepZ;
                    ix++;
                    iz++;
                }
                else if (decision < 0)
                {
                    x += stepX;
                    ix++;
                }
                else
                {
                    z += stepZ;
                    iz++;
                }

                if ((x != to.GridX || z != to.GridZ) && IsShotBlockedAt(x, z, to, units, shooter)) return false;
            }
            return true;
        }

        private bool IsShotBlockedAt(int x, int z, SandboxTile target, List<SandboxUnit> units, SandboxUnit shooter)
        {
            SandboxTile tile = GetTile(x, z);
            if (tile == null || tile == target) return false;
            if (tile.Terrain == TerrainType.Wall || tile.Terrain == TerrainType.Tree || tile.Terrain == TerrainType.Mountain)
                return true;
            if (units == null) return false;
            for (int i = 0; i < units.Count; i++)
            {
                SandboxUnit occupant = units[i];
                if (occupant == null || occupant.IsDead || occupant.CurrentTile != tile || occupant == shooter) continue;
                if (shooter == null || occupant.IsEnemy != shooter.IsEnemy) return true;
            }
            return false;
        }

        public SandboxTile GetAdjacentFreeTile(SandboxTile center, List<SandboxUnit> occupiedUnits)
        {
            if (center == null) return null;
            int[] dx = { 1, 0, -1, 0 };
            int[] dz = { 0, 1, 0, -1 };

            for (int i = 0; i < dx.Length; i++)
            {
                SandboxTile t = GetTile(center.GridX + dx[i], center.GridZ + dz[i]);
                if (t == null || t.IsBlocked) continue;

                bool occupied = false;
                if (occupiedUnits != null)
                {
                    for (int u = 0; u < occupiedUnits.Count; u++)
                    {
                        if (occupiedUnits[u] != null && occupiedUnits[u].CurrentTile == t)
                        {
                            occupied = true;
                            break;
                        }
                    }
                }
                if (!occupied) return t;
            }
            return null;
        }

        public bool HighlightAttackTarget(SandboxTile attackerTile, SandboxTile targetTile, int attackRange)
        {
            if (attackerTile == null || targetTile == null) return false;
            int dist = Mathf.Abs(attackerTile.GridX - targetTile.GridX) + Mathf.Abs(attackerTile.GridZ - targetTile.GridZ);
            if (dist > 0 && dist <= attackRange)
            {
                targetTile.SetAttackable(true);
                return true;
            }
            return false;
        }

        public List<SandboxTile> ComputePathToward(SandboxTile start, SandboxTile target, int maxSteps,
            List<SandboxUnit> occupiedUnits = null, SandboxTile avoidTile = null)
        {
            List<SandboxTile> result = new List<SandboxTile>();
            if (start == null || target == null || maxSteps <= 0) return result;

            Queue<SandboxTile> frontier = new Queue<SandboxTile>();
            Dictionary<SandboxTile, SandboxTile> cameFrom = new Dictionary<SandboxTile, SandboxTile>();
            frontier.Enqueue(start);
            cameFrom[start] = null;

            int[] dx = { 1, -1, 0, 0 };
            int[] dz = { 0, 0, 1, -1 };
            SandboxTile bestTile = start;
            int bestDist = Mathf.Abs(start.GridX - target.GridX) + Mathf.Abs(start.GridZ - target.GridZ);
            SandboxTile fallbackTile = null;
            int fallbackDist = int.MaxValue;
            int fallbackPathLength = int.MaxValue;

            while (frontier.Count > 0)
            {
                SandboxTile current = frontier.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    SandboxTile next = GetTile(current.GridX + dx[i], current.GridZ + dz[i]);
                    if (next == null || next.IsBlocked || next == target || cameFrom.ContainsKey(next) || IsOccupied(next, target, occupiedUnits)) continue;

                    cameFrom[next] = current;
                    frontier.Enqueue(next);

                    int d = Mathf.Abs(next.GridX - target.GridX) + Mathf.Abs(next.GridZ - target.GridZ);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        bestTile = next;
                    }

                    int pathLength = GetPathLength(cameFrom, next);
                    if (next != start && next != avoidTile &&
                        (d < fallbackDist || (d == fallbackDist && pathLength < fallbackPathLength)))
                    {
                        fallbackDist = d;
                        fallbackPathLength = pathLength;
                        fallbackTile = next;
                    }
                }
            }

            // If obstacles leave no tile with a smaller Manhattan distance, take a free step
            // around the obstruction instead of returning a one-tile path every enemy turn.
            if (bestTile == start && fallbackTile != null)
            {
                bestTile = fallbackTile;
            }

            List<SandboxTile> fullPath = ReconstructPath(cameFrom, bestTile);
            int takeCount = Mathf.Min(fullPath.Count, maxSteps + 1);
            for (int i = 0; i < takeCount; i++)
            {
                result.Add(fullPath[i]);
            }
            return result;
        }

        private bool IsOccupied(SandboxTile tile, SandboxTile target, List<SandboxUnit> occupiedUnits)
        {
            if (occupiedUnits == null) return false;
            for (int i = 0; i < occupiedUnits.Count; i++)
            {
                SandboxUnit unit = occupiedUnits[i];
                if (unit != null && unit.CurrentTile == tile && tile != target) return true;
            }
            return false;
        }

        private int GetPathLength(Dictionary<SandboxTile, SandboxTile> cameFrom, SandboxTile tile)
        {
            int length = 0;
            while (tile != null && cameFrom.ContainsKey(tile))
            {
                tile = cameFrom[tile];
                if (tile != null) length++;
            }
            return length;
        }

        public void ShowPathArrow(List<SandboxTile> path)
        {
            if (_pathLine == null || path == null || path.Count < 2)
            {
                HidePathArrow();
                return;
            }

            _pathLine.enabled = true;
            _pathLine.positionCount = path.Count;
            for (int i = 0; i < path.Count; i++)
            {
                _pathLine.SetPosition(i, path[i].GetWorldCenter(0.12f));
            }

            Vector3 tip = path[path.Count - 1].GetWorldCenter(0.13f);
            Vector3 prev = path[path.Count - 2].GetWorldCenter(0.13f);
            Vector3 dir = (tip - prev).normalized;
            if (_arrowHead != null && dir.sqrMagnitude > 0.001f)
            {
                _arrowHead.SetActive(true);
                _arrowHead.transform.position = tip;
                _arrowHead.transform.rotation = Quaternion.LookRotation(dir);
            }
        }

        public void HidePathArrow()
        {
            if (_pathLine != null) _pathLine.enabled = false;
            if (_arrowHead != null) _arrowHead.SetActive(false);
        }

        private void CreatePathArrow()
        {
            GameObject lineObj = new GameObject("PathArrowLine");
            lineObj.transform.SetParent(transform, false);
            _pathLine = lineObj.AddComponent<LineRenderer>();
            _pathLine.material = new Material(_unlitTransparentShader);
            _pathLine.startColor = new Color(1f, 0.92f, 0.25f, 0.92f);
            _pathLine.endColor = new Color(1f, 0.78f, 0.15f, 0.95f);
            _pathLine.startWidth = 0.14f;
            _pathLine.endWidth = 0.14f;
            _pathLine.numCapVertices = 2;
            _pathLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _pathLine.enabled = false;

            _arrowHead = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _arrowHead.name = "PathArrowHead";
            _arrowHead.transform.SetParent(transform, false);
            _arrowHead.transform.localScale = new Vector3(0.32f, 0.06f, 0.32f);
            Destroy(_arrowHead.GetComponent<Collider>());
            Renderer r = _arrowHead.GetComponent<Renderer>();
            r.sharedMaterial = new Material(_unlitTransparentShader);
            r.sharedMaterial.color = new Color(1f, 0.82f, 0.15f, 0.95f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _arrowHead.SetActive(false);
        }

        /// <summary>
        /// Highlights reachable tiles via BFS and returns parent map for path reconstruction.
        /// </summary>
        public Dictionary<SandboxTile, SandboxTile> ComputeReachableTiles(SandboxTile start, int maxSteps,
            List<SandboxUnit> occupiedUnits = null, bool isAircraft = false)
        {
            ClearMoveRange();
            Dictionary<SandboxTile, SandboxTile> cameFrom = new Dictionary<SandboxTile, SandboxTile>();
            if (start == null || maxSteps <= 0) return cameFrom;

            Queue<SandboxTile> frontier = new Queue<SandboxTile>();
            Dictionary<SandboxTile, int> costSoFar = new Dictionary<SandboxTile, int>();

            frontier.Enqueue(start);
            cameFrom[start] = null;
            costSoFar[start] = 0;

            int[] dx = { 1, -1, 0, 0 };
            int[] dz = { 0, 0, 1, -1 };

            while (frontier.Count > 0)
            {
                SandboxTile current = frontier.Dequeue();
                int currentCost = costSoFar[current];
                if (currentCost >= maxSteps) continue;

                for (int i = 0; i < 4; i++)
                {
                    SandboxTile next = GetTile(current.GridX + dx[i], current.GridZ + dz[i]);
                    if (next == null || (!isAircraft && next.IsBlocked) || IsOccupied(next, start, occupiedUnits)) continue;

                    int newCost = currentCost + 1;
                    if (!costSoFar.ContainsKey(next) || newCost < costSoFar[next])
                    {
                        costSoFar[next] = newCost;
                        cameFrom[next] = current;
                        frontier.Enqueue(next);
                        next.SetMoveReachable(true);
                    }
                }
            }

            return cameFrom;
        }

        public List<SandboxTile> ReconstructPath(Dictionary<SandboxTile, SandboxTile> cameFrom, SandboxTile goal)
        {
            List<SandboxTile> path = new List<SandboxTile>();
            if (cameFrom == null || goal == null || !cameFrom.ContainsKey(goal)) return path;

            SandboxTile step = goal;
            while (step != null)
            {
                path.Add(step);
                step = cameFrom[step];
            }
            path.Reverse();
            return path;
        }

        private Material CreateSimpleMaterial(Color color)
        {
            Material mat = new Material(_diffuseShader != null ? _diffuseShader : Shader.Find("Diffuse"));
            mat.color = color;
            return mat;
        }
    }
}
