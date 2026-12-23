using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SnakeGame
{
    public enum GameState
    {
        Ready,
        Playing,
        GameOver
    }

    public enum CollisionType
    {
        None,
        Wall,
        Self
    }

    /// <summary>
    /// Coordinates the game state flow (Ready, Playing, GameOver), scoring, movement ticks,
    /// speed progression, audio/visual feedback, UI and restart handling.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private GridManager grid;
        [SerializeField] private SnakeController snake;
        [SerializeField] private FoodSpawner foodSpawner;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private SpeedManager speedManager;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private EffectsManager effectsManager;
        [SerializeField] private ScreenFlash screenFlash;

        [Header("UI References")]
        [SerializeField] private Text scoreText;
        [SerializeField] private GameObject startPanel;
        [SerializeField] private Button startButton;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private Text finalScoreText;
        [SerializeField] private Button restartButton;

        [Header("Collision Feedback")]
        [SerializeField, Tooltip("Brief screen flash color when the snake hits a wall.")]
        private Color wallCollisionFlashColor = new Color(1f, 0.36f, 0.2f, 0.45f);

        [SerializeField, Tooltip("Brief screen flash color when the snake hits its own body.")]
        private Color selfCollisionFlashColor = new Color(1f, 0.16f, 0.22f, 0.5f);

        private Coroutine movementRoutine;
        private int score;

        public GameState State { get; private set; } = GameState.Ready;
        public int Score => score;

        private void Awake()
        {
            if (startButton != null)
            {
                startButton.onClick.AddListener(OnStartButtonClicked);
            }

            if (restartButton != null)
            {
                restartButton.onClick.AddListener(OnRestartButtonClicked);
            }

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }

            if (screenFlash != null)
            {
                screenFlash.Clear();
            }
        }

        private void Start()
        {
            EnterReadyState();
        }

        private void OnDestroy()
        {
            if (startButton != null)
            {
                startButton.onClick.RemoveListener(OnStartButtonClicked);
            }

            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(OnRestartButtonClicked);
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

        /// <summary>Resets everything and waits on the Start screen until the player presses Start.</summary>
        public void EnterReadyState()
        {
            StopMovementLoop();
            State = GameState.Ready;
            score = 0;

            UpdateScoreUI();

            if (speedManager != null)
            {
                speedManager.ResetProgression();
            }

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }

            if (startPanel != null)
            {
                startPanel.SetActive(true);
            }

            if (startButton != null)
            {
                startButton.interactable = true;
            }

            if (screenFlash != null)
            {
                screenFlash.Clear();
            }

            snake.Initialize();
            foodSpawner.SpawnFood(snake.GetOccupiedCells());
        }

        /// <summary>Starts gameplay from the Ready state. Repeated calls while playing are ignored.</summary>
        public void StartGameplay()
        {
            if (State != GameState.Ready)
            {
                return;
            }

            State = GameState.Playing;

            if (startPanel != null)
            {
                startPanel.SetActive(false);
            }

            if (startButton != null)
            {
                startButton.interactable = false;
            }

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }

            if (speedManager != null)
            {
                speedManager.BeginProgression();
            }

            StopMovementLoop();
            movementRoutine = StartCoroutine(RunGameLoop());
        }

        /// <summary>Returns to the Ready state, resetting score, snake, food, speed and difficulty timer.</summary>
        public void RestartGame()
        {
            EnterReadyState();
        }

        private void OnStartButtonClicked()
        {
            if (State != GameState.Ready)
            {
                return;
            }

            if (audioManager != null)
            {
                audioManager.PlayButtonClick();
            }

            StartGameplay();
        }

        private void OnRestartButtonClicked()
        {
            if (State != GameState.GameOver)
            {
                return;
            }

            if (audioManager != null)
            {
                audioManager.PlayButtonClick();
            }

            RestartGame();
        }

        private void StopMovementLoop()
        {
            if (movementRoutine != null)
            {
                StopCoroutine(movementRoutine);
                movementRoutine = null;
            }
        }

        private IEnumerator RunGameLoop()
        {
            while (State == GameState.Playing)
            {
                float interval = speedManager != null
                    ? speedManager.CurrentMoveInterval
                    : 0.25f;

                yield return new WaitForSeconds(Mathf.Max(0.02f, interval));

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
            if (State != GameState.Playing)
            {
                return;
            }

            snake.ApplyQueuedDirection();
            Vector2Int nextCell = snake.NextHeadCell;
            Vector3 headWorld = grid.GridToWorld(snake.HeadCell);
            Vector3 nextWorld = grid.GridToWorld(nextCell);

            if (!grid.IsInside(nextCell))
            {
                Vector3 wallContactPoint = (headWorld + nextWorld) * 0.5f;
                HandleGameOver(CollisionType.Wall, wallContactPoint);
                return;
            }

            bool willEat = foodSpawner.HasFood && foodSpawner.CurrentCell == nextCell;
            if (snake.WouldCollideWithSelf(nextCell, willEat))
            {
                HandleGameOver(CollisionType.Self, nextWorld);
                return;
            }

            Vector3 foodWorld = willEat ? grid.GridToWorld(foodSpawner.CurrentCell) : Vector3.zero;

            snake.Advance(willEat);

            if (willEat)
            {
                if (audioManager != null)
                {
                    audioManager.PlayFoodCollected();
                }

                if (effectsManager != null)
                {
                    effectsManager.PlayFoodCollect(foodWorld);
                }

                if (speedManager != null)
                {
                    speedManager.RegisterFoodCollected();
                }

                score++;
                UpdateScoreUI();

                if (!foodSpawner.SpawnFood(snake.GetOccupiedCells()))
                {
                    HandleGameOver(CollisionType.None, headWorld);
                }
            }
            else if (audioManager != null)
            {
                audioManager.PlayMove();
            }
        }

        private void HandleGameOver(CollisionType collisionType, Vector3 worldPoint)
        {
            // Authoritative guard: feedback and UI transition happen at most once per game-over event.
            if (State != GameState.Playing)
            {
                return;
            }

            State = GameState.GameOver;
            StopMovementLoop();

            if (speedManager != null)
            {
                speedManager.StopProgression();
            }

            if (collisionType == CollisionType.Wall)
            {
                if (effectsManager != null)
                {
                    effectsManager.PlayWallImpact(worldPoint);
                }

                if (audioManager != null)
                {
                    audioManager.PlayWallCollision();
                }

                if (screenFlash != null)
                {
                    screenFlash.Flash(wallCollisionFlashColor);
                }
            }
            else if (collisionType == CollisionType.Self)
            {
                if (effectsManager != null)
                {
                    effectsManager.PlaySelfCollision(worldPoint);
                }

                if (audioManager != null)
                {
                    audioManager.PlaySelfCollision();
                }

                if (screenFlash != null)
                {
                    screenFlash.Flash(selfCollisionFlashColor);
                }
            }

            if (audioManager != null)
            {
                audioManager.PlayGameOver();
            }

            if (finalScoreText != null)
            {
                finalScoreText.text = "Final Score: " + score;
            }

            if (startPanel != null)
            {
                startPanel.SetActive(false);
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
