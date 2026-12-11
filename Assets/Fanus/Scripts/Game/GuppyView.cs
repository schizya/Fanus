using Fanus.Simulation;
using UnityEngine;

namespace Fanus.Game
{
    /// <summary>
    /// Shows one guppy from the simulation and moves it around the tank.
    /// The model is built from simple shapes until the real 3D model is ready.
    /// Movement is visual only; hunger, health and age always come from the simulation.
    /// </summary>
    public class GuppyView : MonoBehaviour
    {
        public int fishId;
        FanusGame game;

        Transform model;
        Transform tail;
        Renderer bodyRenderer;
        Renderer tailRenderer;
        ColorAllele shownColor = (ColorAllele)(-1);

        Vector3 wanderTarget;
        float retargetAt;
        float speed;
        float tailPhase;
        FoodPellet chasing;
        float deadTime;

        const float BaseSpeed = 0.22f;
        const float ChaseSpeed = 0.42f;
        const float TurnRate = 2.6f;

        public void Init(FanusGame owner, FishState fish, Vector3 position)
        {
            game = owner;
            fishId = fish.id;
            name = "Lepistes " + fish.id;
            transform.position = position;
            transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            BuildModel(fish);
            PickWanderTarget();
            var col = gameObject.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.09f;
            col.center = Vector3.zero;
        }

        void BuildModel(FishState fish)
        {
            model = new GameObject("Model").transform;
            model.SetParent(transform, false);

            bodyRenderer = MaterialFactory.Primitive(PrimitiveType.Sphere, "Govde", model, MaterialFactory.Lit(Color.gray, 0.75f)).GetComponent<Renderer>();
            bodyRenderer.transform.localScale = new Vector3(0.042f, 0.058f, 0.16f);

            tail = new GameObject("Kuyruk").transform;
            tail.SetParent(model, false);
            tail.localPosition = new Vector3(0, 0.003f, -0.068f);
            bool male = fish.sex == Sex.Erkek;
            var tailGo = new GameObject("KuyrukYuzgec");
            tailGo.transform.SetParent(tail, false);
            tailGo.AddComponent<MeshFilter>().sharedMesh = FanMesh(male ? 0.1f : 0.06f, male ? 38f : 26f);
            tailRenderer = tailGo.AddComponent<MeshRenderer>();
            tailRenderer.sharedMaterial = MaterialFactory.Lit(Color.white, 0.5f);

            var dorsal = new GameObject("SirtYuzgeci");
            dorsal.transform.SetParent(model, false);
            dorsal.AddComponent<MeshFilter>().sharedMesh = TriangleMesh(
                new Vector3(0, 0.022f, 0.015f), new Vector3(0, male ? 0.06f : 0.045f, -0.045f), new Vector3(0, 0.018f, -0.05f));
            dorsal.AddComponent<MeshRenderer>().sharedMaterial = tailRenderer.sharedMaterial;

            bool albino = Genetics.Phenotype(fish) == ColorAllele.Albino;
            var eyeMat = MaterialFactory.Lit(albino ? new Color(0.8f, 0.1f, 0.15f) : new Color(0.02f, 0.02f, 0.02f), 0.95f);
            foreach (float side in new[] { -1f, 1f })
            {
                var eye = MaterialFactory.Primitive(PrimitiveType.Sphere, "Goz", model, eyeMat);
                eye.transform.localPosition = new Vector3(0.017f * side, 0.012f, 0.052f);
                eye.transform.localScale = Vector3.one * 0.014f;
            }
            ApplyColors(fish);
        }

        void ApplyColors(FishState fish)
        {
            var shown = Genetics.Phenotype(fish);
            if (shown == shownColor) return;
            shownColor = shown;
            Color body, fin;
            FishPalette.For(shown, fish.sex, out body, out fin);
            bodyRenderer.sharedMaterial.color = body;
            if (bodyRenderer.sharedMaterial.HasProperty("_BaseColor")) bodyRenderer.sharedMaterial.SetColor("_BaseColor", body);
            tailRenderer.sharedMaterial.color = fin;
            if (tailRenderer.sharedMaterial.HasProperty("_BaseColor")) tailRenderer.sharedMaterial.SetColor("_BaseColor", fin);
        }

        void Update()
        {
            var fish = game != null ? game.Tank.Find(fishId) : null;
            if (fish == null) return;

            float size = (float)Simulator.SizeOf(fish);
            transform.localScale = Vector3.one * size;
            ApplyColors(fish);

            if (!fish.alive)
            {
                FloatDead();
                return;
            }

            var bounds = TankLayout.SwimBounds;
            float dt = Time.deltaTime;
            float healthFactor = Mathf.Lerp(0.45f, 1f, (float)fish.health / 100f);
            float nightFactor = game.DayNight != null && game.DayNight.IsNight ? 0.55f : 1f;

            // Hungry fish go for the nearest pellet.
            bool wantsFood = fish.satiety < GuppyRules.EatsWhenSatietyBelow;
            if (wantsFood && (chasing == null || chasing.Eaten)) chasing = game.NearestPellet(transform.position);
            if (!wantsFood) chasing = null;

            Vector3 target;
            float desiredSpeed;
            if (chasing != null)
            {
                target = chasing.transform.position;
                desiredSpeed = ChaseSpeed;
                if (Vector3.Distance(transform.position, target) < 0.05f * Mathf.Max(0.6f, size))
                {
                    game.TryEat(this, chasing);
                    chasing = null;
                }
            }
            else
            {
                if (Time.time > retargetAt || Vector3.Distance(transform.position, wanderTarget) < 0.08f) PickWanderTarget();
                target = wanderTarget;
                desiredSpeed = BaseSpeed * (0.7f + 0.3f * Mathf.PerlinNoise(fishId * 3.3f, Time.time * 0.4f));
            }
            desiredSpeed *= healthFactor * nightFactor;
            speed = Mathf.Lerp(speed, desiredSpeed, dt * 2f);

            // Steer towards the target, keeping mostly level like a real fish.
            Vector3 dir = target - transform.position;
            if (dir.sqrMagnitude > 1e-6f)
            {
                dir.y *= 0.6f;
                var want = Quaternion.LookRotation(dir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, want, dt * TurnRate);
            }
            Vector3 next = transform.position + transform.forward * speed * dt;
            transform.position = bounds.ClosestPoint(next);

            // Tail beat and a slight body wiggle, faster when swimming fast.
            tailPhase += dt * (6f + speed * 40f);
            tail.localRotation = Quaternion.Euler(0, Mathf.Sin(tailPhase) * (14f + speed * 40f), 0);
            model.localRotation = Quaternion.Euler(0, Mathf.Sin(tailPhase - 1.2f) * 3f, 0);
        }

        void FloatDead()
        {
            deadTime += Time.deltaTime;
            var pos = transform.position;
            pos.y = Mathf.MoveTowards(pos.y, TankLayout.WaterTop - 0.03f, Time.deltaTime * 0.05f);
            transform.position = pos;
            var belly = Quaternion.Euler(0, transform.eulerAngles.y, 180);
            transform.rotation = Quaternion.Slerp(transform.rotation, belly, Time.deltaTime * 0.8f);
            tail.localRotation = Quaternion.identity;
        }

        void PickWanderTarget()
        {
            var b = TankLayout.SwimBounds;
            // Guppies like the upper and middle water.
            wanderTarget = new Vector3(
                Random.Range(b.min.x, b.max.x),
                Mathf.Lerp(b.min.y, b.max.y, Mathf.Sqrt(Random.value)),
                Random.Range(b.min.z, b.max.z));
            retargetAt = Time.time + Random.Range(2.5f, 6f);
        }

        static Mesh FanMesh(float length, float halfAngleDeg)
        {
            const int segments = 8;
            var verts = new Vector3[segments + 2];
            verts[0] = Vector3.zero;
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.Lerp(-halfAngleDeg, halfAngleDeg, i / (float)segments) * Mathf.Deg2Rad;
                verts[i + 1] = new Vector3(0, Mathf.Sin(a) * length, -Mathf.Cos(a) * length);
            }
            var tris = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                tris[i * 6 + 0] = 0; tris[i * 6 + 1] = i + 1; tris[i * 6 + 2] = i + 2;
                tris[i * 6 + 3] = 0; tris[i * 6 + 4] = i + 2; tris[i * 6 + 5] = i + 1; // back face
            }
            var mesh = new Mesh { name = "Kuyruk" };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh TriangleMesh(Vector3 a, Vector3 b, Vector3 c)
        {
            var mesh = new Mesh { name = "Yuzgec" };
            mesh.vertices = new[] { a, b, c };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 1 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    public static class FishPalette
    {
        public static void For(ColorAllele shown, Sex sex, out Color body, out Color fin)
        {
            Color c;
            switch (shown)
            {
                case ColorAllele.Turuncu: c = new Color(1f, 0.48f, 0.1f); break;
                case ColorAllele.Mavi: c = new Color(0.12f, 0.42f, 1f); break;
                case ColorAllele.Kirmizi: c = new Color(0.88f, 0.08f, 0.14f); break;
                case ColorAllele.Altin: c = new Color(1f, 0.78f, 0.18f); break;
                case ColorAllele.Albino: c = new Color(1f, 0.86f, 0.84f); break;
                default: c = new Color(0.55f, 0.58f, 0.6f); break;
            }
            if (sex == Sex.Erkek)
            {
                // Males: silvery body with a hint of color, bright tail.
                body = Color.Lerp(new Color(0.78f, 0.8f, 0.8f), c, 0.35f);
                fin = c;
            }
            else
            {
                // Females: olive-grey body, pale tail tinted by the color.
                body = Color.Lerp(new Color(0.55f, 0.56f, 0.5f), c, shown == ColorAllele.Albino || shown == ColorAllele.Altin ? 0.7f : 0.15f);
                fin = Color.Lerp(new Color(0.75f, 0.76f, 0.72f), c, 0.45f);
            }
        }
    }
}
