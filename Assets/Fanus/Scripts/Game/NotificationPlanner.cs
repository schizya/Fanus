using System;
using Fanus.Simulation;
using UnityEngine;

namespace Fanus.Game
{
    /// <summary>
    /// Works out when to remind the player (hungry fish, a birth) when the game goes to the background.
    /// For now it only logs the times. Next step: send them to the device with the
    /// Mobile Notifications package (com.unity.mobile.notifications).
    /// </summary>
    public static class NotificationPlanner
    {
        public struct Planned
        {
            public DateTime atLocal;
            public string title;
            public string body;
        }

        public static Planned[] Plan(TankState tank)
        {
            var list = new System.Collections.Generic.List<Planned>();
            var now = DateTime.Now;

            double hungry = Simulator.HoursUntilHungry(tank);
            if (hungry >= 0)
            {
                list.Add(new Planned
                {
                    atLocal = QuietHours(now.AddHours(Math.Max(0.25, hungry))),
                    title = "Balıkların acıktı",
                    body = "Lepisteslerin yem bekliyor. Biraz yem atmaya ne dersin?",
                });
            }

            double birth = Simulator.HoursUntilNextBirth(tank);
            if (birth >= 0)
            {
                list.Add(new Planned
                {
                    atLocal = QuietHours(now.AddHours(birth)),
                    title = "Yavrular geliyor",
                    body = "Lepistesin doğurmak üzere. Yavruları görmek için uğra!",
                });
            }
            return list.ToArray();
        }

        public static void ScheduleAll(TankState tank)
        {
            foreach (var p in Plan(tank))
                Debug.Log(string.Format("Fanus bildirim planı: {0:dd.MM HH:mm} - {1}: {2}", p.atLocal, p.title, p.body));
        }

        /// <summary>No notifications between 22:00 and 09:00; they move to 09:00.</summary>
        static DateTime QuietHours(DateTime t)
        {
            if (t.Hour >= 22) return t.Date.AddDays(1).AddHours(9);
            if (t.Hour < 9) return t.Date.AddHours(9);
            return t;
        }
    }
}
