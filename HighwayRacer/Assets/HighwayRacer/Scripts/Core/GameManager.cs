using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HighwayRacer
{
    public enum GameState { Menu, Playing, Paused, GameOver }

    public struct GameOverStats
    {
        public long finalScore;
        public long highScore;
        public bool newHighScore;
        public float distanceKm;
        public int overtakenCars;
        public long moneyEarned;
    }

    /// <summary>
    /// Central coordinator: owns the game state, starts/ends runs, pauses, difficulty
    /// and the floating origin that keeps coordinates small during very long runs.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Data")]
        public GameAssets assets;
        public CarCatalog catalog;
        [Tooltip("Used when no catalog is assigned.")]
        public CarDefinition startingCar;
        [Tooltip("Start in the garage menu (false = straight into a run).")]
        public bool startInMenu = true;

        [Header("Systems")]
        public PlayerCarController player;
        public HealthSystem health;
        public NitroSystem nitro;
        public DriftSystem drift;
        public StuntSystem stunt;
        public ScoreManager score;
        public MultiplierSystem multipliers;
        public CurrencyManager currency;
        public TrafficManager traffic;
        public PoliceManager police;
        public WantedLevelManager wanted;
        public PickupManager pickups;
        public RoadGenerator road;
        public ObjectPoolManager pool;
        public UIManager ui;
        public AudioManager audioManager;
        public CameraController cameraController;
        public SkidMarks skidMarks;
        public GarageMenu garage;

        [Header("Difficulty")]
        [Tooltip("Distance in km after which difficulty reaches its maximum.")]
        public float difficultyRampKm = 14f;
        [Tooltip("Extra difficulty from survival time (per minute) on top of distance.")]
        public float difficultyPerMinute = 0.04f;

        [Header("Floating origin")]
        [Tooltip("When the player gets this far from the origin along Z, the whole world is moved back.")]
        public float originShiftThreshold = 1000f;

        [Header("Game over")]
        public float gameOverSlowMotionTime = 1.2f;

        public GameState State { get; private set; } = GameState.Menu;
        public CarDefinition SelectedCar { get; private set; }
        public CarStats CurrentStats { get; private set; }
        public float RunTime { get; private set; }
        public float DistanceMeters => player != null ? player.DistanceTravelled : 0f;
        public float DistanceKm => DistanceMeters / 1000f;
        public float Difficulty01 => Mathf.Clamp01(DistanceKm / Mathf.Max(0.1f, difficultyRampKm) + RunTime / 60f * difficultyPerMinute);
        public bool IsPlaying => State == GameState.Playing;

        /// <summary>Raised after the world was moved by this offset (usually negative Z).</summary>
        public event Action<Vector3> OriginShifted;
        public event Action RunStarted;
        public event Action<GameOverStats> RunEnded;
        public event Action<bool> PauseChanged;
        public event Action MenuOpened;
        public event Action<CarDefinition> CarChanged;

        private bool damagedInAir;

        private readonly List<GameObject> rootBuffer = new List<GameObject>(64);

        private void Awake()
        {
            Instance = this;
            if (assets != null) GameAssets.Instance = assets;
            SaveSystem.Load();
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
        }

        private void Start()
        {
            if (health != null)
            {
                health.Died += OnPlayerDied;
                health.Damaged += OnDamaged;
            }
            if (player != null)
            {
                player.Launched += OnLaunched;
                player.Landed += OnLanded;
            }
            var car = catalog != null ? catalog.Find(SaveSystem.Data.selectedCarId) : null;
            if (car == null || !SaveSystem.IsOwned(car)) car = catalog != null ? catalog.Default : startingCar;
            SetCar(car);
            if (startInMenu) EnterMenu();
            else StartNewRun();
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.Died -= OnPlayerDied;
                health.Damaged -= OnDamaged;
            }
            if (player != null)
            {
                player.Launched -= OnLaunched;
                player.Landed -= OnLanded;
            }
            if (Instance == this) Instance = null;
        }

        /// <summary>Fits the given car (model + stats preview). Does not change ownership.</summary>
        public void SetCar(CarDefinition car)
        {
            if (car == null) return;
            SelectedCar = car;
            if (player != null && car.modelPrefab != null) player.SetModel(car.modelPrefab);
            CurrentStats = car.GetStats(SaveSystem.GetCarProgress(car.carId));
            CarChanged?.Invoke(car);
        }

        /// <summary>Makes an owned car the one used for runs and saves the choice.</summary>
        public void ChooseCar(CarDefinition car)
        {
            if (car == null || !SaveSystem.IsOwned(car)) return;
            SetCar(car);
            SaveSystem.Data.selectedCarId = car.carId;
            SaveSystem.Save();
        }

        // ---------------- garage menu ----------------

        public void EnterMenu()
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            State = GameState.Menu;
            AudioListener.pause = false;
            var owned = catalog != null ? catalog.Find(SaveSystem.Data.selectedCarId) : SelectedCar;
            if (owned != null && SaveSystem.IsOwned(owned)) SetCar(owned);

            if (skidMarks) skidMarks.Clear();
            if (wanted) wanted.ResetSystem();
            if (police) police.ResetSystem();
            if (traffic) traffic.ResetSystem(clearOnly: true);
            if (pickups) pickups.ResetSystem();
            if (player)
            {
                player.ResetCar(Vector3.zero, CurrentStats);
                player.ControlEnabled = false;
            }
            if (health) health.ResetHealth(CurrentStats.maxHealth);
            if (nitro) nitro.ResetFull(CurrentStats.nitroCapacitySeconds);
            if (drift) drift.ResetState();
            if (stunt) stunt.ResetState();
            if (multipliers) multipliers.ResetAll();
            if (score) score.ResetRun();
            if (road) road.ResetRoad();
            if (cameraController) cameraController.SetMenuMode(true);
            if (ui) ui.OnMenuOpened();
            if (garage) garage.Open();
            MenuOpened?.Invoke();
        }

        public void StartNewRun()
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            RunTime = 0f;

            if (SelectedCar == null || !SaveSystem.IsOwned(SelectedCar))
            {
                var c = catalog != null ? catalog.Find(SaveSystem.Data.selectedCarId) : null;
                SetCar(c != null ? c : (catalog != null ? catalog.Default : startingCar));
            }
            CarStats stats = SelectedCar != null
                ? SelectedCar.GetStats(SaveSystem.GetCarProgress(SelectedCar.carId))
                : ScriptableObject.CreateInstance<CarDefinition>().GetStats(null);
            CurrentStats = stats;
            if (garage) garage.Close();
            if (cameraController) cameraController.SetMenuMode(false);

            if (skidMarks) skidMarks.Clear();
            if (wanted) wanted.ResetSystem();
            if (police) police.ResetSystem();
            if (traffic) traffic.ResetSystem(clearOnly: true);
            if (pickups) pickups.ResetSystem();
            if (player) player.ResetCar(Vector3.zero, stats);
            if (health) health.ResetHealth(stats.maxHealth);
            if (nitro) nitro.ResetFull(stats.nitroCapacitySeconds);
            if (drift) drift.ResetState();
            if (stunt) stunt.ResetState();
            if (multipliers) multipliers.ResetAll();
            if (score) score.ResetRun();
            if (currency) currency.ResetRun();
            if (road) road.ResetRoad();
            if (traffic) traffic.ResetSystem(clearOnly: false);
            if (cameraController) cameraController.Snap();

            State = GameState.Playing;
            if (player) player.ControlEnabled = true;
            if (ui) ui.OnRunStarted(stats, catalog);
            if (audioManager) audioManager.OnRunStarted();
            RunStarted?.Invoke();
        }

        private void Update()
        {
            if (InputReader.SettingsPressed && (State == GameState.Playing || State == GameState.Paused))
                TogglePause();

            if (State == GameState.Playing)
            {
                RunTime += Time.deltaTime;
                CheckOriginShift();
            }
            else if (State == GameState.GameOver && InputReader.ConfirmPressed)
            {
                StartNewRun();
            }
        }

        public void TogglePause() => SetPaused(State != GameState.Paused);

        public void SetPaused(bool paused)
        {
            if (State == GameState.GameOver || State == GameState.Menu) return;
            State = paused ? GameState.Paused : GameState.Playing;
            Time.timeScale = paused ? 0f : 1f;
            if (ui) ui.SetSettingsVisible(paused);
            if (audioManager) audioManager.SetPaused(paused);
            PauseChanged?.Invoke(paused);
        }

        private void OnDamaged(float amount, Vector3 point)
        {
            if (player != null && player.IsAirborne && amount >= 1f) damagedInAir = true;
        }

        private void OnLaunched()
        {
            damagedInAir = false;
        }

        private void OnLanded(float airTime, float impact)
        {
            if (cameraController) cameraController.AddTrauma(Mathf.Clamp01(impact / 22f));
            if (!IsPlaying || airTime < 0.35f) return;
            bool clean = !damagedInAir && (stunt == null || !stunt.IsSpinning) && Mathf.Abs(Mathf.DeltaAngle(0f, player.Yaw)) < 25f;
            if (score) score.AddJump(airTime, clean);
        }

        private void OnPlayerDied()
        {
            if (State == GameState.GameOver) return;
            StartCoroutine(GameOverRoutine());
        }

        private IEnumerator GameOverRoutine()
        {
            State = GameState.GameOver;
            if (player) player.ControlEnabled = false;
            if (audioManager) audioManager.OnGameOver();

            bool newHigh = score != null && score.FinalizeRun();
            var data = SaveSystem.Data;
            if (DistanceKm > data.bestDistanceKm) data.bestDistanceKm = DistanceKm;
            if (currency) currency.SaveNow(); else SaveSystem.Save();

            var stats = new GameOverStats
            {
                finalScore = score ? score.ScoreRounded : 0,
                highScore = data.highScore,
                newHighScore = newHigh,
                distanceKm = DistanceKm,
                overtakenCars = score ? score.OvertakenCars : 0,
                moneyEarned = currency ? currency.EarnedThisRun : 0
            };

            // Short slow-motion so the final crash reads well, then freeze behind the menu.
            Time.timeScale = 0.3f;
            yield return new WaitForSecondsRealtime(gameOverSlowMotionTime);
            Time.timeScale = 0f;
            if (ui) ui.ShowGameOver(stats);
            RunEnded?.Invoke(stats);
        }

        /// <summary>Called by the Garage button on the game over screen.</summary>
        public void BackToGarage()
        {
            EnterMenu();
        }

        /// <summary>Called by the Play Again button.</summary>
        public void PlayAgain()
        {
            StartNewRun();
        }

        // ---------------- Floating origin ----------------

        private void CheckOriginShift()
        {
            if (player == null) return;
            float z = player.transform.position.z;
            if (z < originShiftThreshold) return;

            float segment = road != null ? road.segmentLength : 50f;
            float shiftZ = -Mathf.Floor(z / segment) * segment;
            ShiftWorld(new Vector3(0f, 0f, shiftZ));
        }

        public void ShiftWorld(Vector3 offset)
        {
            var scene = gameObject.scene;
            rootBuffer.Clear();
            scene.GetRootGameObjects(rootBuffer);
            for (int i = 0; i < rootBuffer.Count; i++)
            {
                Transform t = rootBuffer[i].transform;
                t.position += offset;
            }

            // Rigidbodies keep their own pose; sync them so interpolation does not lerp across the jump.
            foreach (var rb in FindRigidbodies())
            {
                rb.position = rb.transform.position;
            }
            Physics.SyncTransforms();
            VfxFactory.ShiftWorldParticles(offset);
            OriginShifted?.Invoke(offset);
        }

        private readonly List<Rigidbody> rbBuffer = new List<Rigidbody>(128);
        private List<Rigidbody> FindRigidbodies()
        {
            rbBuffer.Clear();
            for (int i = 0; i < rootBuffer.Count; i++)
            {
                rootBuffer[i].GetComponentsInChildren(false, tmpRb);
                rbBuffer.AddRange(tmpRb);
            }
            return rbBuffer;
        }
        private readonly List<Rigidbody> tmpRb = new List<Rigidbody>(64);

        public void QuitToDesktop()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void ReloadScene()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(gameObject.scene.buildIndex);
        }
    }
}
