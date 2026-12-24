using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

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
    /// speed progression, audio/visual feedback, high score persistence, camera framing and restart
    /// handling. Presentation is delegated to <see cref="UIManager"/>; movement rules live in
    /// <see cref="SnakeController"/> and <see cref="GridManager"/>.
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
        [SerializeField] private SwipeInput swipeInput;
        [SerializeField] private UIManager uiManager;

        [Header("High Score")]
        [SerializeField, Tooltip("PlayerPrefs key used to persist the best score across sessions.")]
        private string highScoreKey = "Snake.HighScore";

        [Header("Responsive Layout")]
        [SerializeField, Tooltip("Gap in canvas units between the top of the board wall ring and the bottom of the gameplay HUD.")]
        [Min(0f)] private float hudBoardGap = 24f;

        [SerializeField, Tooltip("Extra spacing in canvas units kept between the gameplay HUD and the top edge of the device safe area.")]
        [Min(0f)] private float hudSafeAreaPadding = 8f;

        [Header("Collision Feedback")]
        [SerializeField, Tooltip("Brief screen flash color when the snake hits a wall.")]
        private Color wallCollisionFlashColor = new Color(1f, 0.36f, 0.2f, 0.45f);

        [SerializeField, Tooltip("Brief screen flash color when the snake hits its own body.")]
        private Color selfCollisionFlashColor = new Color(1f, 0.16f, 0.22f, 0.5f);

        private Coroutine movementRoutine;
        private int score;
        private int highScore;
        private bool recordBrokenThisRun;

        public GameState State { get; private set; } = GameState.Ready;
        public int Score => score;
        public int HighScore => highScore;

        private void Awake()
        {
            ConfigureMobilePlatform();
            LoadHighScore();

            if (swipeInput != null)
            {
                swipeInput.DirectionRequested += OnSwipeDirection;
                swipeInput.InputEnabled = false;
            }

            if (screenFlash != null)
            {
                screenFlash.Clear();
            }
        }

        private void ConfigureMobilePlatform()
        {
#if UNITY_ANDROID || UNITY_IOS
            if (Application.isEditor)
            {
                return;
            }

            // Keep the screen awake during play, cap the frame rate for mobile battery/thermals,
            // and support portrait plus both landscape orientations (not upside-down portrait).
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
#endif
        }

        private void LoadHighScore()
        {
            highScore = Mathf.Max(0, PlayerPrefs.GetInt(highScoreKey, 0));
        }

        private void Start()
        {
            EnterReadyState();
        }

        private void OnDestroy()
        {
            if (swipeInput != null)
            {
                swipeInput.DirectionRequested -= OnSwipeDirection;
            }
        }

        private void LateUpdate()
        {
            FitCameraToBoard();
            UpdateScoreHudPlacement();
        }

        private const float HudMargin = 3.0f;
        private const float OuterPadding = 0.5f;

        private void FitCameraToBoard()
        {
            if (mainCamera == null || grid == null || !mainCamera.orthographic)
            {
                return;
            }

            // Frame the board and the surrounding wall ring, leaving a clear strip above the
            // top wall for the gameplay HUD so it never overlaps the playfield at any aspect ratio.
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

        /// <summary>
        /// Places the gameplay HUD just above the board in screen space so it follows the playfield
        /// on tall portrait screens instead of floating at the top edge, while staying inside the
        /// device safe area.
        /// </summary>
        private void UpdateScoreHudPlacement()
        {
            if (uiManager == null || mainCamera == null || grid == null)
            {
                return;
            }

            RectTransform hudRect = uiManager.HudRoot;
            if (hudRect == null)
            {
                return;
            }

            Canvas canvas = hudRect.GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                return;
            }

            float scale = Mathf.Max(0.0001f, canvas.scaleFactor);
            // Measure from the outer edge of the wall ring (not its center line) so the HUD keeps its
            // full clearance above the decorative wall as well as the playable cells.
            float boardTopWorldY = (grid.Height * 0.5f + 1f) * grid.CellSize;
            float boardTopScreenY = mainCamera.WorldToScreenPoint(new Vector3(0f, boardTopWorldY, 0f)).y;
            float canvasHeight = Screen.height / scale;
            float hudHeight = hudRect.rect.height > 0.01f ? hudRect.rect.height : 100f;
            float anchoredY = ComputeHudAnchoredY(
                boardTopScreenY,
                hudHeight,
                hudBoardGap,
                hudSafeAreaPadding,
                scale,
                canvasHeight,
                Screen.safeArea);

            Vector2 position = hudRect.anchoredPosition;
            position.y = anchoredY;
            hudRect.anchoredPosition = position;
        }

        private static float ComputeHudAnchoredY(
            float boardTopScreenY,
            float hudHeight,
            float gap,
            float safeAreaPadding,
            float canvasScale,
            float canvasHeight,
            Rect safeArea)
        {
            float scale = Mathf.Max(0.0001f, canvasScale);
            float boardTopCanvasY = boardTopScreenY / scale;
            float hudTopCanvasY = boardTopCanvasY + Mathf.Max(0f, gap) + hudHeight;

            float safeTopCanvasY = safeArea.yMax / scale - Mathf.Max(0f, safeAreaPadding);
            float safeBottomCanvasY = safeArea.yMin / scale;
            hudTopCanvasY = Mathf.Min(hudTopCanvasY, safeTopCanvasY);
            hudTopCanvasY = Mathf.Max(hudTopCanvasY, safeBottomCanvasY + hudHeight);

            return hudTopCanvasY - canvasHeight;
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

        /// <summary>Resets everything and returns to the Ready state / main menu.</summary>
        public void EnterReadyState()
        {
            StopMovementLoop();
            State = GameState.Ready;
            ResetRound();

            if (uiManager != null)
            {
                uiManager.SetScores(score, highScore, false);
                uiManager.ShowMainMenu();
            }
        }

        /// <summary>Starts gameplay from the Ready state. Repeated calls while playing or game over are ignored.</summary>
        public void StartGameplay()
        {
            if (State != GameState.Ready)
            {
                return;
            }

            State = GameState.Playing;
            if (uiManager != null)
            {
                uiManager.ShowGameplay();
            }

            BeginRound();
        }

        /// <summary>Immediately starts a fresh round from the Game Over screen without returning to the menu.</summary>
        public void PlayAgain()
        {
            if (State != GameState.GameOver)
            {
                return;
            }

            StopMovementLoop();
            ResetRound();
            State = GameState.Playing;

            if (uiManager != null)
            {
                uiManager.SetScores(score, highScore, false);
                uiManager.ShowGameplay();
            }

            BeginRound();
        }

        /// <summary>Returns to the Ready state / main menu, resetting score, snake, food, speed and difficulty timer.</summary>
        public void RestartGame()
        {
            EnterReadyState();
        }

        /// <summary>Resets score, snake, food, progression, flash and swipe input for a new round.</summary>
        private void ResetRound()
        {
            score = 0;
            recordBrokenThisRun = false;

            if (swipeInput != null)
            {
                swipeInput.InputEnabled = false;
            }

            if (speedManager != null)
            {
                speedManager.ResetProgression();
            }

            if (screenFlash != null)
            {
                screenFlash.Clear();
            }

            if (snake != null)
            {
                snake.Initialize();
            }

            if (foodSpawner != null && snake != null)
            {
                foodSpawner.SpawnFood(snake.GetOccupiedCells());
            }
        }

        /// <summary>Enables controls, starts speed progression and launches the movement loop.</summary>
        private void BeginRound()
        {
            if (speedManager != null)
            {
                speedManager.BeginProgression();
            }

            if (swipeInput != null)
            {
                swipeInput.ResetInput();
                swipeInput.InputEnabled = true;
            }

            StopMovementLoop();
            movementRoutine = StartCoroutine(RunGameLoop());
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
                UpdateHighScoreIfExceeded();
                UpdateScoreUI(true);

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

        /// <summary>Persists a new best score the moment the current run exceeds it.</summary>
        private void UpdateHighScoreIfExceeded()
        {
            if (score <= highScore)
            {
                return;
            }

            highScore = score;
            recordBrokenThisRun = true;
            PlayerPrefs.SetInt(highScoreKey, highScore);
            PlayerPrefs.Save();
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

            if (swipeInput != null)
            {
                swipeInput.InputEnabled = false;
            }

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

            bool isNewRecord = recordBrokenThisRun && score > 0;
            recordBrokenThisRun = false;

            if (uiManager != null)
            {
                uiManager.SetScores(score, highScore, false);
                uiManager.ShowGameOver(score, highScore, isNewRecord);
            }
        }

        private void OnSwipeDirection(Vector2Int direction)
        {
            if (State != GameState.Playing || snake == null)
            {
                return;
            }

            snake.QueueDirection(direction);
        }

        private void UpdateScoreUI(bool pulse)
        {
            if (uiManager != null)
            {
                uiManager.SetScores(score, highScore, pulse);
            }
        }
    }
}
