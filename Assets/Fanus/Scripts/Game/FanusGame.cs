using System;
using System.Collections.Generic;
using System.Text;
using Fanus.Simulation;
using UnityEngine;

namespace Fanus.Game
{
    /// <summary>
    /// Main controller of the prototype: owns the tank state, runs the simulation clock,
    /// keeps the 3D fish and food in step with it, handles taps and saving.
    /// </summary>
    public class FanusGame : MonoBehaviour
    {
        public TankState Tank { get; private set; }
        public DayNightCycle DayNight { get; private set; }
        public PlayerInput Input { get; private set; }
        public TankScene Scene { get; private set; }

        /// <summary>Game hours per real hour. 1 is real time; higher values are for testing.</summary>
        public float TimeScale { get; private set; }
        public static readonly float[] TimeScales = { 1f, 60f, 600f };

        public int SelectedFishId { get; set; }
        public string AwaySummary { get; set; }

        public struct Toast
        {
            public string text;
            public float until;
        }
        public readonly List<Toast> Toasts = new List<Toast>();

        Camera cam;
        Transform fishRoot;
        Transform foodRoot;
        readonly Dictionary<int, GuppyView> views = new Dictionary<int, GuppyView>();
        readonly List<FoodPellet> pellets = new List<FoodPellet>();
        float nextSaveAt;

        const int MaxVisiblePellets = 60;
        const float AutoSaveSeconds = 15f;

        public void Setup(Camera camera)
        {
            cam = camera;
            TimeScale = 1f;
            SelectedFishId = -1;

            Scene = TankBuilder.Build();
            fishRoot = new GameObject("Baliklar").transform;
            foodRoot = new GameObject("Yemler").transform;

            Input = gameObject.AddComponent<PlayerInput>();
            var orbit = cam.gameObject.GetComponent<OrbitCamera>();
            if (orbit == null) orbit = cam.gameObject.AddComponent<OrbitCamera>();
            orbit.input = Input;

            DayNight = gameObject.AddComponent<DayNightCycle>();
            DayNight.scene = Scene;
            DayNight.cam = cam;

            var hud = gameObject.AddComponent<FanusHud>();
            hud.game = this;
            Input.IsOverUi = hud.IsOverUi;

            LoadOrCreate();
        }

        void LoadOrCreate()
        {
            double hoursAway;
            var loaded = SaveStore.Load(out hoursAway);
            if (loaded == null)
            {
                Tank = Simulator.NewStarterTank((ulong)DateTime.UtcNow.Ticks);
                AwaySummary = "Fanus'a hoş geldin! İki lepistesin seni bekliyor: Mercan ve İnci.\n" +
                              "Yem atmak için suyun üstüne dokun. Onları tok ve suyu temiz tutarsan yavruları olur.";
            }
            else
            {
                Tank = loaded;
                if (hoursAway > 1.0 / 60.0)
                {
                    var events = Simulator.Advance(Tank, hoursAway, true);
                    AwaySummary = BuildAwaySummary(hoursAway, events);
                }
            }
            SyncViews();
            SyncPellets(true);
            nextSaveAt = Time.unscaledTime + AutoSaveSeconds;
        }

        public void ResetTank()
        {
            SaveStore.Clear();
            foreach (var v in views.Values) if (v != null) Destroy(v.gameObject);
            views.Clear();
            foreach (var p in pellets) if (p != null) Destroy(p.gameObject);
            pellets.Clear();
            Toasts.Clear();
            SelectedFishId = -1;
            LoadOrCreate();
        }

        public void CycleTimeScale()
        {
            int i = Array.IndexOf(TimeScales, TimeScale);
            TimeScale = TimeScales[(i + 1) % TimeScales.Length];
        }

        void Update()
        {
            if (Tank == null) return;

            // Simulation clock. While the game is open, fish only eat pellets they reach on screen;
            // at test speeds they also find food by themselves so the test is not limited by animation.
            double hours = Time.deltaTime * TimeScale / 3600.0;
            var events = Simulator.Advance(Tank, hours, TimeScale > 1f);
            foreach (var e in events) ShowEvent(e);

            SyncViews();
            SyncPellets(false);
            UpdateEquipmentVisuals();
            HandleTap();

            float now = Time.unscaledTime;
            Toasts.RemoveAll(t => t.until < now);
            if (now >= nextSaveAt)
            {
                SaveStore.Save(Tank);
                nextSaveAt = now + AutoSaveSeconds;
            }
        }

        void HandleTap()
        {
            if (!Input.Tapped || AwaySummary != null) return;
            var ray = cam.ScreenPointToRay(Input.TapPosition);

            // A fish first: select it, or take it out if it is dead.
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, 30f, ~0, QueryTriggerInteraction.Collide))
            {
                var view = hit.collider.GetComponent<GuppyView>();
                if (view != null)
                {
                    var fish = Tank.Find(view.fishId);
                    if (fish != null && !fish.alive)
                    {
                        Simulator.RemoveDead(Tank, fish.id);
                        AddToast(fish.name + " akvaryumdan çıkarıldı.");
                    }
                    else
                    {
                        SelectedFishId = view.fishId;
                    }
                    return;
                }
            }

            // Otherwise drop food where the ray meets the water surface.
            var surface = new Plane(Vector3.up, new Vector3(0, TankLayout.WaterTop, 0));
            float enter;
            if (!surface.Raycast(ray, out enter)) return;
            var p = ray.GetPoint(enter);
            var b = TankLayout.SwimBounds;
            if (p.x < b.min.x || p.x > b.max.x || p.z < b.min.z || p.z > b.max.z) return;
            if (pellets.Count >= MaxVisiblePellets) { AddToast("Suda yeterince yem var."); return; }

            Simulator.Feed(Tank, 1);
            var pellet = FoodPellet.Spawn(foodRoot, new Vector3(p.x, TankLayout.WaterTop - 0.01f, p.z));
            pellets.Add(pellet);
        }

        public FoodPellet NearestPellet(Vector3 from)
        {
            FoodPellet best = null;
            float bestD = float.MaxValue;
            foreach (var p in pellets)
            {
                if (p == null || p.Eaten) continue;
                float d = (p.transform.position - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = p; }
            }
            return best;
        }

        public void TryEat(GuppyView fishView, FoodPellet pellet)
        {
            if (pellet == null || pellet.Eaten) return;
            Simulator.EatPellet(Tank, fishView.fishId);
            pellets.Remove(pellet);
            pellet.MarkEaten();
        }

        /// <summary>Makes the number of pellets on screen match the food in the simulation.</summary>
        void SyncPellets(bool spawnMissing)
        {
            pellets.RemoveAll(p => p == null);
            int want = Mathf.Min(MaxVisiblePellets, (int)Math.Round(Tank.food));
            while (pellets.Count > want)
            {
                // Rotting food disappears from the bottom first.
                int idx = pellets.FindIndex(x => x.OnBottom);
                if (idx < 0) idx = 0;
                var victim = pellets[idx];
                pellets.RemoveAt(idx);
                Destroy(victim.gameObject);
            }
            if (!spawnMissing) return;
            var b = TankLayout.SwimBounds;
            while (pellets.Count < want)
            {
                var pos = new Vector3(UnityEngine.Random.Range(b.min.x, b.max.x), TankLayout.SandTop + 0.02f, UnityEngine.Random.Range(b.min.z, b.max.z));
                pellets.Add(FoodPellet.Spawn(foodRoot, pos));
            }
        }

        /// <summary>Creates a 3D fish for every fish in the tank and removes ones that are gone.</summary>
        void SyncViews()
        {
            foreach (var fish in Tank.fish)
            {
                if (views.ContainsKey(fish.id)) continue;
                var go = new GameObject();
                go.transform.SetParent(fishRoot, false);
                var view = go.AddComponent<GuppyView>();
                var b = TankLayout.SwimBounds;
                var pos = new Vector3(UnityEngine.Random.Range(b.min.x, b.max.x) * 0.6f, Mathf.Lerp(b.min.y, b.max.y, 0.6f), UnityEngine.Random.Range(b.min.z, b.max.z) * 0.6f);
                view.Init(this, fish, pos);
                views[fish.id] = view;
            }

            List<int> gone = null;
            foreach (var kv in views)
            {
                if (Tank.Find(kv.Key) != null) continue;
                if (gone == null) gone = new List<int>();
                gone.Add(kv.Key);
            }
            if (gone == null) return;
            foreach (int id in gone)
            {
                if (views[id] != null) Destroy(views[id].gameObject);
                views.Remove(id);
                if (SelectedFishId == id) SelectedFishId = -1;
            }
        }

        void UpdateEquipmentVisuals()
        {
            var eq = Tank.equipment;
            if (Scene.bubbles != null)
            {
                var emission = Scene.bubbles.emission;
                emission.enabled = eq.airPumpOn;
            }
            bool heating = eq.heaterOn && Tank.water.temperatureC < eq.heaterTargetC - 0.05;
            MaterialFactory.SetEmission(Scene.heaterMaterial, heating ? new Color(1f, 0.3f, 0.05f) * 0.8f : Color.black);
        }

        void ShowEvent(SimEvent e)
        {
            var fish = Tank.Find(e.fishId);
            string name = fish != null ? fish.name : "Bir balık";
            switch (e.type)
            {
                case SimEventType.Dogum: AddToast("Yeni yavru doğdu! Rengi: " + e.detail); break;
                case SimEventType.Gebe: AddToast(name + " yavru bekliyor!"); break;
                case SimEventType.Buyudu: AddToast(name + " artık " + Texts.Stage(fish)); break;
                case SimEventType.Acikti: AddToast(name + " acıktı."); break;
                case SimEventType.Hastalandi: AddToast(name + " hastalanıyor, suyu kontrol et."); break;
                case SimEventType.Oldu: AddToast(name + " öldü (" + e.detail + "). Dokunarak çıkarabilirsin."); break;
            }
        }

        public void AddToast(string text)
        {
            Toasts.Add(new Toast { text = text, until = Time.unscaledTime + 4.5f });
            if (Toasts.Count > 4) Toasts.RemoveAt(0);
        }

        static string BuildAwaySummary(double hours, List<SimEvent> events)
        {
            int born = 0, died = 0, grew = 0;
            var causes = new List<string>();
            foreach (var e in events)
            {
                if (e.type == SimEventType.Dogum) born++;
                else if (e.type == SimEventType.Buyudu) grew++;
                else if (e.type == SimEventType.Oldu) { died++; causes.Add(e.detail); }
            }
            var sb = new StringBuilder();
            sb.Append("Sen yokken ").Append(Texts.Duration(hours)).Append(" geçti.\n");
            if (born == 0 && died == 0 && grew == 0) sb.Append("Akvaryumda her şey sakindi.");
            if (born > 0) sb.Append(born).Append(" yavru doğdu. ");
            if (grew > 0) sb.Append(grew).Append(" kez büyüme oldu. ");
            if (died > 0) sb.Append(died).Append(" balık öldü (").Append(string.Join(", ", causes.ToArray())).Append(").");
            return sb.ToString();
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused || Tank == null) return;
            SaveStore.Save(Tank);
            NotificationPlanner.ScheduleAll(Tank);
        }

        void OnApplicationQuit()
        {
            if (Tank == null) return;
            SaveStore.Save(Tank);
            NotificationPlanner.ScheduleAll(Tank);
        }
    }

    public static class Texts
    {
        public static string Stage(FishState fish)
        {
            if (fish == null) return "";
            switch (Simulator.StageOf(fish))
            {
                case LifeStage.Yavru: return "yavru";
                case LifeStage.Genc: return "genç";
                case LifeStage.Yetiskin: return "yetişkin";
                default: return "yaşlı";
            }
        }

        public static string Duration(double hours)
        {
            if (hours < 1) return Math.Max(1, (int)Math.Round(hours * 60)) + " dakika";
            if (hours < 48) return ((int)Math.Floor(hours)) + " saat";
            return ((int)Math.Floor(hours / 24)) + " gün";
        }
    }
}
