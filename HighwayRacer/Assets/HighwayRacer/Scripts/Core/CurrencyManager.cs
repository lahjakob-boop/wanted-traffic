using System;
using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Persistent player currency. Separate from score: score is per run, money is kept forever.
    /// TrySpend is ready for a future shop / garage.
    /// </summary>
    public class CurrencyManager : MonoBehaviour
    {
        public static CurrencyManager Instance { get; private set; }

        [Tooltip("Money is written to disk at most this often while driving (and always at game over).")]
        public float autoSaveInterval = 3f;

        public long Money => SaveSystem.Data.money;
        public long EarnedThisRun { get; private set; }

        public event Action<long, long> MoneyChanged; // (total, delta)

        private bool dirty;
        private float saveTimer;

        private void Awake()
        {
            Instance = this;
        }

        public void ResetRun()
        {
            EarnedThisRun = 0;
            MoneyChanged?.Invoke(Money, 0);
        }

        public void AddMoney(long amount)
        {
            if (amount <= 0) return;
            SaveSystem.Data.money += amount;
            EarnedThisRun += amount;
            dirty = true;
            MoneyChanged?.Invoke(Money, amount);
        }

        public bool TrySpend(long amount)
        {
            if (amount < 0 || Money < amount) return false;
            SaveSystem.Data.money -= amount;
            SaveNow();
            MoneyChanged?.Invoke(Money, -amount);
            return true;
        }

        private void Update()
        {
            if (!dirty) return;
            saveTimer += Time.unscaledDeltaTime;
            if (saveTimer >= autoSaveInterval) SaveNow();
        }

        public void SaveNow()
        {
            dirty = false;
            saveTimer = 0f;
            SaveSystem.Save();
        }

        private void OnApplicationQuit() { if (dirty) SaveNow(); }
        private void OnApplicationPause(bool paused) { if (paused && dirty) SaveNow(); }
    }
}
