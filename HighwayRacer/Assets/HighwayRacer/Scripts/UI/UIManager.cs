using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HighwayRacer
{
    /// <summary>
    /// Drives the HUD, notifications, settings menu and game over screen. The UI hierarchy itself is
    /// built by HUDBuilder (from the editor builder) and the references are stored here.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Serializable]
        public class MultiplierWidget
        {
            public UIArc track;
            public UIArc timeFill;
            public Text valueText;
            public Text label;
            public RectTransform pulse;
            [NonSerialized] public float pulseT;
            [NonSerialized] public float shownFill;
        }

        [Header("Top")]
        public Text moneyText;
        public RectTransform moneyPulse;
        public Button settingsButton;

        [Header("Left stats")]
        public Text distanceText;
        public Text overtakenText;
        public Text scoreText;

        [Header("Groups")]
        [Tooltip("Everything that is only shown while driving (gauges, stats, stars...).")]
        public CanvasGroup gameplayGroup;

        [Header("Gauges")]
        public UIArc speedFill;
        public UIArc nitroTrack;
        public UIArc healthTrack;
        public float gaugeStartAngle = 214f;
        public float gaugeEndAngle = 158f;
        public UIArc nitroFill;
        public UIArc healthFill;
        public Text speedText;
        public Text nitroText;
        public Text healthText;
        public float speedGaugeMaxKmh = 280f;
        public Graphic nitroIcon;
        public Graphic healthIcon;

        [Header("Multipliers")]
        public MultiplierWidget overtakesWidget = new MultiplierWidget();
        public MultiplierWidget stuntsWidget = new MultiplierWidget();
        public MultiplierWidget speedWidget = new MultiplierWidget();

        [Header("Wanted")]
        public UIShape[] wantedStars;
        public Image wantedProgress;
        public CanvasGroup wantedGroup;

        [Header("Notifications")]
        public Text toastText;
        public Text toastSubText;
        public Text popupText;
        public CanvasGroup hintGroup;
        public Image damageFlash;
        public Image nitroOverlay;
        public Text spinChargeText;

        [Header("Settings")]
        public GameObject settingsPanel;
        public Slider masterSlider;
        public Slider sfxSlider;
        public Slider musicSlider;
        public Text masterValue;
        public Text sfxValue;
        public Text musicValue;
        public Button resumeButton;

        [Header("Game over")]
        public GameObject gameOverPanel;
        public Text finalScoreText;
        public Text highScoreText;
        public Text distanceTravelledText;
        public Text overtakenCarsText;
        public Text moneyEarnedText;
        public Text newHighScoreText;
        public Button playAgainButton;
        public Button garageButton;

        [Header("Colors")]
        public Color toastOvertake = new Color(0.75f, 1f, 0.2f);
        public Color toastStunt = new Color(1f, 0.35f, 0.75f);
        public Color toastSpeed = new Color(0.3f, 0.85f, 1f);
        public Color toastPolice = new Color(1f, 0.25f, 0.25f);
        public Color toastPickup = new Color(1f, 0.8f, 0.25f);

        [Header("References")]
        public GameManager game;
        public PlayerCarController player;
        public HealthSystem health;
        public NitroSystem nitro;
        public DriftSystem drift;
        public StuntSystem stunt;
        public ScoreManager score;
        public MultiplierSystem multipliers;
        public CurrencyManager currency;
        public WantedLevelManager wanted;
        public PickupManager pickups;
        public AudioManager audioManager;

        private double shownScore;
        private double shownMoney;
        private float shownSpeed, shownNitro, shownHealth;
        private float toastTimer, popupTimer, hintTimer, flash;
        private float toastScale = 1f;
        private int lastStarCount = -1;
        private int overtakeStreak;
        private float overtakeStreakTimer;
        private bool settingsOpen;
        private float nitroUnitsMax = 100f;

        private void Start()
        {
            // Buttons must never keep keyboard focus: Space (drift) would otherwise "click" them.
            foreach (var b in new Selectable[] { settingsButton, resumeButton, playAgainButton, garageButton, masterSlider, sfxSlider, musicSlider })
            {
                if (b == null) continue;
                var nav = b.navigation;
                nav.mode = Navigation.Mode.None;
                b.navigation = nav;
            }

            if (settingsButton) settingsButton.onClick.AddListener(() =>
            {
                Click();
                if (game && game.State == GameState.Menu) SetSettingsVisible(!settingsOpen);
                else if (game) game.TogglePause();
            });
            if (resumeButton) resumeButton.onClick.AddListener(() =>
            {
                Click();
                if (game && game.State == GameState.Menu) SetSettingsVisible(false);
                else if (game) game.SetPaused(false);
            });
            if (playAgainButton) playAgainButton.onClick.AddListener(() => { Click(); if (game) game.PlayAgain(); });
            if (garageButton) garageButton.onClick.AddListener(() => { Click(); if (game) game.BackToGarage(); });

            var d = SaveSystem.Data;
            SetupSlider(masterSlider, masterValue, d.masterVolume, v => { if (audioManager) audioManager.SetMasterVolume(v); });
            SetupSlider(sfxSlider, sfxValue, d.sfxVolume, v => { if (audioManager) audioManager.SetSfxVolume(v); });
            SetupSlider(musicSlider, musicValue, d.musicVolume, v => { if (audioManager) audioManager.SetMusicVolume(v); });

            if (score) score.PointsAwarded += OnPoints;
            if (multipliers) multipliers.AnyChanged += OnMultiplierChanged;
            if (stunt) stunt.SpinFinished += OnSpinFinished;
            if (drift) drift.DriftEnded += OnDriftEnded;
            if (wanted)
            {
                wanted.ChaseStarted += () => Toast("WANTED!", "Police pursuit started", toastPolice);
                wanted.LevelChanged += lvl => { if (lvl > 1) Toast("HEAT LEVEL " + lvl, "More police incoming", toastPolice); };
            }
            if (health) health.Damaged += (amount, p) => { if (amount >= 2f) flash = Mathf.Clamp01(0.25f + amount / 40f); };
            if (pickups) pickups.Collected += OnPickup;
            if (currency) currency.MoneyChanged += (total, delta) => { if (delta > 0 && moneyPulse) moneyPulse.localScale = Vector3.one * 1.18f; };
            if (nitro) nitro.BoostStarted += () => { if (nitroIcon) nitroIcon.rectTransform.localScale = Vector3.one * 1.3f; };

            if (settingsPanel) settingsPanel.SetActive(false);
            if (gameOverPanel) gameOverPanel.SetActive(false);
            shownMoney = currency ? currency.Money : SaveSystem.Data.money;
        }

        private void SetupSlider(Slider s, Text label, float value, Action<float> onChange)
        {
            if (s == null) return;
            s.minValue = 0f;
            s.maxValue = 1f;
            s.SetValueWithoutNotify(value);
            if (label) label.text = Mathf.RoundToInt(value * 100f) + "%";
            s.onValueChanged.AddListener(v =>
            {
                if (label) label.text = Mathf.RoundToInt(v * 100f) + "%";
                onChange(v);
            });
        }

        private void Click()
        {
            if (audioManager) audioManager.PlayUiClick();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void LateUpdate()
        {
            // never leave a UI element selected while driving
            if (game != null && game.IsPlaying && EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
                EventSystem.current.SetSelectedGameObject(null);
        }

        // ---------------- run / menus ----------------

        public void OnMenuOpened()
        {
            if (gameOverPanel) gameOverPanel.SetActive(false);
            if (settingsPanel) settingsPanel.SetActive(false);
            settingsOpen = false;
            if (gameplayGroup) { gameplayGroup.alpha = 0f; gameplayGroup.blocksRaycasts = false; }
            if (toastText) toastText.text = "";
            if (popupText) popupText.text = "";
        }

        /// <summary>Gauge length follows the car: a weaker car has a shorter nitro / health bar.</summary>
        public void ApplyCarCapacity(CarStats stats, CarCatalog catalog)
        {
            float refHealth = catalog != null ? catalog.refHealth : 200f;
            float refNitro = catalog != null ? catalog.refNitroSeconds : 9f;
            nitroUnitsMax = stats.NitroUnits;
            SetArcLength(nitroTrack, nitroFill, nitroIcon, nitroText, Mathf.Clamp(stats.nitroCapacitySeconds / refNitro, 0.3f, 1f));
            SetArcLength(healthTrack, healthFill, healthIcon, healthText, Mathf.Clamp(stats.maxHealth / refHealth, 0.3f, 1f));
        }

        private void SetArcLength(UIArc track, UIArc fill, Graphic icon, Text label, float frac)
        {
            if (track == null) return;
            float end = Mathf.Lerp(gaugeStartAngle, gaugeEndAngle, frac);
            track.EndAngle = end;
            if (fill) fill.EndAngle = end;
            Vector2 top = track.PointAt(1f);
            if (icon) icon.rectTransform.anchoredPosition = top + new Vector2(0f, 34f);
            if (label) label.rectTransform.anchoredPosition = top + new Vector2(0f, 66f);
        }

        public void OnRunStarted(CarStats stats, CarCatalog catalog)
        {
            if (gameplayGroup) { gameplayGroup.alpha = 1f; gameplayGroup.blocksRaycasts = true; }
            ApplyCarCapacity(stats, catalog);
            if (gameOverPanel) gameOverPanel.SetActive(false);
            if (settingsPanel) settingsPanel.SetActive(false);
            settingsOpen = false;
            shownScore = 0;
            overtakeStreak = 0;
            lastStarCount = -1;
            hintTimer = 7f;
            if (hintGroup) hintGroup.alpha = 1f;
            Toast("GO!", "Overtake, drift and survive", toastOvertake);
        }

        public void SetSettingsVisible(bool visible)
        {
            settingsOpen = visible;
            if (settingsPanel) settingsPanel.SetActive(visible);
            if (visible)
            {
                var d = SaveSystem.Data;
                if (masterSlider) masterSlider.SetValueWithoutNotify(d.masterVolume);
                if (sfxSlider) sfxSlider.SetValueWithoutNotify(d.sfxVolume);
                if (musicSlider) musicSlider.SetValueWithoutNotify(d.musicVolume);
                if (masterValue) masterValue.text = Mathf.RoundToInt(d.masterVolume * 100f) + "%";
                if (sfxValue) sfxValue.text = Mathf.RoundToInt(d.sfxVolume * 100f) + "%";
                if (musicValue) musicValue.text = Mathf.RoundToInt(d.musicVolume * 100f) + "%";
            }
        }

        public void ShowGameOver(GameOverStats s)
        {
            if (settingsPanel) settingsPanel.SetActive(false);
            if (!gameOverPanel) return;
            gameOverPanel.SetActive(true);
            if (finalScoreText) finalScoreText.text = s.finalScore.ToString("N0");
            if (highScoreText) highScoreText.text = s.highScore.ToString("N0");
            if (distanceTravelledText) distanceTravelledText.text = s.distanceKm.ToString("0.0") + " km";
            if (overtakenCarsText) overtakenCarsText.text = s.overtakenCars.ToString();
            if (moneyEarnedText) moneyEarnedText.text = "$ " + s.moneyEarned.ToString("N0");
            if (newHighScoreText) newHighScoreText.gameObject.SetActive(s.newHighScore);
        }

        // ---------------- events ----------------

        private void OnPoints(ScoreCategory cat, long pts, int mult)
        {
            if (cat == ScoreCategory.Overtake)
            {
                overtakeStreak++;
                overtakeStreakTimer = 2.5f;
                Popup("+" + pts + (mult > 1 ? "  x" + mult : ""), toastOvertake);
                if (overtakeStreak == 3) Toast("TRIPLE PASS!", null, toastOvertake);
                else if (overtakeStreak == 5) Toast("TRAFFIC WEAVER!", null, toastOvertake);
                else if (overtakeStreak > 5 && overtakeStreak % 5 == 0) Toast(overtakeStreak + " IN A ROW!", null, toastOvertake);
            }
            else if (cat == ScoreCategory.Spin)
            {
                Popup("+" + pts + "  360 SPIN", toastStunt);
            }
            else if (cat == ScoreCategory.Jump)
            {
                Popup("+" + pts + "  JUMP", toastSpeed);
                Toast("AIRTIME!", null, toastSpeed);
            }
            else if (cat == ScoreCategory.Landing)
            {
                Popup("+" + pts + "  CLEAN LANDING", toastOvertake);
            }
        }

        private void OnMultiplierChanged(ScoreMultiplier m, int oldV, int newV)
        {
            var w = WidgetFor(m);
            if (w != null) w.pulseT = newV > oldV ? 1f : 0.5f;
            if (newV > oldV && (newV == 3 || newV == 5 || newV % 5 == 0))
            {
                Color c = m == multipliers.overtakes ? toastOvertake : m == multipliers.stunts ? toastStunt : toastSpeed;
                Toast(m.displayName.ToUpperInvariant() + " x" + newV, null, c);
            }
        }

        private MultiplierWidget WidgetFor(ScoreMultiplier m)
        {
            if (multipliers == null) return null;
            if (m == multipliers.overtakes) return overtakesWidget;
            if (m == multipliers.stunts) return stuntsWidget;
            if (m == multipliers.speed) return speedWidget;
            return null;
        }

        private void OnSpinFinished(bool ok, int count)
        {
            if (ok) Toast("360°!", count > 1 ? "Spin #" + count : "Full spin", toastStunt);
            else Toast("SPIN FAILED", null, new Color(0.7f, 0.7f, 0.7f));
        }

        private void OnDriftEnded(float duration, float points)
        {
            if (duration >= 2.2f) Popup("DRIFT " + duration.ToString("0.0") + "s  +" + Mathf.RoundToInt(points), toastStunt);
        }

        private void OnPickup(Pickup p)
        {
            switch (p.type)
            {
                case PickupType.Money: Popup("+$" + Mathf.RoundToInt(p.value), toastPickup); break;
                case PickupType.Health: Popup("+" + Mathf.RoundToInt(p.value) + " HEALTH", new Color(1f, 0.35f, 0.35f)); break;
                case PickupType.Nitro: Popup("+NITRO", new Color(0.3f, 0.7f, 1f)); break;
            }
        }

        public void Toast(string text, string sub, Color color)
        {
            if (toastText == null) return;
            toastText.text = text;
            toastText.color = color;
            if (toastSubText)
            {
                toastSubText.text = sub ?? "";
                toastSubText.color = new Color(1f, 1f, 1f, 0.85f);
            }
            toastTimer = 1.8f;
            toastScale = 1.6f;
        }

        public void Popup(string text, Color color)
        {
            if (popupText == null) return;
            popupText.text = text;
            popupText.color = color;
            popupTimer = 1.1f;
        }

        // ---------------- per frame ----------------

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float k = 1f - Mathf.Exp(-10f * dt);

            // money
            long money = currency ? currency.Money : SaveSystem.Data.money;
            shownMoney = Math.Abs(shownMoney - money) < 1 ? money : shownMoney + (money - shownMoney) * k;
            if (moneyText) moneyText.text = Math.Round(shownMoney).ToString("0");
            if (moneyPulse) moneyPulse.localScale = Vector3.Lerp(moneyPulse.localScale, Vector3.one, k);

            // stats
            if (game && distanceText) distanceText.text = game.DistanceKm.ToString("0.0") + " km";
            if (score)
            {
                if (overtakenText) overtakenText.text = score.OvertakenCars.ToString();
                shownScore += (score.Score - shownScore) * k;
                if (scoreText) scoreText.text = ScoreManager.Format(shownScore);
            }

            // gauges
            if (player)
            {
                shownSpeed = Mathf.Lerp(shownSpeed, player.SpeedKmh, k);
                if (speedFill) speedFill.Fill = shownSpeed / speedGaugeMaxKmh;
                if (speedText) speedText.text = Mathf.RoundToInt(shownSpeed).ToString();
            }
            if (nitro)
            {
                shownNitro = Mathf.Lerp(shownNitro, nitro.Amount, k);
                if (nitroFill) nitroFill.Fill = shownNitro;
                if (nitroText) nitroText.text = Mathf.RoundToInt(nitro.Amount * nitroUnitsMax).ToString();
                if (nitroIcon) nitroIcon.rectTransform.localScale = Vector3.Lerp(nitroIcon.rectTransform.localScale, Vector3.one, k);
                if (nitroOverlay)
                {
                    float a = nitro.IsBoosting ? 0.12f : 0f;
                    var c = nitroOverlay.color;
                    c.a = Mathf.Lerp(c.a, a, k);
                    nitroOverlay.color = c;
                }
            }
            if (health)
            {
                shownHealth = Mathf.Lerp(shownHealth, health.Health01, k);
                if (healthFill) healthFill.Fill = shownHealth;
                if (healthText) healthText.text = Mathf.CeilToInt(health.Health).ToString();
                if (healthIcon)
                {
                    float beat = health.Health01 < 0.3f ? 1f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)) * 0.25f : 1f;
                    healthIcon.rectTransform.localScale = Vector3.one * beat;
                }
            }

            // multipliers
            if (multipliers)
            {
                UpdateWidget(overtakesWidget, multipliers.overtakes, dt);
                UpdateWidget(stuntsWidget, multipliers.stunts, dt);
                UpdateWidget(speedWidget, multipliers.speed, dt);
            }

            // spin charge hint
            if (spinChargeText && stunt)
            {
                if (stunt.IsSpinning && stunt.SpinProgress > 0.02f)
                    spinChargeText.text = Mathf.RoundToInt(stunt.SpinProgress * 360f) + "°" + (stunt.Committed ? "" : "  hold!");
                else
                {
                    float cp = stunt.ChargeProgress;
                    spinChargeText.text = cp > 0.15f ? "360 " + new string('|', Mathf.RoundToInt(cp * 10f)) : "";
                }
            }

            UpdateWanted(dt);

            // toast / popup
            if (toastText)
            {
                toastTimer -= dt;
                toastScale = Mathf.Lerp(toastScale, 1f, 1f - Mathf.Exp(-14f * dt));
                float a = Mathf.Clamp01(toastTimer / 0.35f);
                var c = toastText.color; c.a = a; toastText.color = c;
                toastText.rectTransform.localScale = Vector3.one * toastScale;
                if (toastSubText) { var sc = toastSubText.color; sc.a = a * 0.85f; toastSubText.color = sc; }
            }
            if (popupText)
            {
                popupTimer -= dt;
                var c = popupText.color; c.a = Mathf.Clamp01(popupTimer / 0.3f); popupText.color = c;
                popupText.rectTransform.anchoredPosition = new Vector2(popupText.rectTransform.anchoredPosition.x, -40f + (1.1f - Mathf.Max(0f, popupTimer)) * 30f);
            }
            overtakeStreakTimer -= dt;
            if (overtakeStreakTimer <= 0f) overtakeStreak = 0;

            if (hintGroup)
            {
                hintTimer -= dt;
                hintGroup.alpha = Mathf.Clamp01(hintTimer);
            }

            if (damageFlash)
            {
                flash = Mathf.MoveTowards(flash, 0f, dt * 1.8f);
                float low = health && health.Health01 < 0.25f ? (0.08f + Mathf.Sin(Time.unscaledTime * 5f) * 0.04f) : 0f;
                var c = damageFlash.color; c.a = Mathf.Max(flash, low); damageFlash.color = c;
            }
        }

        private void UpdateWidget(MultiplierWidget w, ScoreMultiplier m, float dt)
        {
            if (w == null || m == null) return;
            w.shownFill = Mathf.Lerp(w.shownFill, m.Time01, 1f - Mathf.Exp(-12f * dt));
            if (w.timeFill) w.timeFill.Fill = w.shownFill;
            if (w.valueText)
            {
                w.valueText.text = "x" + m.Value;
                var c = w.valueText.color;
                c.a = m.Value > 1 ? 1f : 0.45f;
                w.valueText.color = c;
            }
            if (w.track)
            {
                var c = w.track.color;
                c.a = m.Value > 1 ? 0.28f : 0.14f;
                w.track.color = c;
            }
            w.pulseT = Mathf.MoveTowards(w.pulseT, 0f, dt * 2.5f);
            if (w.pulse) w.pulse.localScale = Vector3.one * (1f + w.pulseT * 0.45f);
        }

        private void UpdateWanted(float dt)
        {
            if (wanted == null || wantedStars == null) return;
            int stars = wanted.ChaseActive ? wanted.Level : 0;
            for (int i = 0; i < wantedStars.Length; i++)
            {
                var s = wantedStars[i];
                if (s == null) continue;
                bool on = i < stars;
                Color target = on ? new Color(1f, 0.82f, 0.2f, 1f) : new Color(1f, 1f, 1f, 0.12f);
                if (on && wanted.ChaseActive && i == stars - 1)
                    target = Color.Lerp(target, new Color(1f, 0.3f, 0.3f, 1f), Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * 0.5f);
                s.color = Color.Lerp(s.color, target, 1f - Mathf.Exp(-8f * dt));
                if (stars != lastStarCount && on && i == stars - 1) s.rectTransform.localScale = Vector3.one * 1.6f;
                s.rectTransform.localScale = Vector3.Lerp(s.rectTransform.localScale, Vector3.one, 1f - Mathf.Exp(-8f * dt));
            }
            lastStarCount = stars;
            if (wantedProgress) wantedProgress.fillAmount = wanted.ChaseActive ? wanted.LevelProgress : 0f;
            if (wantedGroup) wantedGroup.alpha = Mathf.Lerp(wantedGroup.alpha, wanted.ChaseActive ? 1f : 0.45f, 1f - Mathf.Exp(-4f * dt));
        }
    }
}
