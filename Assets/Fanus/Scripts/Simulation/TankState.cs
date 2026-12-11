using System;
using System.Collections.Generic;

namespace Fanus.Simulation
{
    public enum Species
    {
        Lepistes = 0,
    }

    public enum Sex
    {
        Erkek = 0,
        Disi = 1,
    }

    public enum LifeStage
    {
        Yavru = 0,
        Genc = 1,
        Yetiskin = 2,
        Yasli = 3,
    }

    /// <summary>
    /// Color alleles. Lower value = more dominant. Altin and Albino are recessive:
    /// they only show when the fish carries two copies.
    /// </summary>
    public enum ColorAllele
    {
        Gri = 0,
        Turuncu = 1,
        Mavi = 2,
        Kirmizi = 3,
        Altin = 4,
        Albino = 5,
    }

    [Serializable]
    public class FishState
    {
        public int id;
        public string name;
        public Species species;
        public Sex sex;
        public double ageHours;
        /// <summary>0 = starving, 100 = full.</summary>
        public double satiety = 80;
        /// <summary>0 = dead, 100 = perfect.</summary>
        public double health = 100;
        /// <summary>Hours spent with satiety at 0.</summary>
        public double starvingHours;
        public bool alive = true;
        public string causeOfDeath;
        public ColorAllele colorA;
        public ColorAllele colorB;
        /// <summary>Hours left until birth; negative when not pregnant.</summary>
        public double pregnancyHoursLeft = -1;
        public int fatherId = -1;

        public bool IsPregnant { get { return pregnancyHoursLeft >= 0; } }
    }

    [Serializable]
    public class WaterState
    {
        public double temperatureC = 25;
        public double ph = 7.2;
        /// <summary>Dissolved oxygen as percent of saturation.</summary>
        public double oxygenPct = 90;
        /// <summary>Ammonia and waste, 0 = clean, 100 = toxic.</summary>
        public double pollution = 5;
    }

    [Serializable]
    public class EquipmentState
    {
        public bool filterOn = true;
        public bool heaterOn = true;
        public double heaterTargetC = 25;
        public bool airPumpOn = true;
    }

    [Serializable]
    public class TankState
    {
        public int version = 1;
        public string tankSize = "kucuk";
        public int capacity = 12;
        public double roomTemperatureC = 21;
        public double simTimeHours;
        /// <summary>Food units floating or lying in the tank.</summary>
        public double food;
        public WaterState water = new WaterState();
        public EquipmentState equipment = new EquipmentState();
        public List<FishState> fish = new List<FishState>();
        public int nextFishId = 1;
        public ulong rngState = 0x9E3779B97F4A7C15UL;

        public int LivingCount()
        {
            int n = 0;
            for (int i = 0; i < fish.Count; i++) if (fish[i].alive) n++;
            return n;
        }

        public FishState Find(int id)
        {
            for (int i = 0; i < fish.Count; i++) if (fish[i].id == id) return fish[i];
            return null;
        }
    }
}
