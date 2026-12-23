using System.Collections.Generic;
using UnityEngine;

namespace SnakeGame
{
    /// <summary>
    /// Handles snake placement, queued direction input, grid movement and body growth.
    /// </summary>
    public class SnakeController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private GridManager grid;
        [SerializeField] private Transform headTransform;
        [SerializeField] private Transform bodyParent;

        [Header("Prefabs")]
        [SerializeField] private SnakeSegment bodySegmentPrefab;

        [Header("Initial State")]
        [SerializeField, Min(2)] private int initialLength = 4;
        [SerializeField] private Vector2Int startCell = new Vector2Int(12, 8);
        [SerializeField] private Vector2Int startDirection = Vector2Int.right;

        private const int MaxQueuedDirections = 2;

        private readonly List<SnakeSegment> bodySegments = new List<SnakeSegment>();
        private readonly Queue<Vector2Int> directionQueue = new Queue<Vector2Int>(MaxQueuedDirections);

        public Vector2Int HeadCell { get; private set; }
        public Vector2Int Direction { get; private set; }
        public Vector2Int NextHeadCell => HeadCell + Direction;
        public IReadOnlyList<SnakeSegment> BodySegments => bodySegments;

        public void Initialize()
        {
            ClearBody();
            directionQueue.Clear();

            Direction = IsCardinal(startDirection) ? startDirection : Vector2Int.right;
            HeadCell = grid.IsInside(startCell)
                ? startCell
                : new Vector2Int(grid.Width / 2, grid.Height / 2);

            PlaceHead();

            Vector2Int bodyCell = HeadCell - Direction;
            int targetLength = Mathf.Max(2, initialLength);
            while (bodySegments.Count < targetLength - 1 && grid.IsInside(bodyCell))
            {
                bodySegments.Add(CreateBodySegment(bodyCell));
                bodyCell -= Direction;
            }
        }

        /// <summary>
        /// Queues a direction change. Changes are applied only on the next movement tick.
        /// Opposite-direction reversals and redundant inputs are ignored.
        /// </summary>
        public void QueueDirection(Vector2Int requested)
        {
            if (!IsCardinal(requested))
            {
                return;
            }

            if (directionQueue.Count >= MaxQueuedDirections)
            {
                return;
            }

            Vector2Int reference = directionQueue.Count > 0
                ? LastQueuedDirection()
                : Direction;

            if (requested == reference || requested == -reference)
            {
                return;
            }

            directionQueue.Enqueue(requested);
        }

        public void ApplyQueuedDirection()
        {
            if (directionQueue.Count == 0)
            {
                return;
            }

            Direction = directionQueue.Dequeue();
            RotateHead();
        }

        public bool WouldCollideWithSelf(Vector2Int targetCell, bool willGrow)
        {
            // When the snake is not growing, the tail moves away on this tick.
            int checkCount = willGrow ? bodySegments.Count : bodySegments.Count - 1;
            for (int i = 0; i < checkCount; i++)
            {
                if (bodySegments[i].GridPosition == targetCell)
                {
                    return true;
                }
            }

            return false;
        }

        public void Advance(bool willGrow)
        {
            Vector2Int previousHeadCell = HeadCell;

            if (willGrow)
            {
                bodySegments.Insert(0, CreateBodySegment(previousHeadCell));
            }
            else if (bodySegments.Count > 0)
            {
                int tailIndex = bodySegments.Count - 1;
                SnakeSegment tail = bodySegments[tailIndex];
                bodySegments.RemoveAt(tailIndex);
                tail.GridPosition = previousHeadCell;
                tail.transform.position = grid.GridToWorld(previousHeadCell);
                bodySegments.Insert(0, tail);
            }

            HeadCell = NextHeadCell;
            PlaceHead();
        }

        public HashSet<Vector2Int> GetOccupiedCells()
        {
            HashSet<Vector2Int> occupied = new HashSet<Vector2Int> { HeadCell };
            for (int i = 0; i < bodySegments.Count; i++)
            {
                occupied.Add(bodySegments[i].GridPosition);
            }

            return occupied;
        }

        private SnakeSegment CreateBodySegment(Vector2Int cell)
        {
            SnakeSegment segment = Instantiate(bodySegmentPrefab, bodyParent);
            segment.name = "SnakeBody";
            segment.GridPosition = cell;
            segment.transform.position = grid.GridToWorld(cell);
            segment.transform.localRotation = Quaternion.identity;
            return segment;
        }

        private void PlaceHead()
        {
            headTransform.position = grid.GridToWorld(HeadCell);
            RotateHead();
        }

        private void RotateHead()
        {
            float angle = 0f;
            if (Direction == Vector2Int.up)
            {
                angle = 90f;
            }
            else if (Direction == Vector2Int.left)
            {
                angle = 180f;
            }
            else if (Direction == Vector2Int.down)
            {
                angle = -90f;
            }

            headTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void ClearBody()
        {
            for (int i = 0; i < bodySegments.Count; i++)
            {
                if (bodySegments[i] == null)
                {
                    continue;
                }

                bodySegments[i].gameObject.SetActive(false);
                Destroy(bodySegments[i].gameObject);
            }

            bodySegments.Clear();
        }

        private static bool IsCardinal(Vector2Int direction)
        {
            return Mathf.Abs(direction.x) + Mathf.Abs(direction.y) == 1;
        }

        private Vector2Int LastQueuedDirection()
        {
            Vector2Int last = Direction;
            foreach (Vector2Int queued in directionQueue)
            {
                last = queued;
            }

            return last;
        }
    }
}
