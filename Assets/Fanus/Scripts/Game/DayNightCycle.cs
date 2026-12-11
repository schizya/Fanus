using System;
using UnityEngine;

namespace Fanus.Game
{
    /// <summary>
    /// Day and night follow the device's local clock. The tank lamp is on from 08:00 to 22:00,
    /// like a real aquarium timer. Seasons will hook in here later.
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        public TankScene scene;
        public Camera cam;
        /// <summary>For testing: shifts the clock by this many hours.</summary>
        public float hourOffset;

        public bool IsNight { get; private set; }
        public float HourOfDay { get; private set; }

        const float LampOnHour = 8f;
        const float LampOffHour = 22f;

        void Update()
        {
            var now = DateTime.Now;
            float hour = (now.Hour + now.Minute / 60f + now.Second / 3600f + hourOffset) % 24f;
            if (hour < 0) hour += 24f;
            HourOfDay = hour;

            // Sun: 0 at night, peak at 13:00.
            float sun = Mathf.Clamp01(Mathf.Sin((hour - 6.5f) / 13f * Mathf.PI));
            bool lampOn = hour >= LampOnHour && hour < LampOffHour;
            IsNight = !lampOn;

            if (scene == null) return;

            scene.sun.intensity = Mathf.Lerp(0.05f, 1.0f, sun);
            scene.sun.color = Color.Lerp(new Color(0.45f, 0.55f, 0.85f), new Color(1f, 0.95f, 0.86f), sun);
            scene.sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(15f, 55f, sun), -35f + (hour - 12f) * 6f, 0);

            float lampTarget = lampOn ? 2.2f : 0.15f;
            scene.tankLamp.intensity = Mathf.Lerp(scene.tankLamp.intensity, lampTarget, Time.deltaTime * 2f);
            scene.tankLamp.color = lampOn ? new Color(0.9f, 0.97f, 1f) : new Color(0.35f, 0.45f, 1f);
            MaterialFactory.SetEmission(scene.lampMaterial, lampOn ? new Color(0.8f, 0.9f, 1f) * 0.6f : Color.black);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.08f, 0.1f, 0.18f), new Color(0.62f, 0.68f, 0.75f), sun);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.05f, 0.06f, 0.1f), new Color(0.5f, 0.5f, 0.5f), sun);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.03f, 0.03f, 0.05f), new Color(0.3f, 0.26f, 0.22f), sun);

            if (cam != null) cam.backgroundColor = Color.Lerp(new Color(0.04f, 0.05f, 0.09f), new Color(0.78f, 0.82f, 0.86f), sun);
        }
    }
}
