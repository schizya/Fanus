using System;
using System.Collections.Generic;

namespace Fanus.Simulation
{
    public enum SimEventType
    {
        Dogum,          // fry born
        Buyudu,         // reached a new life stage
        Gebe,           // became pregnant
        Acikti,         // dropped under the hungry threshold
        Hastalandi,     // health fell under 50
        Oldu,           // died
    }

    [Serializable]
    public struct SimEvent
    {
        public SimEventType type;
        public int fishId;
        public double atHours;
        public string detail;

        public SimEvent(SimEventType type, int fishId, double atHours, string detail)
        {
            this.type = type;
            this.fishId = fishId;
            this.atHours = atHours;
            this.detail = detail;
        }
    }

    /// <summary>
    /// The rules of the tank, with no Unity dependency. The same code runs in the client
    /// (live preview and offline catch-up) and, later, on the server as the source of truth.
    /// Time always advances in fixed steps so the result does not depend on frame rate.
    /// </summary>
    public static class Simulator
    {
        public const double StepHours = 1.0 / 12.0; // 5 minutes

        /// <summary>Creates the starter tank: one male and one female guppy.</summary>
        public static TankState NewStarterTank(ulong seed)
        {
            var tank = new TankState();
            tank.rngState = seed == 0 ? 0x9E3779B97F4A7C15UL : seed;
            var male = AddFish(tank, Sex.Erkek, GuppyRules.AdultAtHours, ColorAllele.Turuncu, ColorAllele.Mavi);
            male.name = "Mercan";
            var female = AddFish(tank, Sex.Disi, GuppyRules.AdultAtHours, ColorAllele.Gri, ColorAllele.Altin);
            female.name = "İnci";
            tank.food = 2;
            return tank;
        }

        public static FishState AddFish(TankState tank, Sex sex, double ageHours, ColorAllele a, ColorAllele b)
        {
            var fish = new FishState
            {
                id = tank.nextFishId++,
                species = Species.Lepistes,
                sex = sex,
                ageHours = ageHours,
                colorA = a,
                colorB = b,
            };
            fish.name = "Lepistes " + fish.id;
            tank.fish.Add(fish);
            return fish;
        }

        public static LifeStage StageOf(FishState fish)
        {
            if (fish.ageHours >= GuppyRules.ElderAtHours) return LifeStage.Yasli;
            if (fish.ageHours >= GuppyRules.AdultAtHours) return LifeStage.Yetiskin;
            if (fish.ageHours >= GuppyRules.JuvenileAtHours) return LifeStage.Genc;
            return LifeStage.Yavru;
        }

        /// <summary>Body length scale: 0.35 for newborn fry, 1.0 for adults.</summary>
        public static double SizeOf(FishState fish)
        {
            double t = Math.Min(1.0, fish.ageHours / GuppyRules.AdultAtHours);
            double size = 0.35 + 0.65 * t;
            if (fish.sex == Sex.Disi) size *= 1.15; // female guppies are larger
            return size;
        }

        /// <summary>Drops food into the tank (one unit per pellet).</summary>
        public static void Feed(TankState tank, int pellets)
        {
            if (pellets > 0) tank.food += pellets;
        }

        /// <summary>A fish eats one pellet it reached on screen. Returns false if no food is left.</summary>
        public static bool EatPellet(TankState tank, int fishId)
        {
            var fish = tank.Find(fishId);
            if (fish == null || !fish.alive || tank.food < 1) return false;
            tank.food -= 1;
            fish.satiety = Math.Min(100, fish.satiety + GuppyRules.SatietyPerFood);
            fish.starvingHours = 0;
            return true;
        }

        /// <summary>Partial water change: removes most pollution and leftover food, with a small temperature shock.</summary>
        public static void CleanWater(TankState tank)
        {
            tank.water.pollution *= WaterRules.CleaningKeepsPollution;
            tank.food = 0;
            double toward = tank.roomTemperatureC;
            double shock = Math.Min(WaterRules.CleaningTemperatureShockC, Math.Abs(tank.water.temperatureC - toward));
            tank.water.temperatureC += tank.water.temperatureC > toward ? -shock : shock;
        }

        /// <summary>Takes a dead fish out of the tank so it stops polluting the water.</summary>
        public static bool RemoveDead(TankState tank, int fishId)
        {
            var fish = tank.Find(fishId);
            if (fish == null || fish.alive) return false;
            tank.fish.Remove(fish);
            return true;
        }

        /// <summary>
        /// Advances the tank by <paramref name="hours"/> in fixed steps.
        /// autoEat = true lets hungry fish find food by themselves (used while the player is away);
        /// while the game is open the fish eat pellets on screen through EatPellet instead.
        /// </summary>
        public static List<SimEvent> Advance(TankState tank, double hours, bool autoEat)
        {
            var events = new List<SimEvent>();
            if (hours <= 0) return events;

            double remaining = hours;
            while (remaining > 1e-9)
            {
                double dt = Math.Min(StepHours, remaining);
                Step(tank, dt, autoEat, events);
                remaining -= dt;
            }
            return events;
        }

        static void Step(TankState tank, double dt, bool autoEat, List<SimEvent> events)
        {
            tank.simTimeHours += dt;
            UpdateWater(tank, dt);

            // Iterate over a snapshot: births add fish during the loop.
            int count = tank.fish.Count;
            for (int i = 0; i < count; i++)
            {
                var fish = tank.fish[i];
                if (!fish.alive) continue;
                UpdateFish(tank, fish, dt, autoEat, events);
            }
        }

        static void UpdateWater(TankState tank, double dt)
        {
            var w = tank.water;
            var eq = tank.equipment;

            // Temperature drifts to the heater target, or to the room when the heater is off.
            double targetTemp = eq.heaterOn ? Math.Max(eq.heaterTargetC, tank.roomTemperatureC) : tank.roomTemperatureC;
            w.temperatureC += (targetTemp - w.temperatureC) * Approach(WaterRules.TemperatureApproachPerHour, dt);

            // Pollution from fish, dead bodies and rotting food; the filter removes it.
            double load = 0;
            for (int i = 0; i < tank.fish.Count; i++)
            {
                var f = tank.fish[i];
                if (!f.alive) load += WaterRules.PollutionPerDeadFishPerHour;
                else if (StageOf(f) == LifeStage.Yavru) load += WaterRules.PollutionPerFryPerHour;
                else load += WaterRules.PollutionPerFishPerHour;
            }
            double rotten = tank.food * Approach(WaterRules.FoodDecayPerHour, dt);
            tank.food -= rotten;
            w.pollution += load * dt + rotten * WaterRules.PollutionPerRottenFood;
            if (eq.filterOn) w.pollution -= WaterRules.FilterCleaningPerHour * dt;
            w.pollution = Clamp(w.pollution, 0, 100);

            // pH falls as waste builds up.
            double targetPh = WaterRules.BasePh - w.pollution * WaterRules.PhDropPerPollution;
            w.ph += (targetPh - w.ph) * Approach(WaterRules.PhApproachPerHour, dt);

            // Oxygen depends on the air pump and the number of living fish.
            double targetO2 = (eq.airPumpOn ? WaterRules.OxygenWithPump : WaterRules.OxygenWithoutPump)
                              - tank.LivingCount() * WaterRules.OxygenLossPerFish;
            w.oxygenPct += (Clamp(targetO2, 10, 100) - w.oxygenPct) * Approach(WaterRules.OxygenApproachPerHour, dt);
        }

        static void UpdateFish(TankState tank, FishState fish, double dt, bool autoEat, List<SimEvent> events)
        {
            LifeStage before = StageOf(fish);
            fish.ageHours += dt;
            LifeStage after = StageOf(fish);
            if (after != before) events.Add(new SimEvent(SimEventType.Buyudu, fish.id, tank.simTimeHours, after.ToString()));

            // Hunger
            bool wasHungry = fish.satiety < GuppyRules.HungryThreshold;
            double drain = GuppyRules.SatietyDrainPerHour * (after == LifeStage.Yavru ? GuppyRules.FryDrainMultiplier : 1.0);
            fish.satiety -= drain * dt;
            if (autoEat)
            {
                while (fish.satiety < GuppyRules.EatsWhenSatietyBelow && tank.food >= 1)
                {
                    tank.food -= 1;
                    fish.satiety += GuppyRules.SatietyPerFood;
                }
            }
            if (fish.satiety <= 0)
            {
                fish.satiety = 0;
                fish.starvingHours += dt;
            }
            else
            {
                fish.starvingHours = 0;
            }
            fish.satiety = Math.Min(100, fish.satiety);
            if (!wasHungry && fish.satiety < GuppyRules.HungryThreshold)
                events.Add(new SimEvent(SimEventType.Acikti, fish.id, tank.simTimeHours, null));

            // Health
            double stress = Stress(tank.water, fish);
            bool wasHealthy = fish.health >= 50;
            if (stress > 0) fish.health -= stress * GuppyRules.HealthLossPerStressPerHour * dt;
            else fish.health += GuppyRules.HealthRecoveryPerHour * dt;
            fish.health = Clamp(fish.health, 0, 100);
            if (wasHealthy && fish.health < 50)
                events.Add(new SimEvent(SimEventType.Hastalandi, fish.id, tank.simTimeHours, null));

            // Death
            string cause = null;
            if (fish.starvingHours >= GuppyRules.MaxStarvingHours) cause = "açlık";
            else if (fish.health <= 0) cause = "kötü su";
            else if (fish.ageHours >= GuppyRules.LifespanHours) cause = "yaşlılık";
            if (cause != null)
            {
                fish.alive = false;
                fish.causeOfDeath = cause;
                fish.pregnancyHoursLeft = -1;
                events.Add(new SimEvent(SimEventType.Oldu, fish.id, tank.simTimeHours, cause));
                return;
            }

            // Pregnancy and birth (guppies give birth to live young).
            if (fish.sex == Sex.Disi)
            {
                if (fish.IsPregnant)
                {
                    fish.pregnancyHoursLeft -= dt;
                    if (fish.pregnancyHoursLeft <= 0) GiveBirth(tank, fish, events);
                }
                else if (CanConceive(tank, fish))
                {
                    double chance = 1 - Math.Pow(1 - GuppyRules.ConceiveChancePerHour, dt);
                    if (DeterministicRandom.NextDouble(tank) < chance)
                    {
                        var father = PickFather(tank);
                        fish.pregnancyHoursLeft = GuppyRules.GestationHours;
                        fish.fatherId = father != null ? father.id : -1;
                        events.Add(new SimEvent(SimEventType.Gebe, fish.id, tank.simTimeHours, null));
                    }
                }
            }
        }

        /// <summary>How far the water is from what a guppy likes, plus hunger. 0 means no stress.</summary>
        public static double Stress(WaterState w, FishState fish)
        {
            double s = 0;
            if (w.temperatureC < GuppyRules.MinTempC) s += (GuppyRules.MinTempC - w.temperatureC) * 0.5;
            if (w.temperatureC > GuppyRules.MaxTempC) s += (w.temperatureC - GuppyRules.MaxTempC) * 0.5;
            if (w.ph < GuppyRules.MinPh) s += (GuppyRules.MinPh - w.ph) * 3;
            if (w.ph > GuppyRules.MaxPh) s += (w.ph - GuppyRules.MaxPh) * 3;
            if (w.oxygenPct < GuppyRules.MinOxygenPct) s += (GuppyRules.MinOxygenPct - w.oxygenPct) * 0.1;
            if (w.pollution > GuppyRules.MaxPollution) s += (w.pollution - GuppyRules.MaxPollution) * 0.08;
            if (fish.satiety <= 0) s += 0.5;
            return s;
        }

        static bool CanConceive(TankState tank, FishState female)
        {
            if (StageOf(female) != LifeStage.Yetiskin) return false;
            if (female.health < GuppyRules.BreedMinHealth || female.satiety < GuppyRules.BreedMinSatiety) return false;
            if (tank.LivingCount() >= tank.capacity) return false;
            return PickFather(tank) != null;
        }

        static FishState PickFather(TankState tank)
        {
            FishState best = null;
            for (int i = 0; i < tank.fish.Count; i++)
            {
                var f = tank.fish[i];
                if (!f.alive || f.sex != Sex.Erkek || StageOf(f) != LifeStage.Yetiskin) continue;
                if (f.health < GuppyRules.BreedMinHealth) continue;
                if (best == null || f.health > best.health) best = f;
            }
            return best;
        }

        static void GiveBirth(TankState tank, FishState mother, List<SimEvent> events)
        {
            var father = tank.Find(mother.fatherId);
            mother.pregnancyHoursLeft = -1;
            mother.fatherId = -1;
            mother.satiety = Math.Max(0, mother.satiety - 10);

            int brood = DeterministicRandom.Range(tank, GuppyRules.MinBrood, GuppyRules.MaxBrood);
            int room = tank.capacity - tank.LivingCount();
            brood = Math.Min(brood, room);
            for (int i = 0; i < brood; i++)
            {
                var sex = DeterministicRandom.NextDouble(tank) < 0.5 ? Sex.Erkek : Sex.Disi;
                var fry = AddFish(tank, sex, 0, ColorAllele.Gri, ColorAllele.Gri);
                Genetics.Inherit(tank, mother, father, fry);
                fry.satiety = 60;
                events.Add(new SimEvent(SimEventType.Dogum, fry.id, tank.simTimeHours, Genetics.DisplayName(Genetics.Phenotype(fry))));
            }
        }

        /// <summary>
        /// Hours until the first living fish gets hungry if nobody feeds it and no food is in the tank.
        /// Used to schedule the "fish are hungry" notification. Returns -1 when no fish is alive.
        /// </summary>
        public static double HoursUntilHungry(TankState tank)
        {
            double best = -1;
            for (int i = 0; i < tank.fish.Count; i++)
            {
                var f = tank.fish[i];
                if (!f.alive) continue;
                double drain = GuppyRules.SatietyDrainPerHour * (StageOf(f) == LifeStage.Yavru ? GuppyRules.FryDrainMultiplier : 1.0);
                double h = Math.Max(0, (f.satiety - GuppyRules.HungryThreshold) / drain);
                if (best < 0 || h < best) best = h;
            }
            if (best < 0) return -1;
            // Food left in the tank buys extra time, shared among the fish.
            int living = Math.Max(1, tank.LivingCount());
            best += Math.Floor(tank.food) * GuppyRules.SatietyPerFood / GuppyRules.SatietyDrainPerHour / living;
            return best;
        }

        /// <summary>Hours until the next birth, or -1 when no fish is pregnant.</summary>
        public static double HoursUntilNextBirth(TankState tank)
        {
            double best = -1;
            for (int i = 0; i < tank.fish.Count; i++)
            {
                var f = tank.fish[i];
                if (!f.alive || !f.IsPregnant) continue;
                if (best < 0 || f.pregnancyHoursLeft < best) best = f.pregnancyHoursLeft;
            }
            return best;
        }

        static double Approach(double ratePerHour, double dt)
        {
            return 1 - Math.Exp(-ratePerHour * dt);
        }

        static double Clamp(double v, double lo, double hi)
        {
            return v < lo ? lo : (v > hi ? hi : v);
        }
    }
}
