using System.Collections.Generic;
using UnityEngine;

namespace HighwayRacer
{
    /// <summary>All playable cars in garage order.</summary>
    [CreateAssetMenu(menuName = "Highway Racer/Car Catalog", fileName = "CarCatalog")]
    public class CarCatalog : ScriptableObject
    {
        public List<CarDefinition> cars = new List<CarDefinition>();
        public string defaultCarId = "stylized_sedan";

        /// <summary>Reference maxima for the garage stat bars and HUD gauge lengths.</summary>
        public float refTopSpeed = 330f;
        public float refAcceleration = 17f;
        public float refHandling = 17f;
        public float refHealth = 200f;
        public float refNitroSeconds = 9f;

        public CarDefinition Find(string id)
        {
            foreach (var c in cars) if (c != null && c.carId == id) return c;
            return null;
        }

        public int IndexOf(string id)
        {
            for (int i = 0; i < cars.Count; i++) if (cars[i] != null && cars[i].carId == id) return i;
            return -1;
        }

        public CarDefinition Default => Find(defaultCarId) ?? (cars.Count > 0 ? cars[0] : null);
    }
}
