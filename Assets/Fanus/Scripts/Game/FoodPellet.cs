using UnityEngine;

namespace Fanus.Game
{
    /// <summary>A food flake that floats briefly, then sinks to the sand.</summary>
    public class FoodPellet : MonoBehaviour
    {
        public bool Eaten { get; private set; }
        public bool OnBottom { get; private set; }
        public float SpawnTime { get; private set; }

        float floatTime;
        float drift;

        static Material sharedMaterial;

        public static FoodPellet Spawn(Transform parent, Vector3 position)
        {
            if (sharedMaterial == null) sharedMaterial = MaterialFactory.Lit(new Color(0.72f, 0.42f, 0.18f), 0.2f);
            var go = MaterialFactory.Primitive(PrimitiveType.Sphere, "Yem", parent, sharedMaterial);
            go.transform.position = position;
            go.transform.localScale = new Vector3(0.022f, 0.008f, 0.02f);
            go.transform.rotation = Random.rotation;
            var pellet = go.AddComponent<FoodPellet>();
            pellet.SpawnTime = Time.time;
            pellet.floatTime = Random.Range(0.6f, 1.8f);
            pellet.drift = Random.Range(0f, 10f);
            return pellet;
        }

        public void MarkEaten()
        {
            Eaten = true;
            Destroy(gameObject);
        }

        void Update()
        {
            if (OnBottom) return;
            var p = transform.position;
            if (Time.time - SpawnTime > floatTime)
            {
                float t = Time.time + drift;
                p.y -= 0.07f * Time.deltaTime;
                p.x += Mathf.Sin(t * 1.3f) * 0.01f * Time.deltaTime;
                p.z += Mathf.Cos(t * 1.1f) * 0.01f * Time.deltaTime;
                transform.Rotate(30f * Time.deltaTime, 45f * Time.deltaTime, 0);
            }
            float bottom = TankLayout.SandTop + 0.012f;
            if (p.y <= bottom)
            {
                p.y = bottom;
                OnBottom = true;
            }
            transform.position = p;
        }
    }
}
