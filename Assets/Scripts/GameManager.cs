using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SnakeGame
{
    public enum GameState
    {
        Playing,
        GameOver
    }

    /// <summary>
    /// Coordinates game flow, scoring, movement ticks, UI and restart handling.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private GridManager grid;
        [SerializeField] private SnakeController snake;
        [SerializeField] private FoodSpawner foodSpawner;
        [SerializeField] private Camera mainCamera;

        [Header("UI References")]
        [SerializeField] private Text scoreText;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private Text finalScoreText;
        [SerializeField] private Button restartButton;

        [Header("Gameplay")]
        [SerializeField, Min(0.05f)] private float moveInterval = 0.16f;

        private Coroutine movementRoutine;
        private int score;

        public GameState State { get; private set; } = GameState.GameOver;
        public int Score => score;

        private void Awake()
        {
            if (restartButton != null)
            {
                restartButton.onClick.AddListener(RestartGame);
            }

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }
        }

        private void Start()
        {
            StartGame();
        }

        private void OnDestroy()
        {
            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(RestartGame);
            }
        }

        private void LateUpdate()
        {
            FitCameraToBoard();
        }

        private const float HudMargin = 1.8f;
        private const float OuterPadding = 0.5f;

        private void FitCameraToBoard()
        {
            if (mainCamera == null || grid == null || !mainCamera.orthographic)
            {
                return;
            }

            // Frame the board and the surrounding wall ring, leaving a clear strip above the
            // top wall for the score HUD so it never overlaps the playfield at any aspect ratio.
            float cellSize = grid.CellSize;
            float halfWidth = (grid.Width * 0.5f + 1f) * cellSize + OuterPadding;
            float top = (grid.Height * 0.5f + 1f) * cellSize + HudMargin;
            float bottom = -((grid.Height * 0.5f + 1f) * cellSize + OuterPadding);
            float aspect = Mathf.Max(mainCamera.aspect, 0.01f);
            float halfHeight = Mathf.Max((top - bottom) * 0.5f, halfWidth / aspect);

            Vector3 position = mainCamera.transform.position;
            position.x = 0f;
            position.y = (top + bottom) * 0.5f;
            mainCamera.transform.position = position;
            mainCamera.orthographicSize = halfHeight;
        }

        private void Update()
        {
            if (State != GameState.Playing)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.upArrowKey.wasPressedThisFrame)
            {
                snake.QueueDirection(Vector2Int.up);
            }

            if (keyboard.downArrowKey.wasPressedThisFrame)
            {
                snake.QueueDirection(Vector2Int.down);
            }

            if (keyboard.leftArrowKey.wasPressedThisFrame)
            {
                snake.QueueDirection(Vector2Int.left);
            }

            if (keyboard.rightArrowKey.wasPressedThisFrame)
            {
                snake.QueueDirection(Vector2Int.right);
            }
        }

        public void StartGame()
        {
            if (movementRoutine != null)
            {
                StopCoroutine(movementRoutine);
                movementRoutine = null;
            }

            score = 0;
            State = GameState.Playing;

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }

            UpdateScoreUI();
            snake.Initialize();
            foodSpawner.SpawnFood(snake.GetOccupiedCells());
            movementRoutine = StartCoroutine(RunGameLoop());
        }

        public void RestartGame()
        {
            StartGame();
        }

        private IEnumerator RunGameLoop()
        {
            WaitForSeconds tickDelay = new WaitForSeconds(moveInterval);

            while (State == GameState.Playing)
            {
                yield return tickDelay;
                if (State != GameState.Playing)
                {
                    break;
                }

                Step();
            }

            movementRoutine = null;
        }

        private void Step()
        {
            snake.ApplyQueuedDirection();
            Vector2Int nextCell = snake.NextHeadCell;

            if (!grid.IsInside(nextCell))
            {
                HandleGameOver();
                return;
            }

            bool willEat = foodSpawner.HasFood && foodSpawner.CurrentCell == nextCell;
            if (snake.WouldCollideWithSelf(nextCell, willEat))
            {
                HandleGameOver();
                return;
            }

            snake.Advance(willEat);

            if (willEat)
            {
                score++;
                UpdateScoreUI();

                if (!foodSpawner.SpawnFood(snake.GetOccupiedCells()))
                {
                    HandleGameOver();
                }
            }
        }

        private void HandleGameOver()
        {
            State = GameState.GameOver;

            if (finalScoreText != null)
            {
                finalScoreText.text = "Final Score: " + score;
            }

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(true);
            }
        }

        private void UpdateScoreUI()
        {
            if (scoreText != null)
            {
                scoreText.text = "SCORE  " + score;
            }
        }
    }
}
