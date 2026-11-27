using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace Wickfall.Gameplay
{
    /// <summary>
    /// HUD + Pause / Game Over / Victory screens. The whole canvas is built in code at startup,
    /// so there are no references to wire. Sprites/font are optional (assigned by the builder).
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        public Font font;
        public Sprite panelSprite, buttonNormal, buttonHighlighted, buttonPressed;

        Sprite white;
        Image waxFill;
        Text waxText, progressText, bottomText, gameOverStats, victoryStats;
        Image damageFlash;
        GameObject pausePanel, gameOverPanel, victoryPanel;
        Button pauseFirst, gameOverFirst, victoryFirst, retryButton;

        PlayerWax wax;
        GameManager gm;
        GameState shownState = (GameState)(-1);
        float hintTimer = 10f;

        static readonly Color Gold = new Color(1f, 0.85f, 0.55f);

        void Awake()
        {
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), new Vector2(0.5f, 0.5f));
            EnsureEventSystem();
            BuildCanvas();
        }

        void Start()
        {
            wax = FindFirstObjectByType<PlayerWax>();
            if (wax != null) wax.Damaged += OnDamaged;
        }

        void OnDestroy() { if (wax != null) wax.Damaged -= OnDamaged; }

        void OnDamaged() { if (damageFlash != null) damageFlash.color = new Color(0.8f, 0.05f, 0.05f, 0.35f); }

        // ------------------------------------------------------------------ per frame
        void Update()
        {
            gm = GameManager.Instance;
            if (gm == null) return;

            if (wax != null)
            {
                float f = Mathf.Clamp01(wax.Fraction);
                waxFill.fillAmount = f;
                waxFill.color = Color.Lerp(new Color(0.85f, 0.15f, 0.1f), new Color(1f, 0.65f, 0.15f), Mathf.Clamp01(f * 2f));
                waxText.text = "WAX  " + Mathf.CeilToInt(wax.Wax) + " / " + Mathf.RoundToInt(wax.maxWax);
                waxText.color = (f < 0.2f && Mathf.Sin(Time.unscaledTime * 8f) > 0f) ? new Color(1f, 0.4f, 0.3f) : Gold;
            }

            progressText.text = "Braziers  " + gm.BraziersLit + " / " + gm.BraziersTotal +
                                "\nThralls slain  " + gm.EnemiesDefeated + " / " + gm.EnemiesTotal;

            hintTimer -= Time.unscaledDeltaTime;
            bottomText.text = hintTimer > 0f
                ? "WASD / Arrows: move     Shift: sprint     Space / J / Click: attack     Esc: pause"
                : "Reach the final brazier in the east chamber";

            if (damageFlash.color.a > 0f)
            {
                Color c = damageFlash.color;
                c.a = Mathf.Max(0f, c.a - Time.unscaledDeltaTime * 0.8f);
                damageFlash.color = c;
            }

            if (gm.State != shownState) ShowState(gm.State);
        }

        void ShowState(GameState s)
        {
            shownState = s;
            pausePanel.SetActive(s == GameState.Paused);
            gameOverPanel.SetActive(s == GameState.GameOver);
            victoryPanel.SetActive(s == GameState.Victory);

            if (s == GameState.GameOver)
            {
                retryButton.gameObject.SetActive(gm.HasCheckpoint);
                gameOverStats.text = "Thralls slain: " + gm.EnemiesDefeated + " / " + gm.EnemiesTotal;
                Select(gm.HasCheckpoint ? retryButton : gameOverFirst);
            }
            else if (s == GameState.Paused) Select(pauseFirst);
            else if (s == GameState.Victory)
            {
                victoryStats.text = "Thralls slain: " + gm.EnemiesDefeated + " / " + gm.EnemiesTotal +
                                    "\nWax left: " + (wax != null ? Mathf.CeilToInt(wax.Wax) : 0);
                Select(victoryFirst);
            }
        }

        static void Select(Button b)
        {
            if (EventSystem.current != null && b != null) EventSystem.current.SetSelectedGameObject(b.gameObject);
        }

        // ------------------------------------------------------------------ construction
        static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        void BuildCanvas()
        {
            var canvasGO = new GameObject("GameCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGO.transform.SetParent(transform, false);
            canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            Transform root = canvasGO.transform;

            // damage flash (full screen, ignores clicks)
            damageFlash = NewImage("DamageFlash", root, white, new Color(0.8f, 0.05f, 0.05f, 0f));
            Stretch(damageFlash.rectTransform);
            damageFlash.raycastTarget = false;

            // wax bar (top-left)
            Image bg = NewImage("WaxBar", root, white, new Color(0f, 0f, 0f, 0.65f));
            Place(bg.rectTransform, new Vector2(0f, 1f), new Vector2(36f, -36f), new Vector2(460f, 40f));
            bg.raycastTarget = false;
            Image border = NewImage("Border", bg.transform, white, new Color(0.55f, 0.4f, 0.25f, 1f));
            Stretch(border.rectTransform); border.raycastTarget = false;
            Image inner = NewImage("Inner", bg.transform, white, new Color(0.08f, 0.06f, 0.07f, 1f));
            Stretch(inner.rectTransform, 3f); inner.raycastTarget = false;
            waxFill = NewImage("Fill", inner.transform, white, new Color(1f, 0.65f, 0.15f));
            Stretch(waxFill.rectTransform, 2f);
            waxFill.type = Image.Type.Filled;
            waxFill.fillMethod = Image.FillMethod.Horizontal;
            waxFill.fillOrigin = 0;
            waxFill.raycastTarget = false;
            waxText = NewText("WaxText", bg.transform, "WAX", 24, TextAnchor.MiddleCenter, Gold);
            Stretch(waxText.rectTransform);

            // progress (top-right)
            progressText = NewText("Progress", root, "", 28, TextAnchor.UpperRight, Gold);
            Place(progressText.rectTransform, new Vector2(1f, 1f), new Vector2(-36f, -30f), new Vector2(520f, 100f));

            // bottom hint / objective
            bottomText = NewText("Hint", root, "", 26, TextAnchor.LowerCenter, new Color(1f, 0.9f, 0.7f, 0.9f));
            Place(bottomText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(1500f, 60f));

            // panels
            pausePanel = BuildPanel(root, "PauseMenu", "PAUSED", out Text pauseSub, out Transform pauseBox);
            pauseSub.text = "";
            pauseFirst = AddButton(pauseBox, "Resume", 70f, () => { if (gm != null) gm.Resume(); });
            AddButton(pauseBox, "Restart", -10f, () => { if (gm != null) gm.Restart(); });
            AddButton(pauseBox, "Main Menu", -90f, () => { if (gm != null) gm.ToMainMenu(); });

            gameOverPanel = BuildPanel(root, "GameOver", "YOUR FLAME HAS DIED", out gameOverStats, out Transform goBox);
            retryButton = AddButton(goBox, "Retry from Brazier", 70f, () => { if (gm != null) gm.RetryFromCheckpoint(); });
            gameOverFirst = AddButton(goBox, "Restart", -10f, () => { if (gm != null) gm.Restart(); });
            AddButton(goBox, "Main Menu", -90f, () => { if (gm != null) gm.ToMainMenu(); });

            victoryPanel = BuildPanel(root, "Victory", "THE BRAZIER IS LIT", out victoryStats, out Transform vicBox);
            victoryFirst = AddButton(vicBox, "Play Again", 70f, () => { if (gm != null) gm.Restart(); });
            AddButton(vicBox, "Main Menu", -10f, () => { if (gm != null) gm.ToMainMenu(); });

            pausePanel.SetActive(false);
            gameOverPanel.SetActive(false);
            victoryPanel.SetActive(false);
        }

        GameObject BuildPanel(Transform parent, string name, string title, out Text subText, out Transform boxT)
        {
            Image dim = NewImage(name, parent, white, new Color(0f, 0f, 0f, 0.7f));
            Stretch(dim.rectTransform);

            Image box = NewImage("Box", dim.transform, panelSprite != null ? panelSprite : white,
                                 panelSprite != null ? Color.white : new Color(0.1f, 0.08f, 0.09f, 0.95f));
            if (panelSprite != null) box.type = Image.Type.Sliced;
            Place(box.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 560f));

            Text t = NewText("Title", box.transform, title, 48, TextAnchor.MiddleCenter, Gold);
            Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(680f, 80f));

            subText = NewText("Sub", box.transform, "", 28, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.75f));
            Place(subText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(680f, 90f));

            boxT = box.transform;     // buttons are children of the box, positioned relative to its center
            return dim.gameObject;
        }

        Button AddButton(Transform parent, string label, float y, Action onClick)
        {
            Image img = NewImage(label, parent, buttonNormal != null ? buttonNormal : white,
                                 buttonNormal != null ? Color.white : new Color(0.2f, 0.15f, 0.12f, 1f));
            if (buttonNormal != null) img.type = Image.Type.Sliced;
            Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, y - 70f), new Vector2(440f, 64f));

            Button b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            if (buttonNormal != null && buttonHighlighted != null)
            {
                b.transition = Selectable.Transition.SpriteSwap;
                var ss = new SpriteState();
                ss.highlightedSprite = buttonHighlighted;
                ss.selectedSprite = buttonHighlighted;
                ss.pressedSprite = buttonPressed != null ? buttonPressed : buttonHighlighted;
                b.spriteState = ss;
            }
            else
            {
                b.transition = Selectable.Transition.ColorTint;
                var cb = b.colors;
                cb.highlightedColor = new Color(1f, 0.75f, 0.4f);
                cb.selectedColor = new Color(1f, 0.75f, 0.4f);
                cb.pressedColor = new Color(0.8f, 0.5f, 0.2f);
                b.colors = cb;
            }
            b.onClick.AddListener(() => onClick());

            Text t = NewText("Label", img.transform, label, 30, TextAnchor.MiddleCenter, Color.white);
            Stretch(t.rectTransform);
            t.raycastTarget = false;
            return b;
        }

        // ------------------------------------------------------------------ small helpers
        Image NewImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            return img;
        }

        Text NewText(string name, Transform parent, string content, int size, TextAnchor anchor, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.text = content;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        static void Stretch(RectTransform rt, float margin = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(margin, margin);
            rt.offsetMax = new Vector2(-margin, -margin);
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
