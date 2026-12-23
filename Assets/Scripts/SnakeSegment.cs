using UnityEngine;

namespace SnakeGame
{
    /// <summary>
    /// Grid metadata for one snake body segment.
    /// </summary>
    public class SnakeSegment : MonoBehaviour
    {
        public Vector2Int GridPosition { get; set; }
    }
}
