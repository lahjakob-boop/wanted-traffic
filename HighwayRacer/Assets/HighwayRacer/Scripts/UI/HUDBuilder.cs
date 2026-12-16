using UnityEngine;
using UnityEngine.UI;

namespace HighwayRacer
{
    /// <summary>
    /// Builds the whole HUD, settings menu and game over screen from code and wires them into UIManager.
    /// Used by the editor builder (so the UI exists in the scene and can be tweaked by hand afterwards).
    /// Reference resolution 1920x1080, scales with screen size.
    /// </summary>
    public static class HUDBuilder
    {
        private static Font font;

        public static readonly Color Gold = new Color(1f, 0.74f, 0.25f);
        public static readonly Color NitroBlue = new Color(0.15f, 0.65f, 1f);
        public static readonly Color HealthRed = new Color(1f, 0.25f, 0.3f);
        public static readonly Color SpeedWhite = new Color(1f, 0.9f, 0.75f);
        public static readonly Color OvertakeColor = new Color(0.75f, 1f, 0.2f);
        public static readonly Color StuntColor = new Color(1f, 0.35f, 0.75f);
        public static readonly Color SpeedColor = new Color(0.3f, 0.85f, 1f);
        public static readonly Color PanelColor = new Color(0.07f, 0.07f, 0.1f, 0.92f);

        public static Font LoadFont()
        {
            Font f = null;
#if UNITY_2022_2_OR_NEWER
            f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
            f = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
            return f;
        }

        public static void Build(UIManager ui, Transform canvasRoot, Font f)
        {
            font = f != null ? f : LoadFont();
            var root = canvasRoot;

            // ---------- full screen overlays (behind everything) ----------
            var nitroOverlay = Img("NitroOverlay", root, new Color(0.2f, 0.5f, 1f, 0f));
            Stretch(nitroOverlay.rectTransform);
            nitroOverlay.raycastTarget = false;
            ui.nitroOverlay = nitroOverlay;
            var flash = Img("DamageFlash", root, new Color(1f, 0.05f, 0.05f, 0f));
            Stretch(flash.rectTransform);
            flash.raycastTarget = false;
            ui.damageFlash = flash;

            // ---------- top left: money ----------
            var money = Node("Money", root, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -28), new Vector2(420, 70));
            ui.moneyPulse = money;
            var coin = Shape("CoinIcon", money, UIShape.ShapeType.Circle, Gold, new Vector2(0, 0.5f), new Vector2(26, 0), new Vector2(48, 48));
            Label("$", coin.rectTransform, 34, new Color(0.18f, 0.12f, 0.02f), TextAnchor.MiddleCenter, FontStyle.Bold, Vector2.zero, new Vector2(48, 48));
            ui.moneyText = Label("0", money, 46, Gold, TextAnchor.MiddleLeft, FontStyle.Italic, new Vector2(240, 0), new Vector2(360, 70), new Vector2(0, 0.5f));

            // ---------- top right: settings ----------
            var settings = Node("SettingsButton", root, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -28), new Vector2(84, 84));
            var bg = settings.gameObject.AddComponent<Image>();
            bg.color = new Color(0.22f, 0.22f, 0.25f, 0.85f);
            ui.settingsButton = settings.gameObject.AddComponent<Button>();
            ui.settingsButton.targetGraphic = bg;
            var gear = Shape("Gear", settings, UIShape.ShapeType.Gear, Gold, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(54, 54));
            gear.raycastTarget = false;
            Label("[Tab]", settings, 30, Gold, TextAnchor.UpperCenter, FontStyle.Normal, new Vector2(0, -70), new Vector2(140, 40));

            // ---------- everything below is only visible while driving ----------
            var gameplay = Node("Gameplay", canvasRoot, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            ui.gameplayGroup = gameplay.gameObject.AddComponent<CanvasGroup>();
            root = gameplay;

            // ---------- left middle: stats ----------
            var stats = Node("Stats", root, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, 90), new Vector2(380, 230));
            ui.distanceText = StatRow(stats, "Distance", UIShape.ShapeType.Road, 0, out _);
            ui.overtakenText = StatRow(stats, "Overtaken Cars", UIShape.ShapeType.Car, 1, out _);
            ui.scoreText = StatRow(stats, "Score", UIShape.ShapeType.Star, 2, out _);

            // ---------- bottom: gauges around the car ----------
            // Arc centre sits at the bottom centre of the screen (behind the car); the arcs bow around it.
            var gauges = Node("Gauges", root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 330), new Vector2(10, 10));
            const float a0L = 214f, a1L = 158f; // left side: bottom → top
            const float a0R = -34f, a1R = 22f;  // right side: bottom → top

            // speedometer (outer), nitro, health (inner)
            Arc("SpeedTrack", gauges, 440f, 8f, a0L, a1L, 1f, new Color(1f, 1f, 1f, 0.12f), false);
            ui.speedFill = Arc("SpeedFill", gauges, 440f, 8f, a0L, a1L, 0.3f, SpeedWhite, true);
            ui.nitroTrack = Arc("NitroTrack", gauges, 400f, 22f, a0L, a1L, 1f, new Color(NitroBlue.r, NitroBlue.g, NitroBlue.b, 0.18f), true);
            ui.nitroFill = Arc("NitroFill", gauges, 400f, 22f, a0L, a1L, 1f, NitroBlue, true);
            ui.healthTrack = Arc("HealthTrack", gauges, 360f, 22f, a0L, a1L, 1f, new Color(HealthRed.r, HealthRed.g, HealthRed.b, 0.18f), true);
            ui.healthFill = Arc("HealthFill", gauges, 360f, 22f, a0L, a1L, 1f, HealthRed, true);
            ui.speedGaugeMaxKmh = 340f;
            ui.gaugeStartAngle = a0L;
            ui.gaugeEndAngle = a1L;

            // speed scale labels along the outer arc
            for (int kmh = 40; kmh <= 320; kmh += 40)
            {
                float t = kmh / 340f;
                Vector2 p = ArcPoint(440f + 38f, Mathf.Lerp(a0L, a1L, t));
                Label(kmh.ToString(), gauges, 22, new Color(1f, 1f, 1f, 0.45f), TextAnchor.MiddleCenter, FontStyle.Italic, p, new Vector2(70, 30));
                Vector2 tick = ArcPoint(440f + 14f, Mathf.Lerp(a0L, a1L, t));
                var tk = Img("Tick", gauges, new Color(1f, 1f, 1f, 0.35f));
                tk.rectTransform.anchoredPosition = tick;
                tk.rectTransform.sizeDelta = new Vector2(12, 3);
                tk.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(a0L, a1L, t));
                tk.raycastTarget = false;
            }
            Vector2 speedPos = ArcPoint(440f, a0L) + new Vector2(-10, -38);
            ui.speedText = Label("0", gauges, 52, SpeedWhite, TextAnchor.MiddleRight, FontStyle.BoldAndItalic, speedPos + new Vector2(-60, 0), new Vector2(160, 60));
            Label("km/h", gauges, 22, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleLeft, FontStyle.Italic, speedPos + new Vector2(60, -8), new Vector2(80, 30));

            // icons + values at the top end of nitro / health arcs
            Vector2 nTop = ArcPoint(400f, a1L);
            Vector2 hTop = ArcPoint(360f, a1L);
            ui.nitroIcon = Shape("NitroIcon", gauges, UIShape.ShapeType.Bottle, NitroBlue, new Vector2(0.5f, 0.5f), nTop + new Vector2(0, 34), new Vector2(26, 34));
            ui.healthIcon = Shape("HealthIcon", gauges, UIShape.ShapeType.Heart, HealthRed, new Vector2(0.5f, 0.5f), hTop + new Vector2(0, 34), new Vector2(32, 30));
            ui.nitroText = Label("100", gauges, 22, NitroBlue, TextAnchor.MiddleCenter, FontStyle.Italic, nTop + new Vector2(0, 66), new Vector2(70, 28));
            ui.healthText = Label("100", gauges, 22, HealthRed, TextAnchor.MiddleCenter, FontStyle.Italic, hTop + new Vector2(0, 66), new Vector2(70, 28));

            // multipliers (right side, inner → outer: overtakes, stunts, speed)
            ui.overtakesWidget = MultWidget(gauges, "OVERTAKES", 360f, a0R, a1R, OvertakeColor);
            ui.stuntsWidget = MultWidget(gauges, "STUNTS", 400f, a0R, a1R, StuntColor);
            ui.speedWidget = MultWidget(gauges, "SPEED", 440f, a0R, a1R, SpeedColor);

            // spin charge hint above the car
            ui.spinChargeText = Label("", root, 30, StuntColor, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic, new Vector2(0, 430), new Vector2(400, 40), new Vector2(0.5f, 0f));

            // ---------- wanted stars (bottom centre) ----------
            var wanted = Node("Wanted", root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(360, 60));
            ui.wantedGroup = wanted.gameObject.AddComponent<CanvasGroup>();
            ui.wantedGroup.blocksRaycasts = false;
            ui.wantedStars = new UIShape[5];
            for (int i = 0; i < 5; i++)
            {
                var s = Shape("Star" + (i + 1), wanted, UIShape.ShapeType.Star, new Color(1, 1, 1, 0.12f), new Vector2(0.5f, 0.5f), new Vector2((i - 2) * 60f, 0), new Vector2(48, 48));
                ui.wantedStars[i] = s;
            }

            // ---------- notifications ----------
            ui.toastText = Label("", root, 104, OvertakeColor, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic, new Vector2(330, 170), new Vector2(1100, 140), new Vector2(0.5f, 0.5f));
            var toastOutline = ui.toastText.gameObject.AddComponent<Outline>();
            toastOutline.effectColor = new Color(0, 0, 0, 0.45f);
            toastOutline.effectDistance = new Vector2(3, -3);
            ui.toastSubText = Label("", root, 30, Color.white, TextAnchor.MiddleCenter, FontStyle.Italic, new Vector2(330, 90), new Vector2(900, 44), new Vector2(0.5f, 0.5f));
            ui.popupText = Label("", root, 40, OvertakeColor, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic, new Vector2(0, -40), new Vector2(700, 56), new Vector2(0.5f, 0.5f));
            ui.popupText.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.5f);

            var hint = Node("ControlsHint", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(1300, 40));
            ui.hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
            ui.hintGroup.blocksRaycasts = false;
            Label("W accelerate   S brake   A/D steer   SHIFT nitro   SPACE drift   keep holding SPACE + A/D in a drift = 360°   TAB settings",
                hint, 24, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleCenter, FontStyle.Normal, Vector2.zero, new Vector2(1300, 40));

            BuildSettings(ui, canvasRoot);
            BuildGameOver(ui, canvasRoot);
        }

        // ---------------- garage / start menu ----------------

        public static void BuildGarage(GarageMenu g, Transform canvasRoot, Font f)
        {
            font = f != null ? f : LoadFont();
            var rootRt = Node("GarageMenu", canvasRoot, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            g.root = rootRt.gameObject;
            // make sure the garage sits below settings/game over but above the HUD
            rootRt.SetSiblingIndex(Mathf.Max(0, canvasRoot.childCount - 3));

            // title (top centre)
            Label("HIGHWAY RACER", rootRt, 64, Gold, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic, new Vector2(-260, -70), new Vector2(900, 90), new Vector2(0.5f, 1f));
            Label("GARAGE", rootRt, 28, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter, FontStyle.Italic, new Vector2(-260, -125), new Vector2(600, 40), new Vector2(0.5f, 1f));

            // ---- right panel ----
            var panel = Node("Panel", rootRt, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-40, 10), new Vector2(660, 900));
            panel.gameObject.AddComponent<Image>().color = PanelColor;
            g.carName = Label("CAR", panel, 56, Color.white, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic, new Vector2(30, -60), new Vector2(600, 70), new Vector2(0, 1));
            g.carName.rectTransform.pivot = new Vector2(0, 0.5f);
            g.tierText = Label("CLASS D", panel, 22, Gold, TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(32, -108), new Vector2(600, 30), new Vector2(0, 1));
            g.tierText.rectTransform.pivot = new Vector2(0, 0.5f);
            g.description = Label("", panel, 22, new Color(1, 1, 1, 0.75f), TextAnchor.UpperLeft, FontStyle.Italic, new Vector2(32, -130), new Vector2(600, 70), new Vector2(0, 1));
            g.description.rectTransform.pivot = new Vector2(0, 1);
            g.description.horizontalOverflow = HorizontalWrapMode.Wrap;

            float y = -235f;
            g.topSpeed = GarageStat(panel, "TOP SPEED", y, SpeedWhite); y -= 52f;
            g.acceleration = GarageStat(panel, "ACCELERATION", y, OvertakeColor); y -= 52f;
            g.handling = GarageStat(panel, "HANDLING", y, StuntColor); y -= 52f;
            g.durability = GarageStat(panel, "HEALTH", y, HealthRed); y -= 52f;
            g.nitroRow = GarageStat(panel, "NITRO", y, NitroBlue); y -= 66f;

            Label("UPGRADES", panel, 30, Gold, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic, new Vector2(32, y), new Vector2(400, 40), new Vector2(0, 1)).rectTransform.pivot = new Vector2(0, 0.5f);
            var up = Node("Upgrades", panel, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, y - 26), new Vector2(0, 300));
            g.upgradesGroup = up.gameObject;
            g.upgrades = new[]
            {
                UpgradeRowUI(up, UpgradeType.Engine, "ENGINE", 0),
                UpgradeRowUI(up, UpgradeType.Nitro, "NITRO TANK", 1),
                UpgradeRowUI(up, UpgradeType.Armor, "ARMOR", 2),
                UpgradeRowUI(up, UpgradeType.Handling, "HANDLING", 3),
            };
            var locked = Node("Locked", panel, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, y - 26), new Vector2(0, 300));
            g.lockedGroup = locked.gameObject;
            g.lockedText = Label("", locked, 26, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter, FontStyle.Italic, new Vector2(0, -110), new Vector2(560, 120));
            g.lockedText.horizontalOverflow = HorizontalWrapMode.Wrap;
            g.lockedText.rectTransform.anchorMin = g.lockedText.rectTransform.anchorMax = new Vector2(0.5f, 1f);

            // ---- bottom: car selector, buy/select, drive ----
            var bottom = Node("Selector", rootRt, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-330, 60), new Vector2(1000, 200));
            g.prevButton = MakeButton(bottom, "<", new Vector2(-420, 120), new Vector2(90, 90), new Color(1, 1, 1, 0.85f));
            g.nextButton = MakeButton(bottom, ">", new Vector2(420, 120), new Vector2(90, 90), new Color(1, 1, 1, 0.85f));
            g.counter = Label("1 / 5", bottom, 30, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleCenter, FontStyle.Italic, new Vector2(0, 175), new Vector2(300, 40));
            g.actionButton = MakeButton(bottom, "SELECT", new Vector2(-170, 120), new Vector2(380, 86), OvertakeColor);
            g.actionImage = g.actionButton.targetGraphic as Image;
            g.actionText = g.actionButton.GetComponentInChildren<Text>();
            g.playButton = MakeButton(bottom, "DRIVE  [Enter]", new Vector2(220, 120), new Vector2(360, 86), Gold);
            g.playText = g.playButton.GetComponentInChildren<Text>();
            g.message = Label("", bottom, 28, OvertakeColor, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic, new Vector2(0, 40), new Vector2(1000, 40));
            Label("A / D  change car      ENTER  drive", bottom, 22, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleCenter, FontStyle.Italic, new Vector2(0, 0), new Vector2(900, 30));
            rootRt.gameObject.SetActive(false);
        }

        private static GarageMenu.StatRow GarageStat(RectTransform panel, string caption, float y, Color color)
        {
            var row = new GarageMenu.StatRow();
            Label(caption, panel, 22, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(32, y), new Vector2(220, 30), new Vector2(0, 1)).rectTransform.pivot = new Vector2(0, 0.5f);
            var bar = Node(caption + "Bar", panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(240, y), new Vector2(260, 16));
            Img("Bg", bar, new Color(1, 1, 1, 0.1f)).rectTransform.Fill();
            var next = Img("Upgraded", bar, new Color(color.r, color.g, color.b, 0.45f));
            next.rectTransform.anchorMin = Vector2.zero; next.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            next.rectTransform.offsetMin = next.rectTransform.offsetMax = Vector2.zero;
            var fill = Img("Base", bar, color);
            fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0.4f, 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            row.fill = fill.rectTransform;
            row.nextFill = next.rectTransform;
            row.value = Label("0", panel, 24, color, TextAnchor.MiddleRight, FontStyle.BoldAndItalic, new Vector2(-30, y), new Vector2(140, 30), new Vector2(1, 1));
            row.value.rectTransform.pivot = new Vector2(1, 0.5f);
            return row;
        }

        private static GarageMenu.UpgradeRow UpgradeRowUI(RectTransform parent, UpgradeType type, string caption, int index)
        {
            var u = new GarageMenu.UpgradeRow { type = type };
            float y = -index * 72f - 30f;
            Label(caption, parent, 24, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(32, y + 8), new Vector2(220, 30), new Vector2(0, 1)).rectTransform.pivot = new Vector2(0, 0.5f);
            u.effectText = Label("", parent, 17, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleLeft, FontStyle.Italic, new Vector2(32, y - 18), new Vector2(240, 24), new Vector2(0, 1));
            u.effectText.rectTransform.pivot = new Vector2(0, 0.5f);
            u.pips = new Image[CarDefinition.MaxUpgradeLevel];
            for (int i = 0; i < u.pips.Length; i++)
            {
                var pip = Img("Pip" + i, parent, new Color(1, 1, 1, 0.15f));
                pip.rectTransform.anchorMin = pip.rectTransform.anchorMax = new Vector2(0, 1);
                pip.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                pip.rectTransform.anchoredPosition = new Vector2(290 + i * 34, y);
                pip.rectTransform.sizeDelta = new Vector2(26, 26);
                u.pips[i] = pip;
            }
            var b = MakeButton(parent, "$0", Vector2.zero, new Vector2(150, 54), Gold);
            b.name = caption.Replace(" ", "") + "UpgradeButton";
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(1, 0.5f);
            rt.anchoredPosition = new Vector2(-30, y);
            u.button = b;
            u.buttonText = b.GetComponentInChildren<Text>();
            u.buttonText.fontSize = 26;
            return u;
        }

        // ---------------- settings ----------------

        private static void BuildSettings(UIManager ui, Transform root)
        {
            var panelRoot = Node("SettingsMenu", root, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var dim = panelRoot.gameObject.AddComponent<Image>();
            dim.color = new Color(0, 0, 0, 0.6f);
            ui.settingsPanel = panelRoot.gameObject;

            var panel = Node("Panel", panelRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720, 560));
            panel.gameObject.AddComponent<Image>().color = PanelColor;
            Label("SETTINGS", panel, 60, Gold, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic, new Vector2(0, 215), new Vector2(700, 80));

            ui.masterSlider = SliderRow(panel, "Master Volume", 100, out ui.masterValue);
            ui.sfxSlider = SliderRow(panel, "Sound Effects Volume", 10, out ui.sfxValue);
            ui.musicSlider = SliderRow(panel, "Music Volume", -80, out ui.musicValue);

            ui.resumeButton = MakeButton(panel, "RESUME", new Vector2(0, -190), new Vector2(300, 74), Gold);
            Label("Press Tab to resume", panel, 22, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleCenter, FontStyle.Italic, new Vector2(0, -252), new Vector2(500, 30));
            panelRoot.gameObject.SetActive(false);
        }

        private static Slider SliderRow(Transform panel, string label, float y, out Text value)
        {
            Label(label, panel, 30, Color.white, TextAnchor.MiddleLeft, FontStyle.Normal, new Vector2(-120, y + 28), new Vector2(420, 40));
            value = Label("100%", panel, 28, Gold, TextAnchor.MiddleRight, FontStyle.Italic, new Vector2(250, y + 28), new Vector2(120, 40));

            var go = Node(label.Replace(" ", "") + "Slider", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, y - 14), new Vector2(620, 30));
            var bg = Img("Background", go, new Color(1, 1, 1, 0.15f));
            Stretch(bg.rectTransform, 0, 9, 0, 9);

            var fillArea = Node("Fill Area", go, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(fillArea, 0, 9, 0, 9);
            var fill = Img("Fill", fillArea, Gold);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0, 1);
            fill.rectTransform.sizeDelta = Vector2.zero;

            var handleArea = Node("Handle Slide Area", go, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(handleArea, 14, 0, 14, 0);
            var handle = Shape("Handle", handleArea, UIShape.ShapeType.Circle, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
            handle.raycastTarget = true;

            var s = go.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = 0f;
            s.maxValue = 1f;
            s.value = 1f;
            return s;
        }

        // ---------------- game over ----------------

        private static void BuildGameOver(UIManager ui, Transform root)
        {
            var panelRoot = Node("GameOverMenu", root, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            panelRoot.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.65f);
            ui.gameOverPanel = panelRoot.gameObject;

            var panel = Node("Panel", panelRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 700));
            panel.gameObject.AddComponent<Image>().color = PanelColor;
            Label("GAME OVER", panel, 78, HealthRed, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic, new Vector2(0, 275), new Vector2(740, 100));
            ui.newHighScoreText = Label("NEW HIGH SCORE!", panel, 34, OvertakeColor, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic, new Vector2(0, 205), new Vector2(700, 46));

            ui.finalScoreText = ResultRow(panel, "Final Score", 140);
            ui.highScoreText = ResultRow(panel, "High Score", 80);
            ui.distanceTravelledText = ResultRow(panel, "Distance Travelled", 20);
            ui.overtakenCarsText = ResultRow(panel, "Overtaken Cars", -40);
            ui.moneyEarnedText = ResultRow(panel, "Money Earned", -100);

            ui.playAgainButton = MakeButton(panel, "PLAY AGAIN", new Vector2(-170, -220), new Vector2(320, 84), OvertakeColor);
            ui.garageButton = MakeButton(panel, "GARAGE", new Vector2(170, -220), new Vector2(320, 84), Gold);
            Label("Enter = play again", panel, 22, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleCenter, FontStyle.Italic, new Vector2(0, -292), new Vector2(400, 30));
            panelRoot.gameObject.SetActive(false);
        }

        private static Text ResultRow(Transform panel, string label, float y)
        {
            Label(label, panel, 32, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleLeft, FontStyle.Normal, new Vector2(-130, y), new Vector2(440, 50));
            return Label("0", panel, 36, Gold, TextAnchor.MiddleRight, FontStyle.BoldAndItalic, new Vector2(170, y), new Vector2(380, 50));
        }

        // ---------------- pieces ----------------

        private static Text StatRow(RectTransform parent, string caption, UIShape.ShapeType icon, int index, out UIShape iconShape)
        {
            float y = -index * 76f;
            var row = Node(caption.Replace(" ", ""), parent, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, y), new Vector2(380, 72));
            iconShape = Shape("Icon", row, icon, Gold, new Vector2(0, 0.5f), new Vector2(20, -6), new Vector2(34, 34));
            Label(caption.ToUpperInvariant(), row, 16, new Color(1, 1, 1, 0.5f), TextAnchor.UpperLeft, FontStyle.Normal, new Vector2(190, 26), new Vector2(300, 20), new Vector2(0, 0.5f));
            return Label("0", row, 40, Color.white, TextAnchor.MiddleLeft, FontStyle.Italic, new Vector2(190, -8), new Vector2(300, 50), new Vector2(0, 0.5f));
        }

        private static UIManager.MultiplierWidget MultWidget(RectTransform gauges, string name, float radius, float a0, float a1, Color color)
        {
            var w = new UIManager.MultiplierWidget();
            w.track = Arc(name + "Track", gauges, radius, 22f, a0, a1, 1f, new Color(color.r, color.g, color.b, 0.14f), true);
            w.timeFill = Arc(name + "Timer", gauges, radius, 22f, a0, a1, 0f, color, true);
            Vector2 top = ArcPoint(radius, a1);
            var holder = Node(name + "Value", gauges, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), top + new Vector2(0, 40), new Vector2(90, 46));
            w.pulse = holder;
            w.valueText = Label("x1", holder, 34, color, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic, Vector2.zero, new Vector2(90, 46));
            Vector2 low = ArcPoint(radius - 0f, Mathf.Lerp(a0, a1, 0.2f));
            w.label = Label(name, gauges, 18, new Color(color.r, color.g, color.b, 0.75f), TextAnchor.MiddleCenter, FontStyle.Bold, low, new Vector2(160, 24));
            w.label.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(a0, a1, 0.2f) + 90f);
            w.label.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            return w;
        }

        private static Vector2 ArcPoint(float r, float deg)
        {
            float a = deg * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }

        private static UIArc Arc(string name, RectTransform parent, float radius, float thickness, float a0, float a1, float fill, Color color, bool caps)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(UIArc));
            go.layer = parent.gameObject.layer;
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(10, 10);
            var arc = go.GetComponent<UIArc>();
            arc.Radius = radius;
            arc.Thickness = thickness;
            arc.StartAngle = a0;
            arc.EndAngle = a1;
            arc.RoundCaps = caps;
            arc.Fill = fill;
            arc.color = color;
            arc.raycastTarget = false;
            return arc;
        }

        private static UIShape Shape(string name, Transform parent, UIShape.ShapeType type, Color color, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(UIShape));
            go.layer = parent.gameObject.layer;
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var s = go.GetComponent<UIShape>();
            s.Shape = type;
            s.color = color;
            s.raycastTarget = false;
            return s;
        }

        private static Button MakeButton(Transform parent, string text, Vector2 pos, Vector2 size, Color color)
        {
            var rt = Node(text.Replace(" ", "") + "Button", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            b.colors = colors;
            Label(text, rt, 36, new Color(0.08f, 0.08f, 0.1f), TextAnchor.MiddleCenter, FontStyle.BoldAndItalic, Vector2.zero, size);
            return b;
        }

        private static RectTransform Node(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static Image Img(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = parent.gameObject.layer;
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }

        private static void Fill(this RectTransform rt) => Stretch(rt);

        private static void Stretch(RectTransform rt, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private static Text Label(string text, Transform parent, int size, Color color, TextAnchor align, FontStyle style,
            Vector2 pos, Vector2 box, Vector2? anchor = null)
        {
            var go = new GameObject("Text_" + (text.Length > 12 ? text.Substring(0, 12) : text), typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.layer = parent.gameObject.layer;
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            Vector2 a = anchor ?? new Vector2(0.5f, 0.5f);
            rt.anchorMin = rt.anchorMax = a;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = box;
            var t = go.GetComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }
    }
}
