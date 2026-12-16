using System;
using System.Collections.Generic;
using UnityEngine;

namespace HighwayRacer
{
    /// <summary>
    /// Everything that survives between runs and app restarts.
    /// Garage / shop / upgrade fields are already here so those features can be added later
    /// without changing the save format.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public long money;
        public long highScore;
        public float bestDistanceKm;
        public float masterVolume = 0.9f;
        public float sfxVolume = 0.85f;
        public float musicVolume = 0.6f;

        // Prepared for future garage / shop / upgrades / customization.
        public string selectedCarId = "stylized_sedan";
        public List<string> ownedCarIds = new List<string> { "stylized_sedan" };
        public List<CarProgress> carProgress = new List<CarProgress>();
    }

    [Serializable]
    public class CarProgress
    {
        public string carId;
        public int engineLevel;
        public int nitroLevel;
        public int armorLevel;
        public int handlingLevel;
        public string paintColorHex;
    }

    /// <summary>
    /// JSON save stored in PlayerPrefs (works in the Editor, desktop builds and WebGL/IndexedDB).
    /// </summary>
    public static class SaveSystem
    {
        private const string Key = "HighwayRacer_Save_v1";
        private static SaveData data;

        public static SaveData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        public static void Load()
        {
            data = null;
            if (PlayerPrefs.HasKey(Key))
            {
                try { data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key)); }
                catch (Exception e) { Debug.LogWarning("[SaveSystem] Save file was unreadable, starting fresh. " + e.Message); }
            }
            if (data == null) data = new SaveData();
            if (data.ownedCarIds == null) data.ownedCarIds = new List<string>();
            if (data.carProgress == null) data.carProgress = new List<CarProgress>();
        }

        public static void Save()
        {
            if (data == null) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public static CarProgress GetCarProgress(string carId)
        {
            var list = Data.carProgress;
            for (int i = 0; i < list.Count; i++)
                if (list[i].carId == carId) return list[i];
            var p = new CarProgress { carId = carId };
            list.Add(p);
            return p;
        }

        public static bool IsOwned(CarDefinition car)
        {
            if (car == null) return false;
            return car.price <= 0 || Data.ownedCarIds.Contains(car.carId);
        }

        public static void SetOwned(string carId)
        {
            if (!Data.ownedCarIds.Contains(carId)) Data.ownedCarIds.Add(carId);
        }

        /// <summary>Wipes all progress (handy from a debug menu).</summary>
        public static void DeleteAll()
        {
            PlayerPrefs.DeleteKey(Key);
            data = new SaveData();
            Save();
        }
    }
}
