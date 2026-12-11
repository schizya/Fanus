using System;
using System.Globalization;
using Fanus.Simulation;
using UnityEngine;

namespace Fanus.Game
{
    /// <summary>
    /// Prototype save: the tank as JSON in PlayerPrefs, plus the UTC time it was saved.
    /// In the real game this moves to the server, and the server clock decides how much time passed.
    /// </summary>
    public static class SaveStore
    {
        const string TankKey = "fanus.tank";
        const string TimeKey = "fanus.savedUtcTicks";

        /// <summary>Longest absence we simulate. Beyond this the tank "sleeps" (open design question).</summary>
        public const double MaxOfflineHours = 24 * 7;

        public static void Save(TankState tank)
        {
            PlayerPrefs.SetString(TankKey, JsonUtility.ToJson(tank));
            PlayerPrefs.SetString(TimeKey, DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }

        /// <summary>Loads the saved tank and how many hours passed since it was saved. Null when there is no save.</summary>
        public static TankState Load(out double hoursAway)
        {
            hoursAway = 0;
            if (!PlayerPrefs.HasKey(TankKey)) return null;
            TankState tank;
            try
            {
                tank = JsonUtility.FromJson<TankState>(PlayerPrefs.GetString(TankKey));
            }
            catch (Exception e)
            {
                Debug.LogWarning("Fanus: kayıt okunamadı, yeni akvaryum açılıyor. " + e.Message);
                return null;
            }
            if (tank == null || tank.fish == null) return null;

            long ticks;
            if (long.TryParse(PlayerPrefs.GetString(TimeKey, "0"), NumberStyles.Integer, CultureInfo.InvariantCulture, out ticks) && ticks > 0)
            {
                var away = DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc);
                hoursAway = Math.Max(0, Math.Min(MaxOfflineHours, away.TotalHours));
            }
            return tank;
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(TankKey);
            PlayerPrefs.DeleteKey(TimeKey);
            PlayerPrefs.Save();
        }
    }
}
