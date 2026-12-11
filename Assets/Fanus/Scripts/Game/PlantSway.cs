using UnityEngine;

namespace Fanus.Game
{
    /// <summary>Slow sway of a plant in the water current.</summary>
    public class PlantSway : MonoBehaviour
    {
        public float phase;
        public float amplitude = 4f;
        public float speed = 0.7f;

        void Update()
        {
            float t = Time.time * speed + phase;
            transform.localRotation = Quaternion.Euler(Mathf.Sin(t) * amplitude, 0, Mathf.Sin(t * 0.73f + 1.3f) * amplitude * 0.7f);
        }
    }
}
