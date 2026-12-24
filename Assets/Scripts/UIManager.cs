using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SnakeGame
{
    /// <summary>
    /// Owns all presentation screens: animated splash screen, main menu, settings panel, gameplay HUD
    /// and the game-over panel. Handles transitions, button feedback, persistent audio controls and
    /// high score display. Gameplay rules and state stay in <see cref="GameManager"/>.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        private enum UiPhase
        {
            Splash,
            MainMenu,
            Settings,
            Playing,
            GameOver
        }

        private static readonly Color Mint = new Color32(0x5C, 0xFF, 0xC0, 0xFF);
        private static readonly Color Cyan = new Color32(0x5B, 0xE1, 0xFF, 0xFF);
        private static readonly Color Gold = new Color32(0xFF, 0xD1, 0x66, 0xFF);
        private static readonly Color TextPrimary = new Color32(0xEA, 0xF2, 0xFF, 0xFF);
        private static readonly Color TextMuted = new Color32(0x9F, 0xB2, 0xD6, 0xFF);
        private static readonly Color TextDim = new Color32(0x74, 0x88, 0xB0, 0xFF);
        private static readonly Color OnPrimaryText = new Color32(0x04, 0x25, 0x1A, 0xFF);

        [Header("Scene References")]
        [SerializeField, Tooltip("Gameplay manager notified by menu buttons (Play, Play Again, Main Menu).")]
        private GameManager gameManager;

        [SerializeField, Tooltip("Audio manager used for clicks, music/SFX toggles and master volume.")]
        private AudioManager audioManager;

        [Header("Splash Screen")]
        [SerializeField] private GameObject splashRoot;
        [SerializeField] private CanvasGroup splashGroup;
        [SerializeField] private RectTransform splashContent;
        [SerializeField] private CanvasGroup splashLogoGroup;
        [SerializeField] private RectTransform splashLogo;
        [SerializeField] private CanvasGroup splashTaglineGroup;
        [SerializeField] private RectTransform splashTagline;
        [SerializeField] private CanvasGroup splashLoadingGroup;
        [SerializeField] private RectTransform splashLoadingBlock;
        [SerializeField] private RectTransform splashLoadingFill;
        [SerializeField] private TMP_Text splashLoadingLabel;
        [SerializeField] private RectTransform[] splashRings;
        [SerializeField] private Graphic splashGlow;
        [SerializeField] private RectTransform[] splashSnakeSegments;

        [Header("Main Menu")]
        [SerializeField] private CanvasGroup menuBackdropGroup;
        [SerializeField] private CanvasGroup menuContentGroup;
        [SerializeField] private RectTransform[] menuRings;
        [SerializeField] private RectTransform[] menuSnakeSegments;
        [SerializeField] private CanvasGroup[] menuIntroGroups;
        [SerializeField] private RectTransform[] menuIntroRects;
        [SerializeField] private TMP_Text menuHighScoreValue;
        [SerializeField] private Button playButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button menuSoundButton;
        [SerializeField] private Image menuSoundIcon;
        [SerializeField] private TMP_Text menuSoundLabel;
        [SerializeField] private TMP_Text menuFooterText;
        [SerializeField] private Sprite soundOnIcon;
        [SerializeField] private Sprite soundOffIcon;

        [Header("Gameplay HUD")]
        [SerializeField] private RectTransform hudRoot;
        [SerializeField] private CanvasGroup hudGroup;
        [SerializeField] private TMP_Text hudScoreValue;
        [SerializeField] private TMP_Text hudBestValue;

        /// <summary>Top-anchored HUD container that GameManager positions above the board.</summary>
        public RectTransform HudRoot
        {
            get { return hudRoot; }
        }

        [Header("Settings Panel")]
        [SerializeField] private GameObject settingsRoot;
        [SerializeField] private CanvasGroup settingsGroup;
        [SerializeField] private RectTransform settingsCard;
        [SerializeField] private Button settingsSoundButton;
        [SerializeField] private Image settingsSoundButtonImage;
        [SerializeField] private TMP_Text settingsSoundValue;
        [SerializeField] private Image settingsSoundIcon;
        [SerializeField] private Button settingsMusicButton;
        [SerializeField] private Image settingsMusicButtonImage;
        [SerializeField] private TMP_Text settingsMusicValue;
        [SerializeField] private Image settingsMusicIcon;
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private TMP_Text masterVolumeValue;
        [SerializeField] private Button settingsBackButton;
        [SerializeField] private Sprite pillPrimarySprite;
        [SerializeField] private Sprite pillSecondarySprite;

        [Header("Game Over Panel")]
        [SerializeField] private GameObject gameOverRoot;
        [SerializeField] private CanvasGroup gameOverGroup;
        [SerializeField] private RectTransform gameOverCard;
        [SerializeField] private TMP_Text gameOverFinalScore;
        [SerializeField] private TMP_Text gameOverBestScore;
        [SerializeField] private GameObject newRecordBadge;
        [SerializeField] private RectTransform newRecordBadgeRect;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Button gameOverMenuButton;

        [Header("Animation Timing")]
        [SerializeField, Tooltip("Seconds the splash timeline runs before fading to the main menu.")]
        [Min(0.5f)] private float splashDuration = 2.2f;

        [SerializeField, Tooltip("Seconds the splash takes to cross-fade into the main menu.")]
        [Min(0.05f)] private float splashFadeDuration = 0.38f;

        [SerializeField, Tooltip("Minimum seconds before a tap/key press can skip the splash animation.")]
        [Min(0f)] private float splashMinSkipTime = 0.4f;

        [SerializeField, Tooltip("Base duration of screen fades (menu, gameplay HUD, overlays).")]
        [Min(0.05f)] private float screenFadeDuration = 0.3f;

        [SerializeField, Tooltip("Delay between each main menu element during the staggered entrance.")]
        [Min(0.01f)] private float menuIntroStagger = 0.07f;

        [SerializeField, Tooltip("Time each main menu element takes to slide/fade into place.")]
        [Min(0.05f)] private float menuIntroDuration = 0.38f;

        [SerializeField, Tooltip("Game-over card entrance duration.")]
        [Min(0.05f)] private float gameOverEnterDuration = 0.38f;

        private UiPhase phase = UiPhase.Splash;
        private bool splashActive;
        private bool menuRequested;

        private Coroutine splashRoutine;
        private Coroutine transitionRoutine;
        private Coroutine introRoutine;
        private Coroutine settingsRoutine;
        private Coroutine badgeRoutine;

        private Vector2 splashContentBasePos;
        private Vector2 splashLogoBasePos;
        private Vector2 splashTaglineBasePos;
        private Vector2 splashLoadingBasePos;
        private float splashFillMaxWidth = 480f;
        private Vector2[] splashSnakeBasePositions;
        private Vector2[] menuSnakeBasePositions;
        private Vector2[] menuIntroBasePositions;
        private Vector2 gameOverCardBasePos;
        private Vector2 settingsCardBasePos;

        private int lastBest = -1;
        private float scorePulseTimer = -1f;
        private float bestPulseTimer = -1f;
        private bool badgePulseActive;
        private bool syncingControls;

        private void Awake()
        {
            CacheBasePositions();
        }

        private void Start()
        {
            WireButtons();
            RefreshMenuTexts();
            RefreshSettingsVisuals();

            menuBackdropGroup.gameObject.SetActive(false);
            menuContentGroup.gameObject.SetActive(false);
            hudGroup.gameObject.SetActive(false);
            settingsRoot.SetActive(false);
            gameOverRoot.SetActive(false);
            if (newRecordBadge != null)
            {
                newRecordBadge.SetActive(false);
            }

            splashRoot.SetActive(true);
            splashGroup.alpha = 1f;
            splashGroup.interactable = false;
            splashGroup.blocksRaycasts = true;
            phase = UiPhase.Splash;
            splashRoutine = StartCoroutine(SplashSequence());
        }

        private void OnDestroy()
        {
            if (playButton != null) playButton.onClick.RemoveListener(OnPlayClicked);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(OnSettingsClicked);
            if (menuSoundButton != null) menuSoundButton.onClick.RemoveListener(OnMenuSoundClicked);
            if (settingsSoundButton != null) settingsSoundButton.onClick.RemoveListener(OnSoundToggleClicked);
            if (settingsMusicButton != null) settingsMusicButton.onClick.RemoveListener(OnMusicToggleClicked);
            if (settingsBackButton != null) settingsBackButton.onClick.RemoveListener(OnBackClicked);
            if (playAgainButton != null) playAgainButton.onClick.RemoveListener(OnPlayAgainClicked);
            if (gameOverMenuButton != null) gameOverMenuButton.onClick.RemoveListener(OnMainMenuClicked);
            if (masterVolumeSlider != null) masterVolumeSlider.onValueChanged.RemoveListener(OnMasterVolumeChanged);
        }

        private void WireButtons()
        {
            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
            if (menuSoundButton != null) menuSoundButton.onClick.AddListener(OnMenuSoundClicked);
            if (settingsSoundButton != null) settingsSoundButton.onClick.AddListener(OnSoundToggleClicked);
            if (settingsMusicButton != null) settingsMusicButton.onClick.AddListener(OnMusicToggleClicked);
            if (settingsBackButton != null) settingsBackButton.onClick.AddListener(OnBackClicked);
            if (playAgainButton != null) playAgainButton.onClick.AddListener(OnPlayAgainClicked);
            if (gameOverMenuButton != null) gameOverMenuButton.onClick.AddListener(OnMainMenuClicked);
            if (masterVolumeSlider != null) masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeChanged);
        }

        private void CacheBasePositions()
        {
            if (splashContent != null) splashContentBasePos = splashContent.anchoredPosition;
            if (splashLogo != null) splashLogoBasePos = splashLogo.anchoredPosition;
            if (splashTagline != null) splashTaglineBasePos = splashTagline.anchoredPosition;
            if (splashLoadingBlock != null) splashLoadingBasePos = splashLoadingBlock.anchoredPosition;
            if (splashLoadingFill != null && splashLoadingFill.parent is RectTransform fillParent)
            {
                splashFillMaxWidth = Mathf.Max(64f, fillParent.rect.width);
            }

            if (gameOverCard != null) gameOverCardBasePos = gameOverCard.anchoredPosition;
            if (settingsCard != null) settingsCardBasePos = settingsCard.anchoredPosition;

            splashSnakeBasePositions = CachePositions(splashSnakeSegments);
            menuSnakeBasePositions = CachePositions(menuSnakeSegments);
            menuIntroBasePositions = CachePositions(menuIntroRects);
        }

        private static Vector2[] CachePositions(RectTransform[] rects)
        {
            if (rects == null)
            {
                return new Vector2[0];
            }

            Vector2[] positions = new Vector2[rects.Length];
            for (int i = 0; i < rects.Length; i++)
            {
                positions[i] = rects[i] != null ? rects[i].anchoredPosition : Vector2.zero;
            }

            return positions;
        }

        // ------------------------------------------------------------------
        // Public API used by GameManager
        // ------------------------------------------------------------------

        /// <summary>Updates the in-game HUD numbers and the main menu best score.</summary>
        public void SetScores(int current, int best, bool pulse)
        {
            bool bestChanged = best != lastBest;
            lastBest = best;

            if (hudScoreValue != null) hudScoreValue.text = current.ToString();
            if (hudBestValue != null) hudBestValue.text = best.ToString();
            if (menuHighScoreValue != null) menuHighScoreValue.text = best.ToString();

            if (pulse)
            {
                scorePulseTimer = 0f;
                if (bestChanged)
                {
                    bestPulseTimer = 0f;
                }
            }
            else
            {
                scorePulseTimer = -1f;
                bestPulseTimer = -1f;
                if (hudScoreValue != null) hudScoreValue.rectTransform.localScale = Vector3.one;
                if (hudBestValue != null) hudBestValue.rectTransform.localScale = Vector3.one;
            }
        }

        /// <summary>Shows the main menu (or waits for the splash to finish when called at launch).</summary>
        public void ShowMainMenu()
        {
            menuRequested = true;
            if (phase == UiPhase.Splash || splashActive)
            {
                return;
            }

            if (phase == UiPhase.MainMenu && transitionRoutine == null && menuBackdropGroup.gameObject.activeSelf)
            {
                RefreshMenuTexts();
                return;
            }

            phase = UiPhase.MainMenu;
            StopTransition();
            transitionRoutine = StartCoroutine(MenuTransitionRoutine());
        }

        /// <summary>Fades the menu out and the gameplay HUD in when a round starts.</summary>
        public void ShowGameplay()
        {
            menuRequested = false;
            if (splashActive)
            {
                FinishSplashImmediately();
            }

            phase = UiPhase.Playing;
            StopTransition();
            StopIntro();
            ClearSelection();
            RefreshHudTexts();
            transitionRoutine = StartCoroutine(GameplayTransitionRoutine());
        }

        /// <summary>Displays the game-over panel with the final/best score and optional new-record badge.</summary>
        public void ShowGameOver(int finalScore, int bestScore, bool isNewRecord)
        {
            phase = UiPhase.GameOver;
            StopTransition();
            StopIntro();
            StopBadgeRoutine();

            if (hudScoreValue != null) hudScoreValue.text = finalScore.ToString();
            if (hudBestValue != null) hudBestValue.text = bestScore.ToString();
            if (menuHighScoreValue != null) menuHighScoreValue.text = bestScore.ToString();
            if (gameOverFinalScore != null) gameOverFinalScore.text = finalScore.ToString();
            if (gameOverBestScore != null) gameOverBestScore.text = bestScore.ToString();

            if (newRecordBadge != null)
            {
                newRecordBadge.SetActive(isNewRecord);
                if (isNewRecord && newRecordBadgeRect != null)
                {
                    newRecordBadgeRect.localScale = Vector3.zero;
                }
            }

            badgePulseActive = false;
            gameOverRoot.SetActive(true);
            gameOverGroup.alpha = 0f;
            gameOverGroup.interactable = true;
            gameOverGroup.blocksRaycasts = true;
            gameOverCard.localScale = Vector3.one * 0.86f;
            gameOverCard.anchoredPosition = gameOverCardBasePos + new Vector2(0f, -40f);
            ClearSelection();
            transitionRoutine = StartCoroutine(GameOverTransitionRoutine(isNewRecord));
        }

        // ------------------------------------------------------------------
        // Splash screen
        // ------------------------------------------------------------------

        private IEnumerator SplashSequence()
        {
            phase = UiPhase.Splash;
            splashActive = true;
            splashGroup.alpha = 1f;
            splashRoot.SetActive(true);
            UpdateSplashVisual(0f);

            float elapsed = 0f;
            bool skipped = false;
            while (elapsed < splashDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                UpdateSplashVisual(Mathf.Min(elapsed, splashDuration));
                if (elapsed >= splashMinSkipTime && SplashSkipPressed())
                {
                    skipped = true;
                    break;
                }

                yield return null;
            }

            UpdateSplashVisual(splashDuration);

            // Reveal the main menu behind the splash so the fade-out is a smooth cross-dissolve.
            bool revealMenu = menuRequested || gameManager == null || gameManager.State == GameState.Ready;
            if (revealMenu)
            {
                phase = UiPhase.MainMenu;
                ActivateMenuRoots();
                menuBackdropGroup.alpha = 1f;
                menuContentGroup.alpha = 1f;
                menuContentGroup.interactable = false;
                StartMenuIntro();
            }

            float fadeDuration = skipped ? Mathf.Min(0.22f, splashFadeDuration) : splashFadeDuration;
            float elapsedFade = 0f;
            while (elapsedFade < fadeDuration)
            {
                elapsedFade += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(elapsedFade / fadeDuration);
                float e = EaseInOut(k);
                splashGroup.alpha = 1f - e;
                splashContent.localScale = Vector3.one * Mathf.LerpUnclamped(1f, 1.055f, e);
                splashContent.anchoredPosition = splashContentBasePos + new Vector2(0f, 26f * e);
                yield return null;
            }

            splashGroup.alpha = 0f;
            splashRoot.SetActive(false);
            splashContent.localScale = Vector3.one;
            splashContent.anchoredPosition = splashContentBasePos;
            splashActive = false;
            splashRoutine = null;

            if (revealMenu)
            {
                menuContentGroup.interactable = true;
                menuBackdropGroup.blocksRaycasts = true;
                menuContentGroup.blocksRaycasts = true;
            }

            ClearSelection();
        }

        private void FinishSplashImmediately()
        {
            if (splashRoutine != null)
            {
                StopCoroutine(splashRoutine);
                splashRoutine = null;
            }

            splashActive = false;
            splashGroup.alpha = 0f;
            splashRoot.SetActive(false);
            if (splashContent != null)
            {
                splashContent.localScale = Vector3.one;
                splashContent.anchoredPosition = splashContentBasePos;
            }
        }

        private void UpdateSplashVisual(float t)
        {
            float logoIn = Mathf.Clamp01(t / 0.45f);
            if (splashLogoGroup != null) splashLogoGroup.alpha = Mathf.Clamp01(t / 0.26f);
            if (splashLogo != null)
            {
                float logoScale = Mathf.LerpUnclamped(0.7f, 1f, EaseOutBack(logoIn));
                splashLogo.localScale = new Vector3(logoScale, logoScale, 1f);
                splashLogo.anchoredPosition = splashLogoBasePos + new Vector2(0f, Mathf.LerpUnclamped(-34f, 0f, EaseOutCubic(logoIn)));
            }

            float tagIn = Mathf.Clamp01((t - 0.22f) / 0.4f);
            if (splashTaglineGroup != null) splashTaglineGroup.alpha = tagIn;
            if (splashTagline != null)
            {
                splashTagline.anchoredPosition = splashTaglineBasePos + new Vector2(Mathf.LerpUnclamped(-28f, 0f, EaseOutCubic(tagIn)), 0f);
            }

            float loadIn = Mathf.Clamp01((t - 0.38f) / 0.34f);
            if (splashLoadingGroup != null) splashLoadingGroup.alpha = loadIn;
            if (splashLoadingBlock != null)
            {
                splashLoadingBlock.anchoredPosition = splashLoadingBasePos + new Vector2(0f, Mathf.LerpUnclamped(-16f, 0f, EaseOutCubic(loadIn)));
            }

            float fillT = Mathf.Clamp01((t - 0.45f) / Mathf.Max(0.3f, splashDuration - 0.65f));
            if (splashLoadingFill != null)
            {
                float width = Mathf.Max(16f, splashFillMaxWidth * EaseInOut(fillT));
                splashLoadingFill.sizeDelta = new Vector2(width, splashLoadingFill.sizeDelta.y);
            }

            if (splashLoadingLabel != null)
            {
                int dots = Mathf.Clamp((int)(t * 3.2f), 0, 3);
                splashLoadingLabel.text = dots == 0 ? "LOADING" : "LOADING" + new string('.', dots);
            }

            if (splashGlow != null)
            {
                Color glow = splashGlow.color;
                glow.a = 0.62f + 0.16f * Mathf.Sin(t * 2.6f);
                splashGlow.color = glow;
            }

            if (splashRings != null)
            {
                for (int i = 0; i < splashRings.Length; i++)
                {
                    if (splashRings[i] == null) continue;
                    float ringIn = Mathf.Clamp01((t - 0.05f - i * 0.08f) / 0.6f);
                    float scale = Mathf.LerpUnclamped(0.55f, 1f, EaseOutBack(ringIn));
                    splashRings[i].localScale = new Vector3(scale, scale, 1f);
                }
            }
        }

        private static bool SplashSkipPressed()
        {
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen != null && touchscreen.primaryTouch.press.wasPressedThisFrame)
            {
                return true;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                return true;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.wasPressedThisFrame)
            {
                return true;
            }

            Gamepad gamepad = Gamepad.current;
            return gamepad != null && gamepad.buttonSouth.wasPressedThisFrame;
        }

        // ------------------------------------------------------------------
        // Menu / gameplay screen transitions
        // ------------------------------------------------------------------

        private void ActivateMenuRoots()
        {
            menuBackdropGroup.gameObject.SetActive(true);
            menuContentGroup.gameObject.SetActive(true);
            menuBackdropGroup.blocksRaycasts = true;
            menuContentGroup.blocksRaycasts = true;
        }

        private void DeactivateMenuVisuals()
        {
            menuBackdropGroup.alpha = 0f;
            menuContentGroup.alpha = 0f;
            menuContentGroup.interactable = false;
            menuBackdropGroup.blocksRaycasts = false;
            menuContentGroup.blocksRaycasts = false;
            menuBackdropGroup.gameObject.SetActive(false);
            menuContentGroup.gameObject.SetActive(false);

            if (menuIntroGroups != null)
            {
                for (int i = 0; i < menuIntroGroups.Length; i++)
                {
                    if (menuIntroGroups[i] != null) menuIntroGroups[i].alpha = 0f;
                }
            }

            if (menuIntroRects != null && menuIntroBasePositions != null)
            {
                for (int i = 0; i < menuIntroRects.Length && i < menuIntroBasePositions.Length; i++)
                {
                    if (menuIntroRects[i] != null) menuIntroRects[i].anchoredPosition = menuIntroBasePositions[i];
                }
            }
        }

        private IEnumerator MenuTransitionRoutine()
        {
            StopSettingsRoutine();
            if (settingsRoot.activeSelf)
            {
                settingsRoot.SetActive(false);
            }

            StopBadgeRoutine();
            bool fromGameOver = gameOverRoot.activeSelf;
            float gameOverStart = fromGameOver ? gameOverGroup.alpha : 0f;
            bool fromHud = hudGroup.gameObject.activeSelf;
            float hudStart = fromHud ? hudGroup.alpha : 0f;

            ActivateMenuRoots();
            menuBackdropGroup.alpha = 0f;
            menuContentGroup.alpha = 0f;
            menuContentGroup.interactable = false;
            ClearSelection();
            StartMenuIntro();

            float duration = Mathf.Max(0.05f, screenFadeDuration);
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                float e = EaseOutCubic(k);
                menuBackdropGroup.alpha = e;
                menuContentGroup.alpha = e;
                if (fromGameOver)
                {
                    gameOverGroup.alpha = Mathf.Lerp(gameOverStart, 0f, e);
                    gameOverCard.localScale = Vector3.one * Mathf.Lerp(1f, 0.9f, e);
                }

                if (fromHud)
                {
                    hudGroup.alpha = Mathf.Lerp(hudStart, 0f, e);
                }

                yield return null;
            }

            menuBackdropGroup.alpha = 1f;
            menuContentGroup.alpha = 1f;
            menuContentGroup.interactable = true;

            if (fromGameOver)
            {
                gameOverRoot.SetActive(false);
                gameOverGroup.interactable = false;
                gameOverGroup.blocksRaycasts = false;
                gameOverCard.localScale = Vector3.one;
            }

            if (fromHud)
            {
                hudGroup.alpha = 0f;
                hudGroup.gameObject.SetActive(false);
            }

            transitionRoutine = null;
            ClearSelection();
        }

        private IEnumerator GameplayTransitionRoutine()
        {
            StopSettingsRoutine();
            if (settingsRoot.activeSelf)
            {
                settingsRoot.SetActive(false);
            }

            StopBadgeRoutine();

            bool menuBackdropActive = menuBackdropGroup.gameObject.activeSelf;
            bool menuContentActive = menuContentGroup.gameObject.activeSelf;
            float backdropStart = menuBackdropActive ? menuBackdropGroup.alpha : 0f;
            float contentStart = menuContentActive ? menuContentGroup.alpha : 0f;
            bool gameOverActive = gameOverRoot.activeSelf;
            float gameOverStart = gameOverActive ? gameOverGroup.alpha : 0f;
            float hudStart = hudGroup.gameObject.activeSelf ? hudGroup.alpha : 0f;

            hudGroup.gameObject.SetActive(true);
            hudGroup.alpha = hudStart;
            hudGroup.interactable = false;
            hudGroup.blocksRaycasts = false;
            if (menuContentActive)
            {
                menuContentGroup.interactable = false;
                menuBackdropGroup.blocksRaycasts = false;
                menuContentGroup.blocksRaycasts = false;
            }

            if (gameOverActive)
            {
                gameOverGroup.interactable = false;
                gameOverGroup.blocksRaycasts = false;
            }

            float duration = Mathf.Max(0.05f, screenFadeDuration * 0.85f);
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                float e = EaseOutCubic(k);
                if (menuBackdropActive) menuBackdropGroup.alpha = Mathf.Lerp(backdropStart, 0f, e);
                if (menuContentActive) menuContentGroup.alpha = Mathf.Lerp(contentStart, 0f, e);
                if (gameOverActive)
                {
                    gameOverGroup.alpha = Mathf.Lerp(gameOverStart, 0f, e);
                    gameOverCard.localScale = Vector3.one * Mathf.Lerp(1f, 0.92f, e);
                }

                hudGroup.alpha = Mathf.Lerp(hudStart, 1f, e);
                yield return null;
            }

            if (menuBackdropActive || menuContentActive)
            {
                DeactivateMenuVisuals();
            }

            if (gameOverActive)
            {
                gameOverRoot.SetActive(false);
                gameOverGroup.interactable = false;
                gameOverGroup.blocksRaycasts = false;
                gameOverCard.localScale = Vector3.one;
                gameOverCard.anchoredPosition = gameOverCardBasePos;
            }

            hudGroup.alpha = 1f;
            hudGroup.interactable = false;
            hudGroup.blocksRaycasts = false;
            transitionRoutine = null;
        }

        private IEnumerator GameOverTransitionRoutine(bool isNewRecord)
        {
            float hudStart = hudGroup.gameObject.activeSelf ? hudGroup.alpha : 0f;
            float duration = Mathf.Max(0.05f, gameOverEnterDuration);
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                float e = EaseOutCubic(k);
                float back = EaseOutBack(k);
                gameOverGroup.alpha = Mathf.Clamp01(k * 1.6f);
                float scale = Mathf.LerpUnclamped(0.86f, 1f, back);
                gameOverCard.localScale = new Vector3(scale, scale, 1f);
                gameOverCard.anchoredPosition = gameOverCardBasePos + new Vector2(0f, Mathf.LerpUnclamped(-40f, 0f, back));
                hudGroup.alpha = Mathf.Lerp(hudStart, 0f, e);
                yield return null;
            }

            gameOverGroup.alpha = 1f;
            gameOverCard.localScale = Vector3.one;
            gameOverCard.anchoredPosition = gameOverCardBasePos;
            if (hudGroup.gameObject.activeSelf)
            {
                hudGroup.alpha = 0f;
                hudGroup.gameObject.SetActive(false);
            }

            transitionRoutine = null;
            if (isNewRecord)
            {
                badgeRoutine = StartCoroutine(BadgePopRoutine());
            }
            else
            {
                ClearSelection();
            }
        }

        private IEnumerator BadgePopRoutine()
        {
            if (newRecordBadgeRect == null)
            {
                badgeRoutine = null;
                ClearSelection();
                yield break;
            }

            float duration = 0.36f;
            float t = 0f;
            newRecordBadgeRect.localScale = Vector3.zero;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                float s = Mathf.LerpUnclamped(0.2f, 1f, EaseOutBack(k));
                newRecordBadgeRect.localScale = new Vector3(s, s, 1f);
                yield return null;
            }

            newRecordBadgeRect.localScale = Vector3.one;
            badgePulseActive = true;
            badgeRoutine = null;
            ClearSelection();
        }

        // ------------------------------------------------------------------
        // Staggered main menu intro
        // ------------------------------------------------------------------

        private void StartMenuIntro()
        {
            StopIntro();
            introRoutine = StartCoroutine(MenuIntroRoutine());
        }

        private IEnumerator MenuIntroRoutine()
        {
            if (menuIntroGroups == null || menuIntroRects == null || menuIntroBasePositions == null)
            {
                introRoutine = null;
                yield break;
            }

            int count = Mathf.Min(menuIntroGroups.Length, Mathf.Min(menuIntroRects.Length, menuIntroBasePositions.Length));
            for (int i = 0; i < count; i++)
            {
                if (menuIntroGroups[i] != null) menuIntroGroups[i].alpha = 0f;
                if (menuIntroRects[i] != null) menuIntroRects[i].anchoredPosition = menuIntroBasePositions[i] + new Vector2(0f, -44f);
            }

            float stagger = Mathf.Max(0.01f, menuIntroStagger);
            float duration = Mathf.Max(0.05f, menuIntroDuration);
            float total = stagger * Mathf.Max(0, count - 1) + duration;
            float t = 0f;
            while (t < total)
            {
                t += Time.unscaledDeltaTime;
                for (int i = 0; i < count; i++)
                {
                    float k = Mathf.Clamp01((t - i * stagger) / duration);
                    float e = EaseOutCubic(k);
                    if (menuIntroGroups[i] != null) menuIntroGroups[i].alpha = e;
                    if (menuIntroRects[i] != null)
                    {
                        float y = Mathf.LerpUnclamped(-44f, 0f, EaseOutBack(k));
                        menuIntroRects[i].anchoredPosition = menuIntroBasePositions[i] + new Vector2(0f, y);
                    }
                }

                yield return null;
            }

            for (int i = 0; i < count; i++)
            {
                if (menuIntroGroups[i] != null) menuIntroGroups[i].alpha = 1f;
                if (menuIntroRects[i] != null) menuIntroRects[i].anchoredPosition = menuIntroBasePositions[i];
            }

            introRoutine = null;
        }

        // ------------------------------------------------------------------
        // Settings panel
        // ------------------------------------------------------------------

        private void OpenSettings()
        {
            if (phase != UiPhase.MainMenu)
            {
                return;
            }

            phase = UiPhase.Settings;
            StopSettingsRoutine();
            settingsRoot.SetActive(true);
            settingsGroup.alpha = 0f;
            settingsGroup.interactable = true;
            settingsGroup.blocksRaycasts = true;
            menuContentGroup.interactable = false;
            settingsCard.localScale = Vector3.one * 0.88f;
            settingsCard.anchoredPosition = settingsCardBasePos + new Vector2(0f, -28f);
            RefreshSettingsVisuals();
            ClearSelection();
            settingsRoutine = StartCoroutine(SettingsTransitionRoutine(true));
        }

        private void CloseSettings()
        {
            if (phase != UiPhase.Settings)
            {
                return;
            }

            phase = UiPhase.MainMenu;
            StopSettingsRoutine();
            settingsGroup.interactable = false;
            settingsGroup.blocksRaycasts = false;
            settingsRoutine = StartCoroutine(SettingsTransitionRoutine(false));
        }

        private IEnumerator SettingsTransitionRoutine(bool opening)
        {
            float duration = opening ? 0.28f : 0.2f;
            float startAlpha = settingsGroup.alpha;
            float startScale = settingsCard.localScale.x;
            Vector2 startPos = settingsCard.anchoredPosition;
            float targetAlpha = opening ? 1f : 0f;
            float targetScale = opening ? 1f : 0.93f;
            Vector2 targetPos = opening ? settingsCardBasePos : settingsCardBasePos + new Vector2(0f, -16f);
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                float e = opening ? EaseOutCubic(k) : k * k;
                float scale = opening ? Mathf.LerpUnclamped(startScale, 1f, EaseOutBack(k)) : Mathf.Lerp(startScale, targetScale, e);
                settingsGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, e);
                settingsCard.localScale = new Vector3(scale, scale, 1f);
                settingsCard.anchoredPosition = Vector2.LerpUnclamped(startPos, targetPos, e);
                yield return null;
            }

            settingsGroup.alpha = targetAlpha;
            settingsCard.localScale = new Vector3(targetScale, targetScale, 1f);
            settingsCard.anchoredPosition = targetPos;
            if (!opening)
            {
                settingsRoot.SetActive(false);
                settingsCard.localScale = Vector3.one;
                settingsCard.anchoredPosition = settingsCardBasePos;
                menuContentGroup.interactable = phase == UiPhase.MainMenu;
                if (audioManager != null)
                {
                    audioManager.SaveSettings();
                }
            }

            settingsRoutine = null;
        }

        private void OnMasterVolumeChanged(float value)
        {
            if (syncingControls)
            {
                return;
            }

            if (audioManager != null)
            {
                audioManager.SetMasterVolume(value, false);
            }

            UpdateVolumeLabel(value);
        }

        // ------------------------------------------------------------------
        // Button callbacks
        // ------------------------------------------------------------------

        private void OnPlayClicked()
        {
            PlayClick();
            if (gameManager != null) gameManager.StartGameplay();
        }

        private void OnSettingsClicked()
        {
            PlayClick();
            OpenSettings();
        }

        private void OnMenuSoundClicked()
        {
            PlayClick();
            if (audioManager != null) audioManager.SetSoundEnabled(!audioManager.SoundEnabled);
            RefreshSettingsVisuals();
        }

        private void OnSoundToggleClicked()
        {
            PlayClick();
            if (audioManager != null) audioManager.SetSoundEnabled(!audioManager.SoundEnabled);
            RefreshSettingsVisuals();
        }

        private void OnMusicToggleClicked()
        {
            PlayClick();
            if (audioManager != null) audioManager.SetMusicEnabled(!audioManager.MusicEnabled);
            RefreshSettingsVisuals();
        }

        private void OnBackClicked()
        {
            PlayClick();
            CloseSettings();
        }

        private void OnPlayAgainClicked()
        {
            PlayClick();
            if (gameManager != null) gameManager.PlayAgain();
        }

        private void OnMainMenuClicked()
        {
            PlayClick();
            if (gameManager != null) gameManager.RestartGame();
        }

        private void PlayClick()
        {
            if (audioManager != null)
            {
                audioManager.PlayButtonClick();
            }
        }

        // ------------------------------------------------------------------
        // Visual refresh helpers
        // ------------------------------------------------------------------

        private void RefreshMenuTexts()
        {
            if (gameManager != null)
            {
                if (menuHighScoreValue != null) menuHighScoreValue.text = gameManager.HighScore.ToString();
                if (hudScoreValue != null) hudScoreValue.text = gameManager.Score.ToString();
                if (hudBestValue != null) hudBestValue.text = gameManager.HighScore.ToString();
                lastBest = gameManager.HighScore;
            }

            if (menuFooterText != null)
            {
                menuFooterText.text = Application.isMobilePlatform
                    ? "SWIPE TO STEER"
                    : "SWIPE OR USE ARROW KEYS TO STEER";
            }

            RefreshMenuSoundVisual();
        }

        private void RefreshHudTexts()
        {
            if (gameManager != null)
            {
                if (hudScoreValue != null) hudScoreValue.text = gameManager.Score.ToString();
                if (hudBestValue != null) hudBestValue.text = gameManager.HighScore.ToString();
                lastBest = gameManager.HighScore;
            }

            scorePulseTimer = -1f;
            bestPulseTimer = -1f;
            if (hudScoreValue != null) hudScoreValue.rectTransform.localScale = Vector3.one;
            if (hudBestValue != null) hudBestValue.rectTransform.localScale = Vector3.one;
        }

        private void RefreshMenuSoundVisual()
        {
            bool soundOn = audioManager == null || audioManager.SoundEnabled;
            if (menuSoundLabel != null)
            {
                menuSoundLabel.text = soundOn ? "SOUND ON" : "SOUND OFF";
                menuSoundLabel.color = soundOn ? TextPrimary : TextMuted;
            }

            if (menuSoundIcon != null)
            {
                menuSoundIcon.sprite = soundOn ? soundOnIcon : soundOffIcon;
                menuSoundIcon.color = soundOn ? Mint : TextMuted;
            }
        }

        private void RefreshSettingsVisuals()
        {
            bool soundOn = audioManager == null || audioManager.SoundEnabled;
            bool musicOn = audioManager == null || audioManager.MusicEnabled;
            float volume = audioManager != null ? audioManager.MasterVolume : 0.8f;

            if (settingsSoundValue != null)
            {
                settingsSoundValue.text = soundOn ? "ON" : "OFF";
                settingsSoundValue.color = soundOn ? OnPrimaryText : TextMuted;
            }

            if (settingsSoundButtonImage != null)
            {
                settingsSoundButtonImage.sprite = soundOn ? pillPrimarySprite : pillSecondarySprite;
            }

            if (settingsSoundIcon != null)
            {
                settingsSoundIcon.color = soundOn ? OnPrimaryText : TextMuted;
            }

            if (settingsMusicValue != null)
            {
                settingsMusicValue.text = musicOn ? "ON" : "OFF";
                settingsMusicValue.color = musicOn ? OnPrimaryText : TextMuted;
            }

            if (settingsMusicButtonImage != null)
            {
                settingsMusicButtonImage.sprite = musicOn ? pillPrimarySprite : pillSecondarySprite;
            }

            if (settingsMusicIcon != null)
            {
                settingsMusicIcon.color = musicOn ? OnPrimaryText : TextMuted;
            }

            if (masterVolumeSlider != null)
            {
                syncingControls = true;
                masterVolumeSlider.SetValueWithoutNotify(volume);
                syncingControls = false;
            }

            UpdateVolumeLabel(volume);
            RefreshMenuSoundVisual();
        }

        private void UpdateVolumeLabel(float value)
        {
            if (masterVolumeValue == null)
            {
                return;
            }

            int percent = Mathf.RoundToInt(Mathf.Clamp01(value) * 100f);
            masterVolumeValue.text = percent + "%";
            masterVolumeValue.color = percent > 0 ? Gold : TextMuted;
        }

        // ------------------------------------------------------------------
        // Per-frame ambient animation (unscaled time)
        // ------------------------------------------------------------------

        private void Update()
        {
            float time = Time.unscaledTime;

            if (menuBackdropGroup != null && menuBackdropGroup.gameObject.activeInHierarchy)
            {
                RotateRings(menuRings, time, 4f, -3f);
            }

            if (splashActive && splashRings != null)
            {
                RotateRings(splashRings, time, 9f, -5f);
            }

            if (splashActive && splashSnakeSegments != null && splashSnakeSegments.Length > 0)
            {
                AnimateSnake(splashSnakeSegments, splashSnakeBasePositions, time, 10f, 0.82f, 3.1f, 0.34f, 44f);
            }

            if (menuContentGroup != null && menuContentGroup.gameObject.activeInHierarchy && menuContentGroup.alpha > 0.01f
                && menuSnakeSegments != null && menuSnakeSegments.Length > 0)
            {
                AnimateSnake(menuSnakeSegments, menuSnakeBasePositions, time, 6.5f, 0.9f, 2.6f, 0.32f, 38f);
            }

            UpdatePulse(hudScoreValue, ref scorePulseTimer);
            UpdatePulse(hudBestValue, ref bestPulseTimer);

            if (gameOverRoot != null && gameOverRoot.activeSelf && newRecordBadge != null && newRecordBadge.activeSelf
                && badgePulseActive && newRecordBadgeRect != null)
            {
                float s = 1f + 0.04f * Mathf.Sin(time * 5.5f);
                newRecordBadgeRect.localScale = new Vector3(s, s, 1f);
            }

            if (phase == UiPhase.Settings && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                OnBackClicked();
            }
        }

        private static void RotateRings(RectTransform[] rings, float time, float speedEven, float speedOdd)
        {
            if (rings == null)
            {
                return;
            }

            for (int i = 0; i < rings.Length; i++)
            {
                if (rings[i] == null) continue;
                float speed = (i % 2 == 0) ? speedEven : speedOdd;
                rings[i].localRotation = Quaternion.Euler(0f, 0f, time * speed + i * 37f);
            }
        }

        private static void AnimateSnake(RectTransform[] segments, Vector2[] basePositions, float time, float amplitude,
            float wave, float speed, float rotationStrength, float spacing)
        {
            if (segments == null || basePositions == null)
            {
                return;
            }

            int count = Mathf.Min(segments.Length, basePositions.Length);
            for (int i = 0; i < count; i++)
            {
                RectTransform segment = segments[i];
                if (segment == null) continue;

                float phase = i * wave - time * speed;
                Vector2 position = basePositions[i];
                position.y += Mathf.Sin(phase) * amplitude;
                position.x += Mathf.Cos(phase * 0.5f) * 1.6f;
                segment.anchoredPosition = position;

                float slope = amplitude * wave * Mathf.Cos(phase) / Mathf.Max(1f, spacing);
                float angle = Mathf.Atan(slope) * Mathf.Rad2Deg * rotationStrength;
                segment.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        private void UpdatePulse(TMP_Text label, ref float timer)
        {
            if (label == null || timer < 0f)
            {
                return;
            }

            timer += Time.unscaledDeltaTime;
            const float duration = 0.3f;
            float k = Mathf.Clamp01(timer / duration);
            float scale = 1f + 0.3f * Mathf.Sin(k * Mathf.PI) * (1f - k * 0.25f);
            label.rectTransform.localScale = new Vector3(scale, scale, 1f);
            if (k >= 1f)
            {
                timer = -1f;
                label.rectTransform.localScale = Vector3.one;
            }
        }

        // ------------------------------------------------------------------
        // Coroutine / utility helpers
        // ------------------------------------------------------------------

        private void StopTransition()
        {
            if (transitionRoutine != null)
            {
                StopCoroutine(transitionRoutine);
                transitionRoutine = null;
            }
        }

        private void StopIntro()
        {
            if (introRoutine != null)
            {
                StopCoroutine(introRoutine);
                introRoutine = null;
            }
        }

        private void StopSettingsRoutine()
        {
            if (settingsRoutine != null)
            {
                StopCoroutine(settingsRoutine);
                settingsRoutine = null;
            }
        }

        private void StopBadgeRoutine()
        {
            if (badgeRoutine != null)
            {
                StopCoroutine(badgeRoutine);
                badgeRoutine = null;
            }

            badgePulseActive = false;
            if (newRecordBadgeRect != null)
            {
                newRecordBadgeRect.localScale = Vector3.one;
            }
        }

        private static void ClearSelection()
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        private static float EaseOutCubic(float k)
        {
            k = Mathf.Clamp01(k);
            float inv = 1f - k;
            return 1f - inv * inv * inv;
        }

        private static float EaseInOut(float k)
        {
            k = Mathf.Clamp01(k);
            return k * k * (3f - 2f * k);
        }

        private static float EaseOutBack(float k)
        {
            k = Mathf.Clamp01(k);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float inv = k - 1f;
            return 1f + c3 * inv * inv * inv + c1 * inv * inv;
        }
    }
}
