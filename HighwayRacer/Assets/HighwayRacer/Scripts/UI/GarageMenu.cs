using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HighwayRacer
{
    /// <summary>
    /// Start menu / garage: browse the cars (the 3D car on the road changes with the selection), buy
    /// them with the money earned in runs, choose one, buy upgrades for it, and start driving.
    /// Keyboard: A/D or arrows = previous/next car, Enter = drive.
    /// </summary>
    public class GarageMenu : MonoBehaviour
    {
        [Serializable]
        public class StatRow
        {
            public RectTransform fill;
            public RectTransform nextFill;
            public Text value;
        }

        [Serializable]
        public class UpgradeRow
        {
            public UpgradeType type;
            public Image[] pips;
            public Button button;
            public Text buttonText;
            public Text effectText;
        }

        [Header("UI")]
        public GameObject root;
        public Text carName;
        public Text tierText;
        public Text description;
        public Text counter;
        public Text message;
        public Button prevButton;
        public Button nextButton;
        public Button actionButton;
        public Text actionText;
        public Image actionImage;
        public Button playButton;
        public Text playText;
        public GameObject upgradesGroup;
        public GameObject lockedGroup;
        public Text lockedText;

        public StatRow topSpeed = new StatRow();
        public StatRow acceleration = new StatRow();
        public StatRow handling = new StatRow();
        public StatRow durability = new StatRow();
        public StatRow nitroRow = new StatRow();
        public UpgradeRow[] upgrades = new UpgradeRow[0];

        [Header("Colors")]
        public Color buyColor = new Color(1f, 0.74f, 0.25f);
        public Color selectColor = new Color(0.75f, 1f, 0.2f);
        public Color selectedColor = new Color(0.45f, 0.47f, 0.52f);
        public Color pipOn = new Color(0.3f, 0.85f, 1f);
        public Color pipOff = new Color(1f, 1f, 1f, 0.15f);

        [Header("References")]
        public GameManager game;
        public CarCatalog catalog;
        public CurrencyManager currency;
        public AudioManager audioManager;

        public bool IsOpen { get; private set; }

        private int index;
        private float messageTimer;

        private void Start()
        {
            foreach (var b in new[] { prevButton, nextButton, actionButton, playButton })
                NoNav(b);
            if (prevButton) prevButton.onClick.AddListener(() => { Click(); Browse(-1); });
            if (nextButton) nextButton.onClick.AddListener(() => { Click(); Browse(1); });
            if (actionButton) actionButton.onClick.AddListener(() => { Click(); Action(); });
            if (playButton) playButton.onClick.AddListener(() => { Click(); Play(); });
            foreach (var u in upgrades)
            {
                if (u == null || u.button == null) continue;
                NoNav(u.button);
                var t = u.type;
                u.button.onClick.AddListener(() => { Click(); BuyUpgrade(t); });
            }
            if (currency != null) currency.MoneyChanged += (total, delta) => { if (IsOpen) Refresh(); };
        }

        private static void NoNav(Selectable b)
        {
            if (b == null) return;
            var nav = b.navigation;
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;
        }

        public void Open()
        {
            IsOpen = true;
            if (root) root.SetActive(true);
            int i = catalog != null && game != null && game.SelectedCar != null ? catalog.IndexOf(game.SelectedCar.carId) : 0;
            index = Mathf.Max(0, i);
            ShowCar();
        }

        public void Close()
        {
            IsOpen = false;
            if (root) root.SetActive(false);
        }

        private CarDefinition Current => catalog != null && catalog.cars.Count > 0 ? catalog.cars[Mathf.Clamp(index, 0, catalog.cars.Count - 1)] : null;

        private void Update()
        {
            if (!IsOpen) return;
            if (InputReader.LeftPressed) Browse(-1);
            else if (InputReader.RightPressed) Browse(1);
            else if (InputReader.ConfirmPressed) Play();
            if (messageTimer > 0f)
            {
                messageTimer -= Time.unscaledDeltaTime;
                if (messageTimer <= 0f && message) message.text = "";
            }
        }

        private void Browse(int dir)
        {
            if (catalog == null || catalog.cars.Count == 0) return;
            index = (index + dir + catalog.cars.Count) % catalog.cars.Count;
            ShowCar();
        }

        private void ShowCar()
        {
            var car = Current;
            if (car == null) return;
            if (game) game.SetCar(car);
            Refresh();
        }

        private void Action()
        {
            var car = Current;
            if (car == null || game == null) return;
            if (SaveSystem.IsOwned(car))
            {
                game.ChooseCar(car);
                Flash(car.displayName + " selected");
            }
            else if (currency != null && currency.TrySpend(car.price))
            {
                SaveSystem.SetOwned(car.carId);
                game.ChooseCar(car);
                SaveSystem.Save();
                Flash("You bought the " + car.displayName + "!");
            }
            else Flash("Not enough money. Earn more on the highway!");
            Refresh();
        }

        private void Play()
        {
            var car = Current;
            if (game == null) return;
            if (car != null && SaveSystem.IsOwned(car)) game.ChooseCar(car);
            else
            {
                // browsing a locked car: drive the last chosen one
                var chosen = catalog != null ? catalog.Find(SaveSystem.Data.selectedCarId) : null;
                if (chosen != null) game.SetCar(chosen);
            }
            game.StartNewRun();
        }

        private void BuyUpgrade(UpgradeType type)
        {
            var car = Current;
            if (car == null || !SaveSystem.IsOwned(car)) return;
            var prog = SaveSystem.GetCarProgress(car.carId);
            int lvl = CarDefinition.GetLevel(prog, type);
            if (lvl >= CarDefinition.MaxUpgradeLevel) return;
            int cost = car.UpgradeCost(lvl);
            if (currency != null && currency.TrySpend(cost))
            {
                CarDefinition.SetLevel(prog, type, lvl + 1);
                SaveSystem.Save();
                if (game) game.SetCar(car);
                Flash(UpgradeName(type) + " upgraded to level " + (lvl + 1));
            }
            else Flash("Not enough money for this upgrade.");
            Refresh();
        }

        private void Flash(string text)
        {
            if (message == null) return;
            message.text = text;
            messageTimer = 2.5f;
        }

        private void Click()
        {
            if (audioManager) audioManager.PlayUiClick();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        public static string UpgradeName(UpgradeType t)
        {
            switch (t)
            {
                case UpgradeType.Engine: return "Engine";
                case UpgradeType.Nitro: return "Nitro tank";
                case UpgradeType.Armor: return "Armor";
                default: return "Handling";
            }
        }

        public void Refresh()
        {
            var car = Current;
            if (car == null) return;
            bool owned = SaveSystem.IsOwned(car);
            bool chosen = SaveSystem.Data.selectedCarId == car.carId;
            long money = currency != null ? currency.Money : SaveSystem.Data.money;
            var prog = SaveSystem.GetCarProgress(car.carId);
            var s = car.GetStats(prog);
            var b = car.GetStats(null);

            if (carName) { carName.text = car.displayName.ToUpperInvariant(); carName.color = car.menuColor; }
            if (tierText) tierText.text = "CLASS " + "DCBAS"[Mathf.Clamp(car.tier - 1, 0, 4)] + "   |   TIER " + car.tier + " / 5";
            if (description) description.text = car.description;
            if (counter && catalog != null) counter.text = (index + 1) + " / " + catalog.cars.Count;

            var c = catalog;
            SetStat(topSpeed, b.maxSpeedKmh, s.maxSpeedKmh, c != null ? c.refTopSpeed : 330f, Mathf.RoundToInt(s.maxSpeedKmh) + " km/h");
            SetStat(acceleration, b.acceleration, s.acceleration, c != null ? c.refAcceleration : 17f, s.acceleration.ToString("0.0"));
            SetStat(handling, b.maxLateralSpeed, s.maxLateralSpeed, c != null ? c.refHandling : 17f, s.maxLateralSpeed.ToString("0.0"));
            SetStat(durability, b.maxHealth, s.maxHealth, c != null ? c.refHealth : 200f, Mathf.RoundToInt(s.maxHealth) + " HP");
            SetStat(nitroRow, b.nitroCapacitySeconds, s.nitroCapacitySeconds, c != null ? c.refNitroSeconds : 9f, Mathf.RoundToInt(s.NitroUnits) + "");

            if (actionButton)
            {
                if (owned && chosen) { actionText.text = "SELECTED"; actionImage.color = selectedColor; actionButton.interactable = false; }
                else if (owned) { actionText.text = "SELECT"; actionImage.color = selectColor; actionButton.interactable = true; }
                else
                {
                    actionText.text = "BUY  $" + car.price.ToString("N0");
                    actionImage.color = money >= car.price ? buyColor : new Color(buyColor.r * 0.5f, buyColor.g * 0.5f, buyColor.b * 0.5f);
                    actionButton.interactable = true;
                }
            }
            if (playText)
            {
                var chosenCar = catalog != null ? catalog.Find(SaveSystem.Data.selectedCarId) : null;
                playText.text = owned || chosenCar == null ? "DRIVE  [Enter]" : "DRIVE " + chosenCar.displayName.ToUpperInvariant();
            }

            if (upgradesGroup) upgradesGroup.SetActive(owned);
            if (lockedGroup) lockedGroup.SetActive(!owned);
            if (lockedText && !owned) lockedText.text = "Buy this car to unlock its upgrades.\nYou have $" + money.ToString("N0") + ", the car costs $" + car.price.ToString("N0") + ".";

            foreach (var u in upgrades)
            {
                if (u == null) continue;
                int lvl = CarDefinition.GetLevel(prog, u.type);
                if (u.pips != null)
                    for (int i = 0; i < u.pips.Length; i++)
                        if (u.pips[i]) u.pips[i].color = i < lvl ? pipOn : pipOff;
                bool max = lvl >= CarDefinition.MaxUpgradeLevel;
                int cost = car.UpgradeCost(lvl);
                if (u.buttonText) u.buttonText.text = max ? "MAX" : "$" + cost.ToString("N0");
                if (u.button)
                {
                    u.button.interactable = owned && !max;
                    var img = u.button.targetGraphic as Image;
                    if (img) img.color = max ? selectedColor : (money >= cost ? buyColor : new Color(buyColor.r * 0.5f, buyColor.g * 0.5f, buyColor.b * 0.5f));
                }
                if (u.effectText) u.effectText.text = UpgradeEffect(car, u.type);
            }
        }

        private static string UpgradeEffect(CarDefinition car, UpgradeType t)
        {
            switch (t)
            {
                case UpgradeType.Engine: return "+" + car.engineTopSpeedPerLevel.ToString("0") + " km/h, +" + car.engineAccelPerLevel.ToString("0.0") + " accel";
                case UpgradeType.Nitro: return "+" + Mathf.RoundToInt(car.nitroSecondsPerLevel * 20f) + " nitro";
                case UpgradeType.Armor: return "+" + car.armorHealthPerLevel.ToString("0") + " HP";
                default: return "+" + car.handlingLateralPerLevel.ToString("0.0") + " steering";
            }
        }

        private static void SetStat(StatRow row, float baseValue, float value, float reference, string label)
        {
            if (row == null) return;
            float fb = Mathf.Clamp01(baseValue / Mathf.Max(0.01f, reference));
            float fv = Mathf.Clamp01(value / Mathf.Max(0.01f, reference));
            if (row.fill) row.fill.anchorMax = new Vector2(fb, 1f);
            if (row.nextFill) row.nextFill.anchorMax = new Vector2(fv, 1f);
            if (row.value) row.value.text = label;
        }
    }
}
