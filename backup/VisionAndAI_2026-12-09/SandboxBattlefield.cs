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

        public void BuildGrid(int width = 8, int height = 8, float tileSize = 1.5f)
        {
            Width = width;
            Height = height;
            TileSize = tileSize;
            _tiles = new SandboxTile[width, height];

            _unlitTransparentShader = Shader.Find("Sprites/Default");
            _diffuseShader = Shader.Find("Standard");
            CreatePathArrow();

            // Fixed terrain layout for testing: Walls (obstacles), Mountains (-40% DMG, 1 move), Trees (-20% DMG).
            Dictionary<Vector2Int, TerrainType> terrainMap = new Dictionary<Vector2Int, TerrainType>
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
                    _tiles[x, z].SetVisionVisible(false);
                }
            }
            HidePathArrow();
        }

        public void HighlightAttackRange(SandboxTile center, int range)
        {
            ClearMoveRange();
            if (center == null || range <= 0) return;

            for (int x = 0; x < Width; x++)
            {
                for (int z = 0; z < Height; z++)
                {
                    int dist = Mathf.Abs(x - center.GridX) + Mathf.Abs(z - center.GridZ);
                    if (dist > 0 && dist <= range && !_tiles[x, z].IsBlocked && HasLineOfSight(center, _tiles[x, z]))
                    {
                        _tiles[x, z].SetAttackable(true);
                    }
                }
            }
        }

        public void HighlightVisionRange(SandboxTile center, int range)
        {
            if (_tiles == null || center == null || range <= 0) return;

            for (int x = 0; x < Width; x++)
            {
                for (int z = 0; z < Height; z++)
                {
                    SandboxTile tile = _tiles[x, z];
                    int distance = Mathf.Abs(x - center.GridX) + Mathf.Abs(z - center.GridZ);
                    tile.SetVisionVisible(tile != center && distance <= range && HasLineOfSight(center, tile));
                }
            }
        }

        public bool HasLineOfSight(SandboxTile from, SandboxTile to)
        {
            if (from == null || to == null) return false;

            int dx = to.GridX - from.GridX;
            int dz = to.GridZ - from.GridZ;
            int steps = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz));
            for (int i = 1; i < steps; i++)
            {
                float t = i / (float)steps;
                int x = Mathf.RoundToInt(from.GridX + dx * t);
                int z = Mathf.RoundToInt(from.GridZ + dz * t);
                SandboxTile between = GetTile(x, z);
                if (between != null && (between.Terrain == TerrainType.Wall ||
                    between.Terrain == TerrainType.Tree || between.Terrain == TerrainType.Mountain))
                {
                    return false;
                }
            }
            return true;
        }

        public SandboxTile GetAdjacentFreeTile(SandboxTile center, List<SandboxUnit> occupiedUnits)
        {
            if (center == null) return null;
            int[] dx = { 1, 0, -1, 0, 1, -1 };
            int[] dz = { 0, 1, 0, -1, 1, 1 };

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
        public Dictionary<SandboxTile, SandboxTile> ComputeReachableTiles(SandboxTile start, int maxSteps)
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
                    if (next == null || next.IsBlocked) continue;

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
