using System.Collections.Generic;
using Fanus.Simulation;
using UnityEngine;

namespace Fanus.Game
{
    /// <summary>
    /// Placeholder interface drawn with IMGUI so the prototype needs no UI assets.
    /// The final interface (UI Toolkit, colors and shapes from the logo) replaces this.
    /// Everything is laid out on a 720-pixel-high virtual screen and scaled.
    /// </summary>
    public class FanusHud : MonoBehaviour
    {
        public FanusGame game;

        const float VirtualHeight = 720f;
        float scale = 1f;
        readonly List<Rect> panels = new List<Rect>();
        Vector2 fishScroll;

        GUIStyle panel, title, label, small, button, toast;
        Texture2D panelTex, toastTex, buttonTex, buttonHoverTex;

        static readonly Color Good = new Color(0.55f, 1f, 0.65f);
        static readonly Color Bad = new Color(1f, 0.55f, 0.45f);

        /// <summary>True when a screen point (pixels, origin bottom-left) is over a HUD panel.</summary>
        public bool IsOverUi(Vector2 screenPos)
        {
            var p = new Vector2(screenPos.x / scale, (Screen.height - screenPos.y) / scale);
            if (game != null && game.AwaySummary != null) return true;
            foreach (var r in panels) if (r.Contains(p)) return true;
            return false;
        }

        void BuildStyles()
        {
            if (panel != null) return;
            // Colors taken from the logo: deep purple panels, water-blue accents.
            panelTex = Solid(new Color(0.24f, 0.13f, 0.38f, 0.82f));
            toastTex = Solid(new Color(0.12f, 0.45f, 0.70f, 0.92f));
            buttonTex = Solid(new Color(0.62f, 0.40f, 0.86f, 0.95f));
            buttonHoverTex = Solid(new Color(0.72f, 0.52f, 0.94f, 1f));

            panel = new GUIStyle(GUI.skin.box) { padding = new RectOffset(14, 14, 12, 12) };
            panel.normal.background = panelTex;

            title = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold };
            title.normal.textColor = new Color(0.95f, 0.86f, 1f);

            label = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true };
            label.normal.textColor = Color.white;
            label.richText = true;

            small = new GUIStyle(label) { fontSize = 14 };
            small.normal.textColor = new Color(0.85f, 0.85f, 0.95f);

            button = new GUIStyle(GUI.skin.button) { fontSize = 16, fixedHeight = 36 };
            button.normal.background = buttonTex;
            button.hover.background = buttonHoverTex;
            button.active.background = buttonHoverTex;
            button.normal.textColor = button.hover.textColor = button.active.textColor = Color.white;

            toast = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, padding = new RectOffset(16, 16, 8, 8) };
            toast.normal.background = toastTex;
        }

        static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        void OnGUI()
        {
            if (game == null || game.Tank == null) return;
            BuildStyles();
            scale = Screen.height / VirtualHeight;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1));
            float vw = Screen.width / scale;
            panels.Clear();

            DrawTankPanel();
            DrawFishPanel(vw);
            DrawToasts(vw);
            DrawHint(vw);
            DrawAwaySummary(vw);
        }

        void DrawTankPanel()
        {
            var tank = game.Tank;
            var w = tank.water;
            var eq = tank.equipment;
            var r = new Rect(12, 12, 290, 470);
            panels.Add(r);
            GUILayout.BeginArea(r, panel);

            GUILayout.Label("Fanus", title);
            var dn = game.DayNight;
            string clock = dn != null ? string.Format("{0:00}:{1:00}", (int)dn.HourOfDay, (int)((dn.HourOfDay % 1f) * 60f)) : "";
            GUILayout.Label(clock + (dn != null && dn.IsNight ? "  ·  Gece" : "  ·  Gündüz"), small);

            GUILayout.Space(6);
            Stat("Sıcaklık", w.temperatureC.ToString("0.0") + " °C", w.temperatureC >= GuppyRules.MinTempC && w.temperatureC <= GuppyRules.MaxTempC);
            Stat("pH", w.ph.ToString("0.0"), w.ph >= GuppyRules.MinPh && w.ph <= GuppyRules.MaxPh);
            Stat("Oksijen", "%" + w.oxygenPct.ToString("0"), w.oxygenPct >= GuppyRules.MinOxygenPct);
            Stat("Kirlilik", "%" + w.pollution.ToString("0"), w.pollution <= GuppyRules.MaxPollution);
            Stat("Suda yem", tank.food.ToString("0"), true);

            GUILayout.Space(8);
            if (GUILayout.Button("Filtre: " + OnOff(eq.filterOn), button)) eq.filterOn = !eq.filterOn;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Isıtıcı: " + OnOff(eq.heaterOn) + "  " + eq.heaterTargetC.ToString("0") + "°", button)) eq.heaterOn = !eq.heaterOn;
            if (GUILayout.Button("-", button, GUILayout.Width(34))) eq.heaterTargetC = System.Math.Max(18, eq.heaterTargetC - 1);
            if (GUILayout.Button("+", button, GUILayout.Width(34))) eq.heaterTargetC = System.Math.Min(32, eq.heaterTargetC + 1);
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Hava motoru: " + OnOff(eq.airPumpOn), button)) eq.airPumpOn = !eq.airPumpOn;
            if (GUILayout.Button("Suyu temizle", button))
            {
                Simulator.CleanWater(tank);
                game.AddToast("Suyun bir kısmı değiştirildi.");
            }

            GUILayout.Space(8);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Hız x" + game.TimeScale.ToString("0"), button)) game.CycleTimeScale();
            if (GUILayout.Button("Baştan başla", button)) game.ResetTank();
            GUILayout.EndHorizontal();
            GUILayout.Label("Hız ayarı yalnızca test içindir.", small);

            GUILayout.EndArea();
        }

        void DrawFishPanel(float vw)
        {
            var tank = game.Tank;
            var r = new Rect(vw - 312, 12, 300, 470);
            panels.Add(r);
            GUILayout.BeginArea(r, panel);
            GUILayout.Label("Balıklar " + tank.LivingCount() + "/" + tank.capacity, title);
            fishScroll = GUILayout.BeginScrollView(fishScroll);
            foreach (var f in tank.fish)
            {
                string color = Genetics.DisplayName(Genetics.Phenotype(f));
                string sex = f.sex == Sex.Erkek ? "Erkek" : "Dişi";
                bool selected = f.id == game.SelectedFishId;
                string head = (selected ? "<b>> " : "<b>") + f.name + "</b>  <size=14>" + sex + ", " + color + ", " + Texts.Stage(f) + "</size>";
                GUILayout.Label(head, label);
                if (!f.alive)
                {
                    GUILayout.Label("<color=#ff9c8c>Öldü (" + f.causeOfDeath + "). Çıkarmak için balığa dokun.</color>", small);
                }
                else
                {
                    string line = Colored("Tokluk %" + f.satiety.ToString("0"), f.satiety >= GuppyRules.HungryThreshold) +
                                  "   " + Colored("Sağlık %" + f.health.ToString("0"), f.health >= 50);
                    if (f.IsPregnant) line += "   Gebe, " + Texts.Duration(f.pregnancyHoursLeft) + " kaldı";
                    GUILayout.Label(line, small);
                }
                GUILayout.Space(6);
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void DrawToasts(float vw)
        {
            float y = 14;
            foreach (var t in game.Toasts)
            {
                var r = new Rect(vw / 2 - 260, y, 520, 40);
                GUI.Label(r, t.text, toast);
                y += 46;
            }
        }

        void DrawHint(float vw)
        {
            var r = new Rect(vw / 2 - 330, VirtualHeight - 44, 660, 32);
            GUI.Label(r, "Yem atmak için suyun üstüne dokun  ·  Döndür: sürükle  ·  Yakınlaş: iki parmak", toast);
        }

        void DrawAwaySummary(float vw)
        {
            if (game.AwaySummary == null) return;
            var r = new Rect(vw / 2 - 280, VirtualHeight / 2 - 120, 560, 240);
            GUILayout.BeginArea(r, panel);
            GUILayout.Label("Fanus", title);
            GUILayout.Label(game.AwaySummary, label);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Tamam", button)) game.AwaySummary = null;
            GUILayout.EndArea();
        }

        void Stat(string name, string value, bool ok)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(name, label, GUILayout.Width(120));
            GUILayout.Label(Colored(value, ok), label);
            GUILayout.EndHorizontal();
        }

        static string Colored(string text, bool ok)
        {
            return "<color=#" + ColorUtility.ToHtmlStringRGB(ok ? Good : Bad) + ">" + text + "</color>";
        }

        static string OnOff(bool on)
        {
            return on ? "Açık" : "Kapalı";
        }
    }
}
