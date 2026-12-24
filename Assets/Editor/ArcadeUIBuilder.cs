using System.Collections.Generic;
using SnakeGame;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeGameEditor
{
    /// <summary>
    /// One-shot editor builder (temporary) that constructs the arcade UI hierarchy inside Main.unity
    /// and wires GameManager, UIManager and AudioManager references. Invoked through execute_code.
    /// </summary>
    public static class ArcadeUIBuilder
    {
        private const string ArtDir = "Assets/UI/Arcade/";

        private static readonly Color Ink = Hex("#04251A");
        private static readonly Color Mint = Hex("#2BE08F");
        private static readonly Color MintBright = Hex("#5CFFC0");
        private static readonly Color Cyan = Hex("#5BE1FF");
        private static readonly Color Gold = Hex("#FFD166");
        private static readonly Color TextPrimary = Hex("#F4F8FF");
        private static readonly Color TextMuted = Hex("#9FB0D0");
        private static readonly Color TextDim = Hex("#7488B0");
        private static readonly Color Coral = Hex("#FF5D73");

        private static Color Hex(string hex, float a = 1f)
        {
            Color c;
            ColorUtility.TryParseHtmlString(hex, out c);
            c.a = a;
            return c;
        }

        // ------------------------------------------------------------------
        // Low level helpers
        // ------------------------------------------------------------------

        private static TMP_FontAsset LoadFont(string key)
        {
            string file;
            switch (key)
            {
                case "display": file = "Bungee-Regular SDF"; break;
                case "semibold": file = "ChakraPetch-SemiBold SDF"; break;
                case "bold": file = "ChakraPetch-Bold SDF"; break;
                default: file = "ChakraPetch-Medium SDF"; break;
            }

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/" + file + ".asset");
            if (font == null)
            {
                throw new System.Exception("Missing TMP font asset: " + file);
            }

            return font;
        }

        private static Sprite Art(string file)
        {
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + file);
            if (s == null)
            {
                throw new System.Exception("Missing sprite: " + ArtDir + file);
            }

            return s;
        }

        private static Texture2D ArtTexture(string file)
        {
            Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtDir + file);
            if (t == null)
            {
                throw new System.Exception("Missing texture: " + ArtDir + file);
            }

            return t;
        }

        private static GameObject NewUI(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            return go;
        }

        private static RectTransform AtCenter(GameObject go, float x, float y, float w, float h)
        {
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            rt.localScale = Vector3.one;
            return rt;
        }

        private static RectTransform AtAnchor(GameObject go, Vector2 anchor, Vector2 pivot, float x, float y, float w, float h)
        {
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            rt.localScale = Vector3.one;
            return rt;
        }

        private static RectTransform Fill(GameObject go, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        private static Image Img(GameObject go, string artFile, Color color, Image.Type type = Image.Type.Simple, bool raycast = false)
        {
            Image img = go.GetComponent<Image>();
            if (img == null)
            {
                img = go.AddComponent<Image>();
            }

            img.sprite = Art(artFile);
            img.color = color;
            img.type = type;
            img.raycastTarget = raycast;
            img.preserveAspect = false;
            img.pixelsPerUnitMultiplier = 1f;
            img.useSpriteMesh = false;
            return img;
        }

        private static Image ImgAt(Transform parent, string name, string artFile, Color color, float x, float y, float w, float h, Image.Type type = Image.Type.Simple, bool preserveAspect = false)
        {
            GameObject go = NewUI(name, parent);
            AtCenter(go, x, y, w, h);
            Image img = Img(go, artFile, color, type);
            img.preserveAspect = preserveAspect;
            return img;
        }

        private static Image Shadow(Transform parent, float x, float y, float w, float h, Color color, string name = "Shadow")
        {
            GameObject go = NewUI(name, parent);
            AtCenter(go, x, y, w, h);
            return Img(go, "ui_shadow.png", color);
        }

        private static CanvasGroup Group(GameObject go, float alpha = 1f, bool interactable = true, bool blocks = true)
        {
            CanvasGroup cg = go.GetComponent<CanvasGroup>();
            if (cg == null)
            {
                cg = go.AddComponent<CanvasGroup>();
            }

            cg.alpha = alpha;
            cg.interactable = interactable;
            cg.blocksRaycasts = blocks;
            return cg;
        }

        private static TextMeshProUGUI Txt(Transform parent, string name, string content, string fontKey, float size, Color color,
            TextAlignmentOptions align, float x, float y, float w, float h, float spacing = 0f)
        {
            GameObject go = NewUI(name, parent);
            AtCenter(go, x, y, w, h);
            TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
            t.font = LoadFont(fontKey);
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.characterSpacing = spacing;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.enableAutoSizing = false;
            t.richText = false;
            return t;
        }

        private static void Gradient(TextMeshProUGUI t, Color top, Color bottom)
        {
            t.color = Color.white;
            t.enableVertexGradient = true;
            t.colorGradient = new VertexGradient(top, top, bottom, bottom);
        }

        private static Button MakeButton(GameObject go, Image target)
        {
            Button button = go.AddComponent<Button>();
            button.targetGraphic = target;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = button.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = Color.white;
            cb.selectedColor = Color.white;
            cb.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            cb.disabledColor = new Color(0.78f, 0.78f, 0.78f, 0.5f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            button.colors = cb;
            Navigation nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            go.AddComponent<UIButtonFx>();
            return button;
        }

        private static Button PillButton(Transform parent, string wrapperName, string buttonName, string pillFile,
            float x, float y, float w, float h, Color shadowColor, out RectTransform wrapper, float shadowY = -10f)
        {
            GameObject wgo = NewUI(wrapperName, parent);
            wrapper = AtCenter(wgo, x, y, w, h);
            Shadow(wgo.transform, 0f, shadowY, w + 76f, h + 66f, shadowColor);

            GameObject bgo = NewUI(buttonName, wgo.transform);
            Fill(bgo);
            Image img = Img(bgo, pillFile, Color.white, Image.Type.Sliced, true);
            return MakeButton(bgo, img);
        }

        private static RectTransform Orbit(Transform parent, string name, float size, float x, float y, Color ringColor, Color orbColor, float orbSize)
        {
            GameObject go = NewUI(name, parent);
            RectTransform rt = AtCenter(go, x, y, size, size);

            GameObject ring = NewUI("Ring", go.transform);
            Fill(ring);
            Img(ring, "ui_ring.png", ringColor);

            GameObject orb = NewUI("Orb", go.transform);
            AtCenter(orb, 0f, size * 0.44f, orbSize, orbSize);
            Img(orb, "ui_circle.png", orbColor);

            GameObject orb2 = NewUI("OrbInner", go.transform);
            AtCenter(orb2, -size * 0.36f, 0f, orbSize * 0.55f, orbSize * 0.55f);
            Color inner = orbColor;
            inner.a *= 0.8f;
            Img(orb2, "ui_circle.png", inner);

            return rt;
        }

        private static void AddBackdropLayers(Transform parent, float glowStrength, float ringAlphaScale)
        {
            GameObject gradient = NewUI("Gradient", parent);
            Fill(gradient);
            Img(gradient, "bg_gradient.png", Color.white);

            GameObject glowViolet = NewUI("GlowViolet", parent);
            AtAnchor(glowViolet, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), -190f, -90f, 1220f, 1060f);
            Img(glowViolet, "ui_glow_radial.png", new Color(0.42f, 0.34f, 1f, 0.34f * glowStrength));

            GameObject glowCenter = NewUI("GlowCenter", parent);
            AtCenter(glowCenter, 0f, 100f, 1180f, 740f);
            Img(glowCenter, "ui_glow_radial.png", new Color(0.2f, 0.75f, 1f, 0.13f * glowStrength));

            GameObject glowMint = NewUI("GlowMint", parent);
            AtAnchor(glowMint, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), 250f, 80f, 1150f, 1000f);
            Img(glowMint, "ui_glow_radial.png", new Color(0.3f, 1f, 0.7f, 0.30f * glowStrength));

            GameObject grid = NewUI("GridDots", parent);
            Fill(grid);
            RawImage raw = grid.AddComponent<RawImage>();
            raw.texture = ArtTexture("bg_grid.png");
            raw.color = new Color(0.55f, 0.75f, 1f, 0.13f);
            raw.uvRect = new Rect(0f, 0f, 15f, 8.5f);
            raw.raycastTarget = false;

            GameObject rings = NewUI("Rings", parent);
            AtCenter(rings, 0f, 70f, 100f, 100f);
            Orbit(rings.transform, "RingOuter", 1500f, 0f, 0f,
                new Color(1f, 1f, 1f, 0.035f * ringAlphaScale), new Color(1f, 0.82f, 0.4f, 0.55f * ringAlphaScale), 12f);
            Orbit(rings.transform, "RingMid", 1120f, 0f, 0f,
                new Color(0.22f, 0.82f, 1f, 0.06f * ringAlphaScale), new Color(0.36f, 0.9f, 1f, 0.7f * ringAlphaScale), 13f);
            Orbit(rings.transform, "RingInner", 760f, 0f, 0f,
                new Color(0.17f, 0.88f, 0.56f, 0.09f * ringAlphaScale), new Color(0.36f, 1f, 0.75f, 0.8f * ringAlphaScale), 16f);

            GameObject vignette = NewUI("Vignette", parent);
            Fill(vignette);
            Img(vignette, "bg_vignette.png", Color.white);
        }

        private static RectTransform[] CollectRingChildren(Transform ringsRoot)
        {
            List<RectTransform> list = new List<RectTransform>();
            foreach (Transform child in ringsRoot)
            {
                list.Add((RectTransform)child);
            }

            return list.ToArray();
        }

        private static Slider MakeSlider(Transform parent, string name, float x, float y, float w, float h)
        {
            GameObject go = NewUI(name, parent);
            AtCenter(go, x, y, w, h);
            Slider slider = go.AddComponent<Slider>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.transition = Selectable.Transition.None;
            Navigation nav = slider.navigation;
            nav.mode = Navigation.Mode.None;
            slider.navigation = nav;

            GameObject bgGo = NewUI("Background", go.transform);
            RectTransform bgRt = (RectTransform)bgGo.transform;
            bgRt.anchorMin = new Vector2(0f, 0.5f);
            bgRt.anchorMax = new Vector2(1f, 0.5f);
            bgRt.pivot = new Vector2(0.5f, 0.5f);
            bgRt.anchoredPosition = Vector2.zero;
            bgRt.sizeDelta = new Vector2(0f, 26f);
            Img(bgGo, "ui_bar_track.png", Color.white, Image.Type.Sliced, true);

            GameObject fillArea = NewUI("Fill Area", go.transform);
            RectTransform faRt = (RectTransform)fillArea.transform;
            faRt.anchorMin = new Vector2(0f, 0.5f);
            faRt.anchorMax = new Vector2(1f, 0.5f);
            faRt.pivot = new Vector2(0.5f, 0.5f);
            faRt.offsetMin = new Vector2(4f, -9f);
            faRt.offsetMax = new Vector2(-4f, 9f);

            GameObject fillGo = NewUI("Fill", fillArea.transform);
            Fill(fillGo);
            Img(fillGo, "ui_bar_fill.png", Color.white, Image.Type.Sliced);

            GameObject slideArea = NewUI("Handle Slide Area", go.transform);
            RectTransform saRt = (RectTransform)slideArea.transform;
            saRt.anchorMin = new Vector2(0f, 0.5f);
            saRt.anchorMax = new Vector2(1f, 0.5f);
            saRt.pivot = new Vector2(0.5f, 0.5f);
            saRt.offsetMin = new Vector2(28f, -24f);
            saRt.offsetMax = new Vector2(-28f, 24f);

            GameObject handleGo = NewUI("Handle", slideArea.transform);
            RectTransform handleRt = (RectTransform)handleGo.transform;
            handleRt.anchorMin = new Vector2(0.8f, 0f);
            handleRt.anchorMax = new Vector2(0.8f, 1f);
            handleRt.pivot = new Vector2(0.5f, 0.5f);
            handleRt.offsetMin = new Vector2(-28f, 0f);
            handleRt.offsetMax = new Vector2(28f, 0f);
            Image handleImg = Img(handleGo, "ui_slider_knob.png", Color.white, Image.Type.Simple, true);
            handleImg.preserveAspect = true;

            slider.fillRect = (RectTransform)fillGo.transform;
            slider.handleRect = handleRt;
            slider.targetGraphic = handleImg;
            slider.SetValueWithoutNotify(0.8f);
            return slider;
        }

        // ------------------------------------------------------------------
        // Serialized field wiring
        // ------------------------------------------------------------------

        private static void SetRef(SerializedObject so, string field, Object value)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null)
            {
                throw new System.Exception("Missing serialized field: " + field);
            }

            p.objectReferenceValue = value;
        }

        private static void SetRefs(SerializedObject so, string field, Object[] values)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null)
            {
                throw new System.Exception("Missing serialized field: " + field);
            }

            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static void SetFloat(SerializedObject so, string field, float value)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null)
            {
                throw new System.Exception("Missing serialized field: " + field);
            }

            p.floatValue = value;
        }

        // ------------------------------------------------------------------
        // Build entry point
        // ------------------------------------------------------------------

        public static string Build()
        {
            GameObject canvasGo = GameObject.Find("Canvas");
            if (canvasGo == null)
            {
                return "ERROR: Canvas not found";
            }

            GameManager gm = Object.FindAnyObjectByType<GameManager>();
            AudioManager am = Object.FindAnyObjectByType<AudioManager>();
            if (gm == null || am == null)
            {
                return "ERROR: GameManager or AudioManager missing";
            }

            // Clean previous build.
            for (int i = canvasGo.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(canvasGo.transform.GetChild(i).gameObject);
            }

            UIManager oldUi = canvasGo.GetComponent<UIManager>();
            if (oldUi != null)
            {
                Object.DestroyImmediate(oldUi);
            }

            Transform oldMusic = am.transform.Find("MusicAudio");
            if (oldMusic != null)
            {
                Object.DestroyImmediate(oldMusic.gameObject);
            }

            Transform canvas = canvasGo.transform;

            // ==============================================================
            // 1. MENU BACKDROP
            // ==============================================================
            GameObject backdrop = NewUI("MenuBackdrop", canvas);
            Fill(backdrop);
            CanvasGroup menuBackdropGroup = Group(backdrop, 1f, false, true);
            AddBackdropLayers(backdrop.transform, 1f, 1f);
            Transform backdropRings = backdrop.transform.Find("Rings");
            RectTransform[] menuRings = CollectRingChildren(backdropRings);

            // ==============================================================
            // 2. MAIN MENU
            // ==============================================================
            GameObject menu = NewUI("MainMenu", canvas);
            Fill(menu);
            CanvasGroup menuContentGroup = Group(menu, 1f, true, true);

            // --- Title group (intro 0)
            GameObject titleGo = NewUI("TitleGroup", menu.transform);
            AtCenter(titleGo, 0f, 365f, 1000f, 230f);
            CanvasGroup titleGroup = Group(titleGo, 1f, false, false);

            Image titleGlow = ImgAt(titleGo.transform, "TitleGlow", "ui_glow_radial.png", new Color(0.3f, 1f, 0.72f, 0.22f), 36f, 4f, 760f, 440f);
            titleGlow.raycastTarget = false;

            Image titleMascot = ImgAt(titleGo.transform, "Mascot", "ui_snake_head.png", Color.white, -332f, 4f, 176f, 176f);
            titleMascot.transform.localRotation = Quaternion.Euler(0f, 0f, 8f);

            TextMeshProUGUI titleShadow = Txt(titleGo.transform, "TitleShadow", "SNAKE", "display", 154, new Color(0.01f, 0.06f, 0.11f, 0.9f), TextAlignmentOptions.Center, 42f, 15f, 820f, 220f, 2f);
            TextMeshProUGUI titleText = Txt(titleGo.transform, "TitleText", "SNAKE", "display", 154, Color.white, TextAlignmentOptions.Center, 42f, 25f, 820f, 220f, 2f);
            Gradient(titleText, Hex("#C8FFEA"), Hex("#2BE08F"));

            Txt(titleGo.transform, "TitleSubtitle", "ARCADE EDITION", "semibold", 26, Cyan, TextAlignmentOptions.Center, 42f, -86f, 760f, 36f, 11f);

            // --- High score card (intro 1)
            GameObject scoreWrap = NewUI("ScoreCard", menu.transform);
            AtCenter(scoreWrap, 0f, 169f, 580f, 118f);
            CanvasGroup scoreGroup = Group(scoreWrap, 1f, false, false);
            Shadow(scoreWrap.transform, 0f, -12f, 660f, 190f, new Color(0f, 0f, 0f, 0.7f), "CardShadow");
            GameObject scoreBg = NewUI("CardBg", scoreWrap.transform);
            Fill(scoreBg);
            Img(scoreBg, "ui_card.png", Color.white, Image.Type.Sliced);

            ImgAt(scoreWrap.transform, "IconCircle", "ui_circle.png", new Color(1f, 0.82f, 0.4f, 0.16f), -222f, 0f, 72f, 72f);
            ImgAt(scoreWrap.transform, "Trophy", "ic_trophy.png", Gold, -222f, 0f, 40f, 42f, Image.Type.Simple, true);

            Txt(scoreWrap.transform, "BestLabel", "HIGH SCORE", "semibold", 22, TextMuted, TextAlignmentOptions.Left, 26f, 24f, 380f, 30f, 6f);
            TextMeshProUGUI menuHighScore = Txt(scoreWrap.transform, "MenuHighScoreValue", "0", "display", 54, Gold, TextAlignmentOptions.Left, 26f, -17f, 380f, 62f, 2f);

            // --- Play button (intro 2)
            RectTransform playWrap;
            Button playButton = PillButton(menu.transform, "PlayButtonWrap", "PlayButton", "ui_pill_primary.png",
                0f, 0f, 520f, 160f, new Color(0f, 0.12f, 0.07f, 0.85f), out playWrap, -12f);
            CanvasGroup playGroup = Group(playWrap.gameObject, 1f, true, true);
            ImgAt(playButton.transform, "Icon", "ic_play.png", Ink, -108f, 2f, 54f, 54f, Image.Type.Simple, true);
            Txt(playButton.transform, "Label", "PLAY", "display", 64, Ink, TextAlignmentOptions.Center, 24f, 2f, 280f, 96f, 2f);

            // --- Secondary row (intro 3)
            GameObject rowGo = NewUI("SecondaryRow", menu.transform);
            AtCenter(rowGo, 0f, -168f, 600f, 112f);
            CanvasGroup rowGroup = Group(rowGo, 1f, true, true);

            RectTransform settingsWrap;
            Button settingsButton = PillButton(rowGo.transform, "SettingsWrap", "SettingsButton", "ui_pill_secondary.png",
                -156f, 0f, 288f, 112f, new Color(0f, 0f, 0f, 0.55f), out settingsWrap, -8f);
            ImgAt(settingsButton.transform, "Icon", "ic_gear.png", Hex("#63E6FF"), -78f, 0f, 44f, 44f, Image.Type.Simple, true);
            Txt(settingsButton.transform, "Label", "SETTINGS", "bold", 29, TextPrimary, TextAlignmentOptions.Center, 24f, 1f, 180f, 46f, 1.5f);

            RectTransform soundWrap;
            Button menuSoundButton = PillButton(rowGo.transform, "MenuSoundWrap", "MenuSoundButton", "ui_pill_secondary.png",
                156f, 0f, 288f, 112f, new Color(0f, 0f, 0f, 0.55f), out soundWrap, -8f);
            Image menuSoundIcon = ImgAt(menuSoundButton.transform, "Icon", "ic_sound_on.png", Mint, -84f, 0f, 44f, 44f, Image.Type.Simple, true);
            TextMeshProUGUI menuSoundLabel = Txt(menuSoundButton.transform, "Label", "SOUND ON", "bold", 27, TextPrimary, TextAlignmentOptions.Center, 22f, 1f, 180f, 46f, 1f);

            // --- Decorative snake trail (intro 4)
            GameObject trailGo = NewUI("SnakeTrail", menu.transform);
            AtCenter(trailGo, 0f, -338f, 900f, 150f);
            CanvasGroup trailGroup = Group(trailGo, 1f, false, false);
            ImgAt(trailGo.transform, "TrailGlow", "ui_glow_radial.png", new Color(0.28f, 1f, 0.7f, 0.11f), 4f, -4f, 780f, 240f);

            List<Object> menuSegList = new List<Object>();
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                float size = Mathf.Lerp(42f, 68f, t);
                Image seg = ImgAt(trailGo.transform, "MenuBody" + i, "ui_snake_body.png", Color.white, -266f + i * 56f, -4f, size, size);
                menuSegList.Add(seg.rectTransform);
            }

            Image menuHead = ImgAt(trailGo.transform, "MenuHead", "ui_snake_head.png", Color.white, 250f, 4f, 116f, 116f);
            menuSegList.Add(menuHead.rectTransform);

            // --- Footer (intro 5)
            TextMeshProUGUI footerText = Txt(menu.transform, "MenuFooterText", "SWIPE OR USE ARROW KEYS TO STEER", "medium", 21, TextDim,
                TextAlignmentOptions.Center, 0f, -448f, 1000f, 32f, 3.5f);
            CanvasGroup footerGroup = Group(footerText.gameObject, 1f, false, false);

            CanvasGroup[] menuIntroGroups = new CanvasGroup[] { titleGroup, scoreGroup, playGroup, rowGroup, trailGroup, footerGroup };
            RectTransform[] menuIntroRects = new RectTransform[]
            {
                (RectTransform)titleGo.transform,
                (RectTransform)scoreWrap.transform,
                playWrap,
                (RectTransform)rowGo.transform,
                (RectTransform)trailGo.transform,
                footerText.rectTransform
            };

            // ==============================================================
            // 3. GAMEPLAY HUD
            // ==============================================================
            GameObject hud = NewUI("GameplayHUD", canvas);
            RectTransform hudRt = (RectTransform)hud.transform;
            hudRt.anchorMin = new Vector2(0.5f, 1f);
            hudRt.anchorMax = new Vector2(0.5f, 1f);
            hudRt.pivot = new Vector2(0.5f, 1f);
            hudRt.anchoredPosition = new Vector2(0f, -140f);
            hudRt.sizeDelta = new Vector2(900f, 100f);
            hudRt.localScale = Vector3.one;
            CanvasGroup hudGroup = Group(hud, 1f, false, false);

            Shadow(hud.transform, -160f, -12f, 410f, 168f, new Color(0f, 0f, 0f, 0.5f), "ScoreShadow");
            Shadow(hud.transform, 180f, -12f, 370f, 168f, new Color(0f, 0f, 0f, 0.5f), "BestShadow");

            GameObject scorePanel = NewUI("ScorePanel", hud.transform);
            AtCenter(scorePanel, -160f, 0f, 340f, 100f);
            Img(scorePanel, "ui_pill_secondary.png", Color.white, Image.Type.Sliced);
            ImgAt(scorePanel.transform, "IconCircle", "ui_circle.png", new Color(0.4f, 1f, 0.78f, 0.16f), -110f, 0f, 66f, 66f);
            GameObject foodIcon = NewUI("FoodIcon", scorePanel.transform);
            AtCenter(foodIcon, -110f, 0f, 44f, 44f);
            Image foodImg = foodIcon.AddComponent<Image>();
            foodImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/food.png");
            foodImg.color = Color.white;
            foodImg.preserveAspect = true;
            foodImg.raycastTarget = false;
            Txt(scorePanel.transform, "ScoreLabel", "SCORE", "semibold", 20, TextMuted, TextAlignmentOptions.Left, 48f, 22f, 200f, 26f, 5f);
            TextMeshProUGUI hudScore = Txt(scorePanel.transform, "HudScoreValue", "0", "display", 48, TextPrimary, TextAlignmentOptions.Left, 0f, -17f, 200f, 60f, 0f);
            hudScore.rectTransform.pivot = new Vector2(0f, 0.5f);
            hudScore.rectTransform.anchoredPosition = new Vector2(-52f, -17f);

            GameObject bestPanel = NewUI("BestPanel", hud.transform);
            AtCenter(bestPanel, 180f, 0f, 300f, 100f);
            Img(bestPanel, "ui_pill_secondary.png", Color.white, Image.Type.Sliced);
            ImgAt(bestPanel.transform, "IconCircle", "ui_circle.png", new Color(1f, 0.82f, 0.4f, 0.16f), -96f, 0f, 62f, 62f);
            ImgAt(bestPanel.transform, "Trophy", "ic_trophy.png", Gold, -96f, 0f, 36f, 38f, Image.Type.Simple, true);
            Txt(bestPanel.transform, "BestLabel", "BEST", "semibold", 20, TextMuted, TextAlignmentOptions.Left, 56f, 22f, 200f, 26f, 5f);
            TextMeshProUGUI hudBest = Txt(bestPanel.transform, "HudBestValue", "0", "display", 44, Gold, TextAlignmentOptions.Left, 0f, -17f, 200f, 56f, 0f);
            hudBest.rectTransform.pivot = new Vector2(0f, 0.5f);
            hudBest.rectTransform.anchoredPosition = new Vector2(-44f, -17f);

            // ==============================================================
            // 4. SETTINGS PANEL
            // ==============================================================
            GameObject settings = NewUI("SettingsPanel", canvas);
            Fill(settings);
            CanvasGroup settingsGroup = Group(settings, 0f, true, true);

            GameObject settingsScrim = NewUI("Scrim", settings.transform);
            Fill(settingsScrim);
            Img(settingsScrim, "ui_card_inset.png", Color.clear, Image.Type.Simple, true).sprite = null;
            Image scrimImg = settingsScrim.GetComponent<Image>();
            scrimImg.color = new Color(0.015f, 0.025f, 0.07f, 0.78f);
            scrimImg.raycastTarget = true;

            GameObject settingsCardGo = NewUI("SettingsCard", settings.transform);
            RectTransform settingsCard = AtCenter(settingsCardGo, 0f, 0f, 760f, 760f);
            Shadow(settingsCardGo.transform, 0f, -18f, 910f, 890f, new Color(0f, 0f, 0f, 0.78f));
            GameObject settingsCardBg = NewUI("CardBg", settingsCardGo.transform);
            Fill(settingsCardBg);
            Img(settingsCardBg, "ui_card.png", Color.white, Image.Type.Sliced);

            TextMeshProUGUI settingsTitle = Txt(settingsCardGo.transform, "Title", "SETTINGS", "display", 52, Color.white, TextAlignmentOptions.Center, 0f, 282f, 620f, 70f, 2f);
            Gradient(settingsTitle, Hex("#F4F8FF"), Hex("#A9BEE6"));
            Txt(settingsCardGo.transform, "Subtitle", "AUDIO & PREFERENCES", "semibold", 19, Cyan, TextAlignmentOptions.Center, 0f, 236f, 520f, 28f, 6f);

            GameObject settingsDivider = NewUI("Divider", settingsCardGo.transform);
            AtCenter(settingsDivider, 0f, 208f, 620f, 2f);
            Image divImg = settingsDivider.AddComponent<Image>();
            divImg.color = new Color(0.65f, 0.78f, 1f, 0.16f);
            divImg.raycastTarget = false;

            // --- Row 1: Sound effects
            GameObject row1 = NewUI("SoundRow", settingsCardGo.transform);
            AtCenter(row1, 0f, 132f, 640f, 112f);
            GameObject row1Bg = NewUI("Bg", row1.transform);
            Fill(row1Bg);
            Img(row1Bg, "ui_card_inset.png", Color.white, Image.Type.Sliced);
            ImgAt(row1.transform, "IconCircle", "ui_circle.png", new Color(0.4f, 1f, 0.78f, 0.16f), -266f, 0f, 68f, 68f);
            Image soundRowIcon = ImgAt(row1.transform, "Icon", "ic_sound_on.png", Mint, -266f, 0f, 38f, 38f, Image.Type.Simple, true);
            Txt(row1.transform, "Title", "SOUND EFFECTS", "bold", 27, TextPrimary, TextAlignmentOptions.Left, -52f, 18f, 320f, 36f, 1f);
            Txt(row1.transform, "Sub", "Clicks, pickups & impacts", "medium", 19, TextMuted, TextAlignmentOptions.Left, -52f, -18f, 320f, 28f, 0.5f);

            GameObject soundToggle = NewUI("SettingsSoundButton", row1.transform);
            AtCenter(soundToggle, 212f, 0f, 176f, 72f);
            Image soundToggleImg = Img(soundToggle, "ui_pill_primary.png", Color.white, Image.Type.Sliced, true);
            Button settingsSoundButton = MakeButton(soundToggle, soundToggleImg);
            Image settingsSoundIcon = ImgAt(settingsSoundButton.transform, "Icon", "ic_sound_on.png", Ink, -36f, 0f, 30f, 32f, Image.Type.Simple, true);
            TextMeshProUGUI settingsSoundValue = Txt(settingsSoundButton.transform, "Value", "ON", "bold", 28, Ink, TextAlignmentOptions.Center, 20f, 1f, 100f, 40f, 1f);

            // --- Row 2: Music
            GameObject row2 = NewUI("MusicRow", settingsCardGo.transform);
            AtCenter(row2, 0f, -6f, 640f, 112f);
            GameObject row2Bg = NewUI("Bg", row2.transform);
            Fill(row2Bg);
            Img(row2Bg, "ui_card_inset.png", Color.white, Image.Type.Sliced);
            ImgAt(row2.transform, "IconCircle", "ui_circle.png", new Color(0.36f, 0.86f, 1f, 0.16f), -266f, 0f, 68f, 68f);
            ImgAt(row2.transform, "Icon", "ic_music.png", Cyan, -266f, 0f, 38f, 38f, Image.Type.Simple, true);
            Txt(row2.transform, "Title", "MUSIC", "bold", 27, TextPrimary, TextAlignmentOptions.Left, -52f, 18f, 320f, 36f, 1f);
            Txt(row2.transform, "Sub", "Looping arcade synth track", "medium", 19, TextMuted, TextAlignmentOptions.Left, -52f, -18f, 320f, 28f, 0.5f);

            GameObject musicToggle = NewUI("SettingsMusicButton", row2.transform);
            AtCenter(musicToggle, 212f, 0f, 176f, 72f);
            Image musicToggleImg = Img(musicToggle, "ui_pill_primary.png", Color.white, Image.Type.Sliced, true);
            Button settingsMusicButton = MakeButton(musicToggle, musicToggleImg);
            Image settingsMusicIcon = ImgAt(settingsMusicButton.transform, "Icon", "ic_music.png", Ink, -36f, 0f, 30f, 32f, Image.Type.Simple, true);
            TextMeshProUGUI settingsMusicValue = Txt(settingsMusicButton.transform, "Value", "ON", "bold", 28, Ink, TextAlignmentOptions.Center, 20f, 1f, 100f, 40f, 1f);

            // --- Row 3: Master volume
            GameObject row3 = NewUI("VolumeRow", settingsCardGo.transform);
            AtCenter(row3, 0f, -156f, 640f, 132f);
            GameObject row3Bg = NewUI("Bg", row3.transform);
            Fill(row3Bg);
            Img(row3Bg, "ui_card_inset.png", Color.white, Image.Type.Sliced);
            ImgAt(row3.transform, "IconCircle", "ui_circle.png", new Color(1f, 0.82f, 0.4f, 0.16f), -266f, 0f, 68f, 68f);
            ImgAt(row3.transform, "Icon", "ic_volume.png", Gold, -266f, 0f, 38f, 38f, Image.Type.Simple, true);
            Txt(row3.transform, "Title", "MASTER VOLUME", "bold", 27, TextPrimary, TextAlignmentOptions.Left, -62f, 22f, 300f, 36f, 1f);
            Txt(row3.transform, "Sub", "Overall game loudness", "medium", 19, TextMuted, TextAlignmentOptions.Left, -62f, -16f, 300f, 28f, 0.5f);
            TextMeshProUGUI masterVolumeValue = Txt(row3.transform, "MasterVolumeValue", "80%", "display", 32, Gold, TextAlignmentOptions.Right, 236f, 28f, 120f, 44f, 0f);
            Slider masterVolumeSlider = MakeSlider(row3.transform, "MasterVolumeSlider", 171f, -26f, 250f, 46f);

            // --- Back button
            RectTransform backWrap;
            Button settingsBackButton = PillButton(settingsCardGo.transform, "BackWrap", "SettingsBackButton", "ui_pill_primary.png",
                0f, -300f, 320f, 84f, new Color(0f, 0.12f, 0.07f, 0.85f), out backWrap, -8f);
            ImgAt(settingsBackButton.transform, "Icon", "ic_back.png", Ink, -84f, 0f, 30f, 32f, Image.Type.Simple, true);
            Txt(settingsBackButton.transform, "Label", "BACK", "bold", 32, Ink, TextAlignmentOptions.Center, 16f, 1f, 180f, 48f, 2f);

            // ==============================================================
            // 5. GAME OVER PANEL
            // ==============================================================
            GameObject gameOver = NewUI("GameOverPanel", canvas);
            Fill(gameOver);
            CanvasGroup gameOverGroup = Group(gameOver, 0f, true, true);

            GameObject gameOverScrim = NewUI("Scrim", gameOver.transform);
            Fill(gameOverScrim);
            Image goScrimImg = gameOverScrim.AddComponent<Image>();
            goScrimImg.color = new Color(0.02f, 0.025f, 0.075f, 0.8f);
            goScrimImg.raycastTarget = true;

            GameObject gameOverCardGo = NewUI("GameOverCard", gameOver.transform);
            RectTransform gameOverCard = AtCenter(gameOverCardGo, 0f, 0f, 760f, 720f);
            Shadow(gameOverCardGo.transform, 0f, -18f, 910f, 850f, new Color(0f, 0f, 0f, 0.8f));
            GameObject gameOverCardBg = NewUI("CardBg", gameOverCardGo.transform);
            Fill(gameOverCardBg);
            Img(gameOverCardBg, "ui_card.png", Color.white, Image.Type.Sliced);

            ImgAt(gameOverCardGo.transform, "CoralGlow", "ui_glow_radial.png", new Color(1f, 0.36f, 0.45f, 0.15f), 0f, 190f, 620f, 360f);

            ImgAt(gameOverCardGo.transform, "IconHalo", "ui_circle.png", new Color(1f, 0.82f, 0.4f, 0.15f), 0f, 282f, 104f, 104f);
            ImgAt(gameOverCardGo.transform, "IconRing", "ui_ring.png", new Color(1f, 0.82f, 0.4f, 0.32f), 0f, 282f, 132f, 132f);
            ImgAt(gameOverCardGo.transform, "Trophy", "ic_trophy.png", Gold, 0f, 282f, 58f, 62f, Image.Type.Simple, true);

            TextMeshProUGUI gameOverShadow = Txt(gameOverCardGo.transform, "TitleShadow", "GAME OVER", "display", 76, new Color(0.09f, 0.02f, 0.05f, 0.85f), TextAlignmentOptions.Center, 0f, 174f, 700f, 110f, 2f);
            TextMeshProUGUI gameOverTitle = Txt(gameOverCardGo.transform, "Title", "GAME OVER", "display", 76, Color.white, TextAlignmentOptions.Center, 0f, 184f, 700f, 110f, 2f);
            Gradient(gameOverTitle, Hex("#FFB6C0"), Hex("#FF4B6D"));
            Txt(gameOverCardGo.transform, "Subtitle", "THE RUN ENDS HERE", "semibold", 21, TextMuted, TextAlignmentOptions.Center, 0f, 124f, 520f, 28f, 8f);

            GameObject goScoreBg = NewUI("ScoreInset", gameOverCardGo.transform);
            AtCenter(goScoreBg, 0f, 24f, 580f, 150f);
            Img(goScoreBg, "ui_card_inset.png", Color.white, Image.Type.Sliced);
            Txt(goScoreBg.transform, "FinalLabel", "FINAL SCORE", "semibold", 21, TextMuted, TextAlignmentOptions.Center, -142f, 36f, 260f, 28f, 5f);
            TextMeshProUGUI gameOverFinal = Txt(goScoreBg.transform, "GameOverFinalScore", "0", "display", 62, TextPrimary, TextAlignmentOptions.Center, -142f, -22f, 260f, 74f, 0f);
            GameObject goDivider = NewUI("Divider", goScoreBg.transform);
            AtCenter(goDivider, 0f, 0f, 2f, 96f);
            Image goDivImg = goDivider.AddComponent<Image>();
            goDivImg.color = new Color(0.65f, 0.78f, 1f, 0.18f);
            goDivImg.raycastTarget = false;
            Txt(goScoreBg.transform, "BestLabel", "BEST SCORE", "semibold", 21, TextMuted, TextAlignmentOptions.Center, 142f, 36f, 260f, 28f, 5f);
            TextMeshProUGUI gameOverBest = Txt(goScoreBg.transform, "GameOverBestScore", "0", "display", 62, Gold, TextAlignmentOptions.Center, 142f, -22f, 260f, 74f, 0f);

            GameObject badge = NewUI("NewRecordBadge", gameOverCardGo.transform);
            RectTransform badgeRt = AtCenter(badge, 0f, -86f, 360f, 56f);
            ImgAt(badge.transform, "Glow", "ui_glow_radial.png", new Color(1f, 0.82f, 0.4f, 0.30f), 0f, 0f, 430f, 140f);
            GameObject badgeBg = NewUI("Bg", badge.transform);
            Fill(badgeBg);
            Img(badgeBg, "ui_pill_gold.png", Color.white, Image.Type.Sliced);
            Txt(badge.transform, "Label", "NEW HIGH SCORE!", "bold", 25, Hex("#3A2300"), TextAlignmentOptions.Center, 0f, 1f, 320f, 40f, 2f);

            RectTransform playAgainWrap;
            Button playAgainButton = PillButton(gameOverCardGo.transform, "PlayAgainWrap", "PlayAgainButton", "ui_pill_primary.png",
                0f, -180f, 480f, 100f, new Color(0f, 0.12f, 0.07f, 0.85f), out playAgainWrap, -10f);
            ImgAt(playAgainButton.transform, "Icon", "ic_restart.png", Ink, -124f, 0f, 42f, 42f, Image.Type.Simple, true);
            Txt(playAgainButton.transform, "Label", "PLAY AGAIN", "bold", 40, Ink, TextAlignmentOptions.Center, 24f, 1f, 340f, 56f, 2f);

            RectTransform gameOverMenuWrap;
            Button gameOverMenuButton = PillButton(gameOverCardGo.transform, "GameOverMenuWrap", "GameOverMenuButton", "ui_pill_secondary.png",
                0f, -280f, 480f, 82f, new Color(0f, 0f, 0f, 0.6f), out gameOverMenuWrap, -8f);
            ImgAt(gameOverMenuButton.transform, "Icon", "ic_home.png", Hex("#63E6FF"), -108f, 0f, 36f, 36f, Image.Type.Simple, true);
            Txt(gameOverMenuButton.transform, "Label", "MAIN MENU", "bold", 32, TextPrimary, TextAlignmentOptions.Center, 24f, 1f, 320f, 48f, 2f);

            // ==============================================================
            // 6. SPLASH SCREEN
            // ==============================================================
            GameObject splash = NewUI("SplashScreen", canvas);
            Fill(splash);
            CanvasGroup splashGroup = Group(splash, 1f, false, true);

            GameObject splashBackdrop = NewUI("SplashBackdrop", splash.transform);
            Fill(splashBackdrop);
            AddBackdropLayers(splashBackdrop.transform, 1.08f, 1.1f);
            Transform splashRingsRoot = splashBackdrop.transform.Find("Rings");
            RectTransform[] splashRings = CollectRingChildren(splashRingsRoot);

            GameObject splashContent = NewUI("SplashContent", splash.transform);
            Fill(splashContent);

            GameObject splashGlowGo = NewUI("SplashGlow", splashContent.transform);
            AtCenter(splashGlowGo, 0f, 128f, 880f, 540f);
            Image splashGlow = Img(splashGlowGo, "ui_glow_radial.png", new Color(0.37f, 1f, 0.75f, 0.62f));

            GameObject splashLogoGo = NewUI("SplashLogo", splashContent.transform);
            AtCenter(splashLogoGo, 0f, 128f, 1100f, 240f);
            CanvasGroup splashLogoGroup = Group(splashLogoGo, 1f, false, false);

            Image splashMascot = ImgAt(splashLogoGo.transform, "Mascot", "ui_snake_head.png", Color.white, -332f, 0f, 190f, 190f);
            splashMascot.transform.localRotation = Quaternion.Euler(0f, 0f, 7f);
            Txt(splashLogoGo.transform, "LogoShadow", "SNAKE", "display", 160, new Color(0.01f, 0.06f, 0.11f, 0.9f), TextAlignmentOptions.Center, 48f, 16f, 820f, 230f, 2f);
            TextMeshProUGUI splashLogoText = Txt(splashLogoGo.transform, "LogoText", "SNAKE", "display", 160, Color.white, TextAlignmentOptions.Center, 48f, 26f, 820f, 230f, 2f);
            Gradient(splashLogoText, Hex("#C8FFEA"), Hex("#2BE08F"));

            GameObject splashTaglineGo = NewUI("SplashTagline", splashContent.transform);
            AtCenter(splashTaglineGo, 0f, -12f, 900f, 60f);
            CanvasGroup splashTaglineGroup = Group(splashTaglineGo, 1f, false, false);
            Txt(splashTaglineGo.transform, "Text", "CLASSIC SNAKE \u2022 MODERN BITE", "semibold", 27, Hex("#8FD9FF"), TextAlignmentOptions.Center, 0f, 0f, 900f, 50f, 9f);

            GameObject splashLoadingGo = NewUI("SplashLoading", splashContent.transform);
            AtCenter(splashLoadingGo, 0f, -190f, 480f, 88f);
            CanvasGroup splashLoadingGroup = Group(splashLoadingGo, 1f, false, false);
            TextMeshProUGUI splashLoadingLabel = Txt(splashLoadingGo.transform, "LoadingLabel", "LOADING", "semibold", 21, TextMuted, TextAlignmentOptions.Center, 0f, 24f, 480f, 30f, 10f);

            GameObject splashTrack = NewUI("LoadingTrack", splashLoadingGo.transform);
            AtCenter(splashTrack, 0f, -10f, 480f, 24f);
            Img(splashTrack, "ui_bar_track.png", Color.white, Image.Type.Sliced);

            GameObject splashFillGo = NewUI("LoadingFill", splashTrack.transform);
            RectTransform splashFillRt = (RectTransform)splashFillGo.transform;
            splashFillRt.anchorMin = new Vector2(0f, 0.5f);
            splashFillRt.anchorMax = new Vector2(0f, 0.5f);
            splashFillRt.pivot = new Vector2(0f, 0.5f);
            splashFillRt.anchoredPosition = Vector2.zero;
            splashFillRt.sizeDelta = new Vector2(120f, 16f);
            Img(splashFillGo, "ui_bar_fill.png", Color.white, Image.Type.Sliced);

            GameObject splashSnakeGo = NewUI("SplashSnake", splashContent.transform);
            AtCenter(splashSnakeGo, 0f, -356f, 900f, 150f);
            ImgAt(splashSnakeGo.transform, "TrailGlow", "ui_glow_radial.png", new Color(0.28f, 1f, 0.7f, 0.13f), 0f, -4f, 820f, 250f);
            List<Object> splashSegList = new List<Object>();
            for (int i = 0; i < 10; i++)
            {
                float t = i / 9f;
                float size = Mathf.Lerp(40f, 70f, t);
                Image seg = ImgAt(splashSnakeGo.transform, "SplashBody" + i, "ui_snake_body.png", Color.white, -302f + i * 57f, -6f, size, size);
                splashSegList.Add(seg.rectTransform);
            }

            Image splashHead = ImgAt(splashSnakeGo.transform, "SplashHead", "ui_snake_head.png", Color.white, 282f, 4f, 124f, 124f);
            splashSegList.Add(splashHead.rectTransform);

            // ==============================================================
            // 7. SCREEN FLASH (top-most)
            // ==============================================================
            GameObject flashGo = NewUI("ScreenFlash", canvas);
            Fill(flashGo);
            Image flashImg = flashGo.AddComponent<Image>();
            flashImg.color = Color.clear;
            flashImg.raycastTarget = false;
            ScreenFlash screenFlash = flashGo.AddComponent<ScreenFlash>();

            // ==============================================================
            // 8. WIRE UIManager ON CANVAS
            // ==============================================================
            UIManager ui = canvasGo.AddComponent<UIManager>();
            SerializedObject uiSo = new SerializedObject(ui);
            SetRef(uiSo, "gameManager", gm);
            SetRef(uiSo, "audioManager", am);

            SetRef(uiSo, "splashRoot", splash);
            SetRef(uiSo, "splashGroup", splashGroup);
            SetRef(uiSo, "splashContent", splashContent.GetComponent<RectTransform>());
            SetRef(uiSo, "splashLogoGroup", splashLogoGroup);
            SetRef(uiSo, "splashLogo", splashLogoGo.GetComponent<RectTransform>());
            SetRef(uiSo, "splashTaglineGroup", splashTaglineGroup);
            SetRef(uiSo, "splashTagline", splashTaglineGo.GetComponent<RectTransform>());
            SetRef(uiSo, "splashLoadingGroup", splashLoadingGroup);
            SetRef(uiSo, "splashLoadingBlock", splashLoadingGo.GetComponent<RectTransform>());
            SetRef(uiSo, "splashLoadingFill", splashFillRt);
            SetRef(uiSo, "splashLoadingLabel", splashLoadingLabel);
            SetRefs(uiSo, "splashRings", splashRings);
            SetRef(uiSo, "splashGlow", splashGlow);
            SetRefs(uiSo, "splashSnakeSegments", splashSegList.ToArray());

            SetRef(uiSo, "menuBackdropGroup", menuBackdropGroup);
            SetRef(uiSo, "menuContentGroup", menuContentGroup);
            SetRefs(uiSo, "menuRings", menuRings);
            SetRefs(uiSo, "menuSnakeSegments", menuSegList.ToArray());
            SetRefs(uiSo, "menuIntroGroups", System.Array.ConvertAll(menuIntroGroups, g => (Object)g));
            SetRefs(uiSo, "menuIntroRects", System.Array.ConvertAll(menuIntroRects, r => (Object)r));
            SetRef(uiSo, "menuHighScoreValue", menuHighScore);
            SetRef(uiSo, "playButton", playButton);
            SetRef(uiSo, "settingsButton", settingsButton);
            SetRef(uiSo, "menuSoundButton", menuSoundButton);
            SetRef(uiSo, "menuSoundIcon", menuSoundIcon);
            SetRef(uiSo, "menuSoundLabel", menuSoundLabel);
            SetRef(uiSo, "menuFooterText", footerText);
            SetRef(uiSo, "soundOnIcon", Art("ic_sound_on.png"));
            SetRef(uiSo, "soundOffIcon", Art("ic_sound_off.png"));

            SetRef(uiSo, "hudRoot", hudRt);
            SetRef(uiSo, "hudGroup", hudGroup);
            SetRef(uiSo, "hudScoreValue", hudScore);
            SetRef(uiSo, "hudBestValue", hudBest);

            SetRef(uiSo, "settingsRoot", settings);
            SetRef(uiSo, "settingsGroup", settingsGroup);
            SetRef(uiSo, "settingsCard", settingsCard);
            SetRef(uiSo, "settingsSoundButton", settingsSoundButton);
            SetRef(uiSo, "settingsSoundButtonImage", soundToggleImg);
            SetRef(uiSo, "settingsSoundValue", settingsSoundValue);
            SetRef(uiSo, "settingsSoundIcon", settingsSoundIcon);
            SetRef(uiSo, "settingsMusicButton", settingsMusicButton);
            SetRef(uiSo, "settingsMusicButtonImage", musicToggleImg);
            SetRef(uiSo, "settingsMusicValue", settingsMusicValue);
            SetRef(uiSo, "settingsMusicIcon", settingsMusicIcon);
            SetRef(uiSo, "masterVolumeSlider", masterVolumeSlider);
            SetRef(uiSo, "masterVolumeValue", masterVolumeValue);
            SetRef(uiSo, "settingsBackButton", settingsBackButton);
            SetRef(uiSo, "pillPrimarySprite", Art("ui_pill_primary.png"));
            SetRef(uiSo, "pillSecondarySprite", Art("ui_pill_secondary.png"));

            SetRef(uiSo, "gameOverRoot", gameOver);
            SetRef(uiSo, "gameOverGroup", gameOverGroup);
            SetRef(uiSo, "gameOverCard", gameOverCard);
            SetRef(uiSo, "gameOverFinalScore", gameOverFinal);
            SetRef(uiSo, "gameOverBestScore", gameOverBest);
            SetRef(uiSo, "newRecordBadge", badge);
            SetRef(uiSo, "newRecordBadgeRect", badgeRt);
            SetRef(uiSo, "playAgainButton", playAgainButton);
            SetRef(uiSo, "gameOverMenuButton", gameOverMenuButton);
            uiSo.ApplyModifiedPropertiesWithoutUndo();

            // ==============================================================
            // 9. WIRE GameManager
            // ==============================================================
            SerializedObject gmSo = new SerializedObject(gm);
            SetRef(gmSo, "uiManager", ui);
            SetRef(gmSo, "screenFlash", screenFlash);
            SetFloat(gmSo, "hudBoardGap", 24f);
            SetFloat(gmSo, "hudSafeAreaPadding", 8f);
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            // ==============================================================
            // 10. MUSIC SOURCE + AudioManager
            // ==============================================================
            GameObject musicGo = new GameObject("MusicAudio");
            musicGo.transform.SetParent(am.transform, false);
            AudioSource musicSource = musicGo.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;
            musicSource.volume = 0.38f;
            musicSource.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/arcade_music_loop.wav");

            SerializedObject amSo = new SerializedObject(am);
            SetRef(amSo, "musicSource", musicSource);
            SetRef(amSo, "musicClip", musicSource.clip);
            SetFloat(amSo, "musicVolume", 0.38f);
            amSo.ApplyModifiedPropertiesWithoutUndo();

            // ==============================================================
            // 11. INITIAL VISIBILITY
            // ==============================================================
            splash.SetActive(false);
            hud.SetActive(false);
            settings.SetActive(false);
            gameOver.SetActive(false);
            badge.SetActive(false);
            settingsGroup.alpha = 0f;
            gameOverGroup.alpha = 0f;

            EditorSceneManager.MarkSceneDirty(canvasGo.scene);
            EditorSceneManager.SaveScene(canvasGo.scene);
            AssetDatabase.SaveAssets();
            return "UI built and scene saved. Canvas children: " + canvasGo.transform.childCount;
        }
    }
}
