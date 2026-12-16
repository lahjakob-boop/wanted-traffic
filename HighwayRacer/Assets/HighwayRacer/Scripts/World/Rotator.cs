using UnityEngine;

namespace HighwayRacer
{
    /// <summary>Spins a transform around a local axis (wind turbine blades, signs).</summary>
    public class Rotator : MonoBehaviour
    {
        public Vector3 axis = Vector3.forward;
        public float degreesPerSecond = 40f;
        private float speed;

        private void OnEnable()
        {
            transform.localRotation *= Quaternion.AngleAxis(Random.Range(0f, 360f), axis);
            speed = degreesPerSecond * Random.Range(0.8f, 1.2f);
        }

        private void Update()
        {
            transform.localRotation *= Quaternion.AngleAxis(speed * Time.deltaTime, axis);
        }
    }
}
