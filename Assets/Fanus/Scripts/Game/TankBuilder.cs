using UnityEngine;

namespace Fanus.Game
{
    /// <summary>
    /// Sizes of the small starter tank in world units (1 unit is about 30 cm).
    /// </summary>
    public static class TankLayout
    {
        public const float Width = 2.0f;
        public const float Height = 1.25f;
        public const float Depth = 1.0f;
        public const float Glass = 0.02f;
        public const float SandTop = 0.12f;
        public const float WaterTop = 1.12f;

        public static Vector3 Center { get { return new Vector3(0f, Height * 0.5f, 0f); } }

        /// <summary>Volume the fish may swim in, with a margin from glass, sand and surface.</summary>
        public static Bounds SwimBounds
        {
            get
            {
                var min = new Vector3(-Width / 2 + 0.12f, SandTop + 0.08f, -Depth / 2 + 0.1f);
                var max = new Vector3(Width / 2 - 0.12f, WaterTop - 0.06f, Depth / 2 - 0.1f);
                var b = new Bounds();
                b.SetMinMax(min, max);
                return b;
            }
        }
    }

    /// <summary>References to the parts of the built scene that other components animate.</summary>
    public class TankScene
    {
        public Transform root;
        public Light sun;
        public Light tankLamp;
        public Material lampMaterial;
        public Material heaterMaterial;
        public ParticleSystem bubbles;
        public Material waterMaterial;
    }

    /// <summary>
    /// Builds the room, the table and the aquarium from primitives. This is placeholder art:
    /// it lets us test camera, scale, lighting and fish behaviour before the real 3D models exist.
    /// </summary>
    public static class TankBuilder
    {
        public static TankScene Build()
        {
            var scene = new TankScene();
            var root = new GameObject("Fanus Dunyasi").transform;
            scene.root = root;

            BuildRoom(root);
            BuildTank(root, scene);
            BuildDecor(root);
            BuildEquipment(root, scene);
            BuildLights(root, scene);
            return scene;
        }

        static void BuildRoom(Transform root)
        {
            var floorMat = MaterialFactory.Lit(new Color(0.55f, 0.40f, 0.28f), 0.25f);
            var wallMat = MaterialFactory.Lit(new Color(0.86f, 0.84f, 0.80f), 0.05f);
            var cabinetMat = MaterialFactory.Lit(new Color(0.20f, 0.17f, 0.15f), 0.45f);

            var floor = MaterialFactory.Primitive(PrimitiveType.Cube, "Zemin", root, floorMat);
            floor.transform.localPosition = new Vector3(0, -1.05f, 0);
            floor.transform.localScale = new Vector3(14, 0.1f, 10);

            var wall = MaterialFactory.Primitive(PrimitiveType.Cube, "Duvar", root, wallMat);
            wall.transform.localPosition = new Vector3(0, 1.5f, 1.6f);
            wall.transform.localScale = new Vector3(14, 5.2f, 0.1f);

            var cabinet = MaterialFactory.Primitive(PrimitiveType.Cube, "Dolap", root, cabinetMat);
            cabinet.transform.localPosition = new Vector3(0, -0.52f, 0);
            cabinet.transform.localScale = new Vector3(TankLayout.Width + 0.2f, 1.0f, TankLayout.Depth + 0.2f);
        }

        static void BuildTank(Transform root, TankScene scene)
        {
            float w = TankLayout.Width, h = TankLayout.Height, d = TankLayout.Depth, g = TankLayout.Glass;
            var glassMat = MaterialFactory.Transparent(new Color(0.85f, 0.95f, 1f, 0.10f), 0.97f);
            var rimMat = MaterialFactory.Lit(new Color(0.06f, 0.06f, 0.07f), 0.6f);
            var sandMat = MaterialFactory.Lit(new Color(0.83f, 0.74f, 0.56f), 0.12f);
            scene.waterMaterial = MaterialFactory.Transparent(new Color(0.30f, 0.62f, 0.78f, 0.16f), 0.95f);
            var surfaceMat = MaterialFactory.Transparent(new Color(0.75f, 0.90f, 1f, 0.28f), 1f);

            var tank = new GameObject("Akvaryum").transform;
            tank.SetParent(root, false);

            // Glass: four walls and a floor, open at the top.
            Box(tank, "Cam On", glassMat, new Vector3(0, h / 2, -d / 2), new Vector3(w, h, g));
            Box(tank, "Cam Arka", glassMat, new Vector3(0, h / 2, d / 2), new Vector3(w, h, g));
            Box(tank, "Cam Sol", glassMat, new Vector3(-w / 2, h / 2, 0), new Vector3(g, h, d));
            Box(tank, "Cam Sag", glassMat, new Vector3(w / 2, h / 2, 0), new Vector3(g, h, d));
            Box(tank, "Cam Taban", glassMat, new Vector3(0, g / 2, 0), new Vector3(w, g, d));

            // Black frame on the top and bottom edges.
            float r = 0.035f;
            foreach (float y in new[] { r / 2, h - r / 2 })
            {
                Box(tank, "Cerceve", rimMat, new Vector3(0, y, -d / 2), new Vector3(w + r, r, r));
                Box(tank, "Cerceve", rimMat, new Vector3(0, y, d / 2), new Vector3(w + r, r, r));
                Box(tank, "Cerceve", rimMat, new Vector3(-w / 2, y, 0), new Vector3(r, r, d + r));
                Box(tank, "Cerceve", rimMat, new Vector3(w / 2, y, 0), new Vector3(r, r, d + r));
            }

            // Sand, gently higher at the back like a real aquascape.
            Box(tank, "Kum", sandMat, new Vector3(0, TankLayout.SandTop / 2, 0), new Vector3(w - 2 * g, TankLayout.SandTop, d - 2 * g));
            var slope = Box(tank, "Kum Egim", sandMat, new Vector3(0, TankLayout.SandTop, d / 4), new Vector3(w - 2 * g, 0.08f, d / 2 - g));
            slope.transform.localRotation = Quaternion.Euler(-6f, 0, 0);

            // Water volume and surface.
            float wh = TankLayout.WaterTop - TankLayout.SandTop;
            Box(tank, "Su", scene.waterMaterial, new Vector3(0, TankLayout.SandTop + wh / 2, 0), new Vector3(w - 2 * g - 0.002f, wh, d - 2 * g - 0.002f));
            var surface = MaterialFactory.Primitive(PrimitiveType.Quad, "Su Yuzeyi", tank, surfaceMat);
            surface.transform.localPosition = new Vector3(0, TankLayout.WaterTop, 0);
            surface.transform.localRotation = Quaternion.Euler(90, 0, 0);
            surface.transform.localScale = new Vector3(w - 2 * g, d - 2 * g, 1);
        }

        static void BuildDecor(Transform root)
        {
            var decor = new GameObject("Dekor").transform;
            decor.SetParent(root, false);

            var rockMat = MaterialFactory.Lit(new Color(0.45f, 0.44f, 0.42f), 0.3f);
            var darkRockMat = MaterialFactory.Lit(new Color(0.32f, 0.31f, 0.30f), 0.3f);
            Rock(decor, rockMat, new Vector3(-0.55f, 0.16f, 0.22f), new Vector3(0.38f, 0.24f, 0.28f), 20);
            Rock(decor, darkRockMat, new Vector3(-0.36f, 0.14f, 0.28f), new Vector3(0.22f, 0.16f, 0.18f), -35);
            Rock(decor, rockMat, new Vector3(0.62f, 0.15f, -0.18f), new Vector3(0.2f, 0.12f, 0.16f), 60);

            // Driftwood
            var woodMat = MaterialFactory.Lit(new Color(0.36f, 0.24f, 0.15f), 0.2f);
            var wood = MaterialFactory.Primitive(PrimitiveType.Capsule, "Kok", decor, woodMat);
            wood.transform.localPosition = new Vector3(0.25f, 0.22f, 0.28f);
            wood.transform.localRotation = Quaternion.Euler(0, 25, 70);
            wood.transform.localScale = new Vector3(0.07f, 0.42f, 0.07f);

            // Live plants (placeholder stems with leaves that sway).
            var leafA = MaterialFactory.Lit(new Color(0.20f, 0.55f, 0.22f), 0.4f);
            var leafB = MaterialFactory.Lit(new Color(0.32f, 0.66f, 0.25f), 0.4f);
            Plant(decor, leafA, new Vector3(-0.80f, TankLayout.SandTop, 0.32f), 7, 0.12f);
            Plant(decor, leafB, new Vector3(-0.70f, TankLayout.SandTop, 0.38f), 6, 0.11f);
            Plant(decor, leafA, new Vector3(0.78f, TankLayout.SandTop, 0.34f), 8, 0.115f);
            Plant(decor, leafB, new Vector3(0.66f, TankLayout.SandTop, 0.30f), 5, 0.12f);
            Plant(decor, leafB, new Vector3(-0.05f, TankLayout.SandTop, 0.36f), 6, 0.10f);
            Plant(decor, leafA, new Vector3(0.10f, TankLayout.SandTop, 0.40f), 7, 0.10f);
        }

        static void BuildEquipment(Transform root, TankScene scene)
        {
            var eq = new GameObject("Ekipman").transform;
            eq.SetParent(root, false);
            float w = TankLayout.Width, d = TankLayout.Depth;

            // Filter box hanging in the back right corner.
            var filterMat = MaterialFactory.Lit(new Color(0.12f, 0.12f, 0.13f), 0.5f);
            Box(eq, "Filtre", filterMat, new Vector3(w / 2 - 0.16f, TankLayout.WaterTop - 0.12f, d / 2 - 0.09f), new Vector3(0.18f, 0.34f, 0.1f));

            // Heater tube in the back left corner; glows while heating.
            scene.heaterMaterial = MaterialFactory.Lit(new Color(0.75f, 0.85f, 0.9f), 0.8f);
            var heater = MaterialFactory.Primitive(PrimitiveType.Cylinder, "Isitici", eq, scene.heaterMaterial);
            heater.transform.localPosition = new Vector3(-w / 2 + 0.1f, 0.62f, d / 2 - 0.08f);
            heater.transform.localScale = new Vector3(0.05f, 0.32f, 0.05f);

            // Air stone and bubbles.
            var stoneMat = MaterialFactory.Lit(new Color(0.25f, 0.3f, 0.35f), 0.2f);
            var stone = MaterialFactory.Primitive(PrimitiveType.Cylinder, "Hava Tasi", eq, stoneMat);
            var stonePos = new Vector3(-0.3f, TankLayout.SandTop + 0.02f, 0.3f);
            stone.transform.localPosition = stonePos;
            stone.transform.localScale = new Vector3(0.06f, 0.02f, 0.06f);
            scene.bubbles = Bubbles(eq, stonePos + Vector3.up * 0.03f);

            // Lamp cover on top of the tank.
            scene.lampMaterial = MaterialFactory.Lit(new Color(0.1f, 0.1f, 0.11f), 0.6f);
            Box(eq, "Lamba", scene.lampMaterial, new Vector3(0, TankLayout.Height + 0.03f, 0), new Vector3(w - 0.1f, 0.04f, 0.22f));
        }

        static void BuildLights(Transform root, TankScene scene)
        {
            var sunGo = new GameObject("Gunes");
            sunGo.transform.SetParent(root, false);
            sunGo.transform.localRotation = Quaternion.Euler(45, -35, 0);
            scene.sun = sunGo.AddComponent<Light>();
            scene.sun.type = LightType.Directional;
            scene.sun.shadows = LightShadows.Soft;

            var lampGo = new GameObject("Akvaryum Isigi");
            lampGo.transform.SetParent(root, false);
            lampGo.transform.localPosition = new Vector3(0, TankLayout.Height + 0.6f, 0);
            lampGo.transform.localRotation = Quaternion.Euler(90, 0, 0);
            scene.tankLamp = lampGo.AddComponent<Light>();
            scene.tankLamp.type = LightType.Spot;
            scene.tankLamp.spotAngle = 110;
            scene.tankLamp.range = 4;
            scene.tankLamp.color = new Color(0.9f, 0.97f, 1f);
            scene.tankLamp.shadows = LightShadows.Soft;
        }

        static GameObject Box(Transform parent, string name, Material m, Vector3 pos, Vector3 scale)
        {
            var go = MaterialFactory.Primitive(PrimitiveType.Cube, name, parent, m);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            return go;
        }

        static void Rock(Transform parent, Material m, Vector3 pos, Vector3 scale, float yaw)
        {
            var go = MaterialFactory.Primitive(PrimitiveType.Sphere, "Tas", parent, m);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(8, yaw, -5);
            go.transform.localScale = scale;
        }

        static void Plant(Transform parent, Material m, Vector3 basePos, int leaves, float leafLength)
        {
            var plant = new GameObject("Bitki").transform;
            plant.SetParent(parent, false);
            plant.localPosition = basePos;
            var sway = plant.gameObject.AddComponent<PlantSway>();
            sway.phase = basePos.x * 3.1f + basePos.z * 1.7f;

            for (int i = 0; i < leaves; i++)
            {
                float t = i / (float)leaves;
                var leaf = MaterialFactory.Primitive(PrimitiveType.Sphere, "Yaprak", plant, m);
                float height = leafLength * (3.5f + 3f * Mathf.Sin(i * 1.7f));
                float yaw = i * 137.5f;
                leaf.transform.localRotation = Quaternion.Euler(8 + 10 * t, yaw, 0);
                leaf.transform.localScale = new Vector3(0.035f, height, 0.012f);
                leaf.transform.localPosition = leaf.transform.localRotation * new Vector3(0, height / 2, 0);
            }
        }

        static ParticleSystem Bubbles(Transform parent, Vector3 pos)
        {
            var go = new GameObject("Kabarciklar");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            float rise = TankLayout.WaterTop - pos.y;
            var main = ps.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.28f, 0.36f);
            main.startLifetime = rise / 0.32f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.03f);
            main.maxParticles = 200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 22;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 4;
            shape.radius = 0.02f;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.05f;
            noise.frequency = 1.5f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            renderer.mesh = sphere.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(sphere);
            renderer.sharedMaterial = MaterialFactory.Transparent(new Color(0.9f, 0.97f, 1f, 0.45f), 1f);

            ps.Play();
            return ps;
        }
    }
}
