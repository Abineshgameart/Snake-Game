using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using SnakeGame;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SnakeGameEditor
{
    /// <summary>Temporary verification helpers (deleted after UI sign-off).</summary>
    public static class ArcadeTestHooks
    {
        private static readonly StringBuilder LogBuilder = new StringBuilder();
        private const BindingFlags Priv = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        public static string GetLog() { return LogBuilder.ToString(); }
        public static void ClearLog() { LogBuilder.Length = 0; }
        private static void L(string s) { LogBuilder.AppendLine(s); }

        private static T Field<T>(object target, string name) where T : class
        {
            FieldInfo f = target.GetType().GetField(name, Priv);
            return f != null ? f.GetValue(target) as T : null;
        }

        private static object FieldRaw(object target, string name)
        {
            FieldInfo f = target.GetType().GetField(name, Priv);
            return f != null ? f.GetValue(target) : null;
        }

        private static Button FindButton(string name)
        {
            GameObject go = GameObject.Find(name);
            return go != null ? go.GetComponent<Button>() : null;
        }

        private static Vector2 ScreenPoint(Component c)
        {
            RectTransform rt = (RectTransform)c.transform;
            return RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(rt.rect.center));
        }

        private static PointerEventData MakePointer(Vector2 screenPos)
        {
            PointerEventData ped = new PointerEventData(EventSystem.current)
            {
                position = screenPos,
                button = PointerEventData.InputButton.Left,
                clickCount = 1
            };
            List<RaycastResult> results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(ped, results);
            if (results.Count > 0)
            {
                ped.pointerCurrentRaycast = results[0];
                ped.pointerPressRaycast = results[0];
            }

            return ped;
        }

        private static string TopHit(Vector2 screenPos, out PointerEventData ped, out GameObject top)
        {
            ped = MakePointer(screenPos);
            top = ped.pointerCurrentRaycast.gameObject;
            return top != null ? top.name : "NONE";
        }

        public static string ClickButton(string buttonName)
        {
            Button button = FindButton(buttonName);
            if (button == null) return "MISSING button " + buttonName;
            if (!button.gameObject.activeInHierarchy) return "INACTIVE button " + buttonName;
            Vector2 sp = ScreenPoint(button);
            PointerEventData ped;
            GameObject top;
            string topName = TopHit(sp, out ped, out top);
            if (top == null) return "NO HIT for " + buttonName + " at " + sp;
            ExecuteEvents.ExecuteHierarchy(top, ped, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(top, ped, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.ExecuteHierarchy(top, ped, ExecuteEvents.pointerClickHandler);
            return "clicked " + buttonName + " (hit=" + topName + ", interactable=" + button.interactable + ")";
        }

        public static string SlideTo(string sliderName, float normalized)
        {
            GameObject go = GameObject.Find(sliderName);
            if (go == null) return "MISSING slider " + sliderName;
            Slider slider = go.GetComponent<Slider>();
            Transform track = go.transform.Find("Background");
            RectTransform trackRt = (RectTransform)track;
            RectTransform handleRt = slider.handleRect;
            float xMin = trackRt.rect.xMin + 28f;
            float xMax = trackRt.rect.xMax - 28f;
            float localX = Mathf.Lerp(xMin, xMax, normalized);
            Vector2 sp = RectTransformUtility.WorldToScreenPoint(null, trackRt.TransformPoint(new Vector3(localX, 0f, 0f)));
            PointerEventData ped;
            GameObject top;
            string topName = TopHit(sp, out ped, out top);
            if (top == null) return "NO HIT for slider " + sliderName + " at " + sp;
            ExecuteEvents.ExecuteHierarchy(top, ped, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(top, ped, ExecuteEvents.pointerUpHandler);
            return "slider " + sliderName + " hit=" + topName + " value=" + slider.value.ToString("F3") + " handle=" + (handleRt != null);
        }

        public static IEnumerator ButtonFxProbe(string buttonName)
        {
            Button b = FindButton(buttonName);
            if (b == null) { L("ButtonFxProbe missing " + buttonName); yield break; }
            Vector2 sp = ScreenPoint(b);
            PointerEventData ped;
            GameObject top;
            TopHit(sp, out ped, out top);
            L("fx start " + buttonName + " top=" + (top != null ? top.name : "NONE") + " scale=" + b.transform.localScale.x.ToString("F3"));
            ExecuteEvents.ExecuteHierarchy(top, ped, ExecuteEvents.pointerEnterHandler);
            yield return new WaitForSecondsRealtime(0.25f);
            L("fx hover scale=" + b.transform.localScale.x.ToString("F3") + " imgColor=" + b.targetGraphic.color);
            ExecuteEvents.ExecuteHierarchy(top, ped, ExecuteEvents.pointerDownHandler);
            yield return new WaitForSecondsRealtime(0.2f);
            L("fx press scale=" + b.transform.localScale.x.ToString("F3") + " imgColor=" + b.targetGraphic.color);
            ExecuteEvents.ExecuteHierarchy(top, ped, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.ExecuteHierarchy(top, ped, ExecuteEvents.pointerExitHandler);
            yield return new WaitForSecondsRealtime(0.3f);
            L("fx released scale=" + b.transform.localScale.x.ToString("F3") + " imgColor=" + b.targetGraphic.color);
        }

        public static string GeometryCheck()
        {
            StringBuilder sb = new StringBuilder();
            GameManager gm = UnityEngine.Object.FindAnyObjectByType<GameManager>();
            GridManager grid = UnityEngine.Object.FindAnyObjectByType<GridManager>();
            UIManager ui = UnityEngine.Object.FindAnyObjectByType<UIManager>();
            Camera cam = Camera.main;
            Canvas canvas = ui.GetComponentInParent<Canvas>();
            CanvasScaler scaler = ui.GetComponentInParent<CanvasScaler>();
            RectTransform hud = ui.HudRoot;
            Vector3[] hudCorners = new Vector3[4];
            hud.GetWorldCorners(hudCorners);
            float hudBottomWorldY = hudCorners[0].y;
            float hudTopWorldY = hudCorners[1].y;
            Vector3 wallTopWorld = cam.WorldToScreenPoint(new Vector3(0f, (grid.Height * 0.5f + 1f) * grid.CellSize, 0f));
            Vector3 playTopWorld = cam.WorldToScreenPoint(new Vector3(0f, (grid.Height * 0.5f + 0.5f) * grid.CellSize, 0f));
            sb.AppendLine("screen=" + Screen.width + "x" + Screen.height + " aspect=" + ((float)Screen.width / Screen.height).ToString("F3") + " canvas=" + canvas.pixelRect.size + " scale=" + canvas.scaleFactor.ToString("F3") + " ref=" + scaler.referenceResolution + " match=" + scaler.matchWidthOrHeight);
            sb.AppendLine("HUD worldTop=" + hudTopWorldY.ToString("F1") + " worldBottom=" + hudBottomWorldY.ToString("F1") + " anchored=" + hud.anchoredPosition + "  screenTop=" + (Screen.height - hudTopWorldY).ToString("F1") + " screenBottom=" + (Screen.height - hudBottomWorldY).ToString("F1"));
            sb.AppendLine("wallTopScreen(fromBottom)=" + wallTopWorld.y.ToString("F1") + " playTopRowCenterScreen=" + playTopWorld.y.ToString("F1") + " gapAboveWallPx=" + (hudBottomWorldY - wallTopWorld.y).ToString("F1") + " gapAbovePlayPx=" + (hudBottomWorldY - playTopWorld.y).ToString("F1"));
            sb.AppendLine("HUD clears wall=" + (hudBottomWorldY > wallTopWorld.y + 0.5f) + " topMarginPx=" + (Screen.height - hudTopWorldY).ToString("F1"));
            // main menu panel extents in canvas units
            Transform card = GameObject.Find("SettingsCard") != null ? GameObject.Find("SettingsCard").transform : null;
            if (card != null && card.gameObject.activeInHierarchy)
            {
                RectTransform crt = (RectTransform)card;
                Vector3[] cc = new Vector3[4];
                crt.GetWorldCorners(cc);
                sb.AppendLine("SettingsCard screen px: x " + cc[0].x.ToString("F1") + ".." + cc[2].x.ToString("F1") + " yBottom " + cc[0].y.ToString("F1") + ".." + cc[2].y.ToString("F1") + " fits=" + (cc[0].x >= 0 && cc[2].x <= Screen.width && cc[0].y >= 0 && cc[2].y <= Screen.height));
            }

            return sb.ToString();
        }

        public static string Snapshot()
        {
            StringBuilder sb = new StringBuilder();
            GameManager gm = UnityEngine.Object.FindAnyObjectByType<GameManager>();
            UIManager ui = UnityEngine.Object.FindAnyObjectByType<UIManager>();
            AudioManager am = UnityEngine.Object.FindAnyObjectByType<AudioManager>();
            sb.AppendLine("state=" + gm.State + " score=" + gm.Score + " high=" + gm.HighScore + " timeScale=" + Time.timeScale + " t=" + Time.unscaledTime.ToString("F2") + " screen=" + Screen.width + "x" + Screen.height);
            foreach (string n in new[] { "SplashScreen", "MenuBackdrop", "MainMenu", "GameplayHUD", "SettingsPanel", "GameOverPanel" })
            {
                GameObject go = GameObject.Find(n);
                CanvasGroup cg = go != null ? go.GetComponent<CanvasGroup>() : null;
                sb.AppendLine("  " + n + " active=" + (go != null && go.activeSelf) + (cg != null ? " alpha=" + cg.alpha.ToString("F2") + " interactable=" + cg.interactable + " blocks=" + cg.blocksRaycasts : ""));
            }

            CanvasGroup splash = Field<CanvasGroup>(ui, "splashGroup");
            sb.AppendLine("  splashGroup(alpha)=" + (splash != null ? splash.alpha.ToString("F2") : "null"));
            GameObject badge = Field<GameObject>(ui, "newRecordBadge");
            RectTransform badgeRect = Field<RectTransform>(ui, "newRecordBadgeRect");
            sb.AppendLine("  badge active=" + (badge != null && badge.activeSelf) + " scale=" + (badgeRect != null ? badgeRect.localScale.x.ToString("F3") : "null"));
            TMP_Text menuHigh = Field<TMP_Text>(ui, "menuHighScoreValue");
            TMP_Text hudScore = Field<TMP_Text>(ui, "hudScoreValue");
            TMP_Text hudBest = Field<TMP_Text>(ui, "hudBestValue");
            TMP_Text finalScore = Field<TMP_Text>(ui, "gameOverFinalScore");
            TMP_Text bestScore = Field<TMP_Text>(ui, "gameOverBestScore");
            TMP_Text soundValue = Field<TMP_Text>(ui, "settingsSoundValue");
            TMP_Text musicValue = Field<TMP_Text>(ui, "settingsMusicValue");
            TMP_Text volumeValue = Field<TMP_Text>(ui, "masterVolumeValue");
            TMP_Text menuSoundLabel = Field<TMP_Text>(ui, "menuSoundLabel");
            TMP_Text footer = Field<TMP_Text>(ui, "menuFooterText");
            Slider slider = Field<Slider>(ui, "masterVolumeSlider");
            Image soundImg = Field<Image>(ui, "settingsSoundButtonImage");
            sb.AppendLine("  texts: menuHigh=" + (menuHigh != null ? menuHigh.text : "?") + " hudScore=" + (hudScore != null ? hudScore.text : "?") + " hudBest=" + (hudBest != null ? hudBest.text : "?") + " final=" + (finalScore != null ? finalScore.text : "?") + " best=" + (bestScore != null ? bestScore.text : "?"));
            sb.AppendLine("  settings: soundValue=" + (soundValue != null ? soundValue.text + "/" + soundValue.color : "?") + " musicValue=" + (musicValue != null ? musicValue.text + "/" + musicValue.color : "?") + " volumeValue=" + (volumeValue != null ? volumeValue.text : "?") + " slider=" + (slider != null ? slider.value.ToString("F3") : "?") + " soundSprite=" + (soundImg != null && soundImg.sprite != null ? soundImg.sprite.name : "?"));
            sb.AppendLine("  menuSoundLabel=" + (menuSoundLabel != null ? menuSoundLabel.text : "?") + " footer=" + (footer != null ? footer.text : "?"));
            sb.AppendLine("  audio: sfx=" + am.SoundEnabled + " music=" + am.MusicEnabled + " volume=" + am.MasterVolume.ToString("F3") + " listener=" + AudioListener.volume.ToString("F3") + " musicPlaying=" + (Field<AudioSource>(am, "musicSource") != null && Field<AudioSource>(am, "musicSource").isPlaying) + " musicVol=" + (Field<AudioSource>(am, "musicSource") != null ? Field<AudioSource>(am, "musicSource").volume.ToString("F3") : "?"));
            sb.AppendLine("  prefs: high=" + PlayerPrefs.GetInt("Snake.HighScore", 0) + " sfx=" + PlayerPrefs.GetInt("Snake.SoundEnabled", 1) + " music=" + PlayerPrefs.GetInt("Snake.MusicEnabled", 1) + " vol=" + PlayerPrefs.GetFloat("Snake.MasterVolume", 0.8f).ToString("F3"));
            return sb.ToString();
        }

        private static void PlaceFoodAhead(SnakeController snake, FoodSpawner spawner, GridManager grid)
        {
            GameObject food = Field<GameObject>(spawner, "currentFood");
            if (food == null) return;
            Vector2Int cell = snake.NextHeadCell;
            FieldInfo backing = typeof(FoodSpawner).GetField("<CurrentCell>k__BackingField", Priv);
            backing.SetValue(spawner, cell);
            if (!food.activeSelf) food.SetActive(true);
            food.transform.position = grid.GridToWorld(cell);
        }

        /// <summary>
        /// If state is Ready/MainMenu clicks Play; if GameOver clicks Play Again. Feeds N foods then lets
        /// the snake crash into the wall and leaves Game Over displayed (timeScale reset to 0 for stable captures).
        /// </summary>
        public static IEnumerator PlayFeedCrash(int foods, string shotName)
        {
            GameManager gm = UnityEngine.Object.FindAnyObjectByType<GameManager>();
            Time.timeScale = 1f;
            string startName = gm.State == GameState.GameOver ? "PlayAgainButton" : "PlayButton";
            L("PlayFeedCrash start state=" + gm.State + " clicking " + startName + ": " + ClickButton(startName));
            float wait = 0f;
            while (gm.State != GameState.Playing && wait < 2f) { wait += Time.unscaledDeltaTime; yield return null; }
            L("after click state=" + gm.State + " score=" + gm.Score + " high=" + gm.HighScore);
            yield return new WaitForSecondsRealtime(0.55f);
            L("HUD after transition: " + Snapshot().Replace("\n", " | "));
            if (gm.State != GameState.Playing) { yield break; }

            SnakeController snake = UnityEngine.Object.FindAnyObjectByType<SnakeController>();
            FoodSpawner spawner = UnityEngine.Object.FindAnyObjectByType<FoodSpawner>();
            GridManager grid = UnityEngine.Object.FindAnyObjectByType<GridManager>();
            Time.timeScale = 3f;

            int target = gm.Score + foods;
            int guard = 0;
            while (gm.State == GameState.Playing && gm.Score < target && guard++ < 600)
            {
                PlaceFoodAhead(snake, spawner, grid);
                yield return new WaitForSecondsRealtime(0.015f);
            }

            L("fed: state=" + gm.State + " score=" + gm.Score + " high=" + gm.HighScore + " guard=" + guard);
            int crashGuard = 0;
            while (gm.State == GameState.Playing && crashGuard++ < 800)
            {
                yield return new WaitForSecondsRealtime(0.015f);
            }

            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(1.05f);
            L("after crash: " + Snapshot().Replace("\n", " | "));
            if (!string.IsNullOrEmpty(shotName))
            {
                ScreenCapture.CaptureScreenshot("Library/SnakeVerify/" + shotName + ".png");
                yield return null;
                yield return null;
            }
        }

        public static IEnumerator PlayAgainNoFeed(string shotName)
        {
            GameManager gm = UnityEngine.Object.FindAnyObjectByType<GameManager>();
            Time.timeScale = 0f;
            L("PlayAgain click: " + ClickButton("PlayAgainButton"));
            yield return new WaitForSecondsRealtime(0.75f);
            L("after PlayAgain no feed: " + Snapshot().Replace("\n", " | "));
            if (!string.IsNullOrEmpty(shotName))
            {
                ScreenCapture.CaptureScreenshot("Library/SnakeVerify/" + shotName + ".png");
                yield return null;
                yield return null;
            }
        }

        public static IEnumerator MainMenuFromGameOver(string shotName)
        {
            GameManager gm = UnityEngine.Object.FindAnyObjectByType<GameManager>();
            Time.timeScale = 1f;
            L("MainMenu click: " + ClickButton("GameOverMenuButton"));
            yield return new WaitForSecondsRealtime(1.0f);
            Time.timeScale = 0f;
            L("after MainMenu: " + Snapshot().Replace("\n", " | "));
            if (!string.IsNullOrEmpty(shotName))
            {
                ScreenCapture.CaptureScreenshot("Library/SnakeVerify/" + shotName + ".png");
                yield return null;
                yield return null;
            }
        }

        public static IEnumerator SettingsFlow(string prefix)
        {
            Time.timeScale = 0f;
            L("== settings flow " + prefix + " ==");
            L("open settings: " + ClickButton("SettingsButton"));
            yield return new WaitForSecondsRealtime(0.6f);
            L("opened: " + Snapshot().Replace("\n", " | "));
            ScreenCapture.CaptureScreenshot("Library/SnakeVerify/" + prefix + "_settings_default.png");
            yield return null;

            L("toggle SFX: " + ClickButton("SettingsSoundButton"));
            yield return null;
            L("after SFX off: " + Snapshot().Replace("\n", " | "));
            L("toggle Music: " + ClickButton("SettingsMusicButton"));
            yield return null;
            L("after Music off: " + Snapshot().Replace("\n", " | "));
            L("slide volume: " + SlideTo("MasterVolumeSlider", 0.4f));
            yield return null;
            L("after slide: " + Snapshot().Replace("\n", " | "));
            yield return new WaitForSecondsRealtime(0.25f);
            ScreenCapture.CaptureScreenshot("Library/SnakeVerify/" + prefix + "_settings_changed.png");
            yield return null;
            yield return null;

            L("back: " + ClickButton("SettingsBackButton"));
            yield return new WaitForSecondsRealtime(0.6f);
            L("after back: " + Snapshot().Replace("\n", " | "));
            L("menu sound toggle 1: " + ClickButton("MenuSoundButton"));
            yield return null;
            L("menu sound after toggle 1: " + Snapshot().Replace("\n", " | "));
            L("menu sound toggle 2: " + ClickButton("MenuSoundButton"));
            yield return null;
            L("menu sound after toggle 2: " + Snapshot().Replace("\n", " | "));
            yield return null;
        }
    }
}
