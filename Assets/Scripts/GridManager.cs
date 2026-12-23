using System.Collections.Generic;
using UnityEngine;

namespace SnakeGame
{
    /// <summary>
    /// Owns the playable grid dimensions and grid/world coordinate conversions.
    /// </summary>
    public class GridManager : MonoBehaviour
    {
        [Header("Grid Settings")]
        [SerializeField, Min(4)] private int width = 24;
        [SerializeField, Min(4)] private int height = 16;
        [SerializeField, Min(0.1f)] private float cellSize = 1f;

        public int Width => width;
        public int Height => height;
        public float CellSize => cellSize;
        public int CellCount => width * height;

        public bool IsInside(Vector2Int cell)
        {
            return cell.x >= 0 && cell.x < width && cell.y >= 0 && cell.y < height;
        }

        public Vector3 GridToWorld(Vector2Int cell)
        {
            float worldX = (cell.x - (width - 1) * 0.5f) * cellSize;
            float worldY = (cell.y - (height - 1) * 0.5f) * cellSize;
            return new Vector3(worldX, worldY, 0f);
        }

        public Vector2Int WorldToGrid(Vector3 worldPosition)
        {
            int x = Mathf.RoundToInt(worldPosition.x / cellSize + (width - 1) * 0.5f);
            int y = Mathf.RoundToInt(worldPosition.y / cellSize + (height - 1) * 0.5f);
            return new Vector2Int(x, y);
        }

        /// <summary>
        /// Picks a uniformly random cell that is not present in <paramref name="occupied"/>.
        /// Uses reservoir sampling so it does not allocate a temporary cell list.
        /// </summary>
        public bool TryGetRandomFreeCell(HashSet<Vector2Int> occupied, out Vector2Int cell)
        {
            cell = default;
            int freeCellCount = 0;

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    Vector2Int candidate = new Vector2Int(x, y);
                    if (occupied != null && occupied.Contains(candidate))
                    {
                        continue;
                    }

                    freeCellCount++;
                    if (Random.Range(0, freeCellCount) == 0)
                    {
                        cell = candidate;
                    }
                }
            }

            return freeCellCount > 0;
        }
    }
}
