using System.Linq;
using Fanus.Simulation;
using NUnit.Framework;

namespace Fanus.Tests
{
    public class SimulatorTests
    {
        [Test]
        public void StarterTankHasOneMaleAndOneFemaleAdultGuppy()
        {
            var tank = Simulator.NewStarterTank(42);
            Assert.AreEqual(2, tank.fish.Count);
            Assert.AreEqual(1, tank.fish.Count(f => f.sex == Sex.Erkek));
            Assert.AreEqual(1, tank.fish.Count(f => f.sex == Sex.Disi));
            Assert.IsTrue(tank.fish.All(f => Simulator.StageOf(f) == LifeStage.Yetiskin));
        }

        [Test]
        public void SameSeedAndInputsGiveSameResult()
        {
            var a = Simulator.NewStarterTank(7);
            var b = Simulator.NewStarterTank(7);
            Simulator.Feed(a, 10);
            Simulator.Feed(b, 10);
            Simulator.Advance(a, 200, true);
            // Same total time in uneven chunks must give the same result.
            Simulator.Advance(b, 63.3, true);
            Simulator.Advance(b, 136.7, true);
            Assert.AreEqual(a.fish.Count, b.fish.Count);
            Assert.AreEqual(a.water.pollution, b.water.pollution, 1e-6);
            Assert.AreEqual(a.rngState, b.rngState);
        }

        [Test]
        public void UnfedFishDieAboutADayAfterTheyStarve()
        {
            var tank = Simulator.NewStarterTank(1);
            tank.food = 0;
            foreach (var f in tank.fish) f.satiety = 10;
            // 10 satiety lasts 2.5 h, then 24 h of starving.
            var events = Simulator.Advance(tank, 20, true);
            Assert.IsTrue(tank.fish.All(f => f.alive), "fish should still be alive after 20 h");
            events = Simulator.Advance(tank, 10, true);
            Assert.IsTrue(tank.fish.All(f => !f.alive));
            Assert.IsTrue(events.Any(e => e.type == SimEventType.Oldu && e.detail == "açlık"));
        }

        [Test]
        public void EatingAPelletRaisesSatietyAndUsesFood()
        {
            var tank = Simulator.NewStarterTank(1);
            tank.food = 1;
            var fish = tank.fish[0];
            fish.satiety = 50;
            Assert.IsTrue(Simulator.EatPellet(tank, fish.id));
            Assert.AreEqual(50 + GuppyRules.SatietyPerFood, fish.satiety, 1e-9);
            Assert.AreEqual(0, tank.food, 1e-9);
            Assert.IsFalse(Simulator.EatPellet(tank, fish.id), "no food left");
        }

        [Test]
        public void FryGrowIntoAdults()
        {
            var tank = new TankState();
            var fry = Simulator.AddFish(tank, Sex.Disi, 0, ColorAllele.Gri, ColorAllele.Gri);
            fry.satiety = 100;
            tank.food = 100;
            Assert.AreEqual(LifeStage.Yavru, Simulator.StageOf(fry));
            var events = Simulator.Advance(tank, GuppyRules.AdultAtHours + 1, true);
            Assert.AreEqual(LifeStage.Yetiskin, Simulator.StageOf(fry));
            Assert.AreEqual(2, events.Count(e => e.type == SimEventType.Buyudu));
        }

        [Test]
        public void WellKeptPairBreedsWithinAFewDays()
        {
            var tank = Simulator.NewStarterTank(123);
            int births = 0;
            for (int day = 0; day < 6; day++)
            {
                Simulator.Feed(tank, 20);
                births += Simulator.Advance(tank, 24, true).Count(e => e.type == SimEventType.Dogum);
            }
            Assert.Greater(births, 0);
            Assert.LessOrEqual(tank.LivingCount(), tank.capacity);
        }

        [Test]
        public void BreedingStopsAtTankCapacity()
        {
            var tank = Simulator.NewStarterTank(5);
            tank.capacity = 3;
            for (int day = 0; day < 20; day++)
            {
                Simulator.Feed(tank, 30);
                Simulator.Advance(tank, 24, true);
                Simulator.CleanWater(tank);
                Simulator.Feed(tank, 30);
            }
            Assert.LessOrEqual(tank.LivingCount(), 3);
        }

        [Test]
        public void FilterKeepsTwoFishTankClean()
        {
            var tank = Simulator.NewStarterTank(9);
            for (int i = 0; i < 3; i++) { Simulator.Feed(tank, 6); Simulator.Advance(tank, 24, true); }
            Assert.Less(tank.water.pollution, GuppyRules.MaxPollution);
        }

        [Test]
        public void WithoutFilterPollutionRisesAndHurtsFish()
        {
            var tank = Simulator.NewStarterTank(9);
            tank.equipment.filterOn = false;
            for (int i = 0; i < 6; i++) { Simulator.Feed(tank, 30); Simulator.Advance(tank, 24, true); }
            Assert.Greater(tank.water.pollution, GuppyRules.MaxPollution);
        }

        [Test]
        public void HeaterOffDropsTemperatureToRoom()
        {
            var tank = Simulator.NewStarterTank(3);
            tank.equipment.heaterOn = false;
            tank.roomTemperatureC = 18;
            Simulator.Feed(tank, 10);
            Simulator.Advance(tank, 24, true);
            Assert.AreEqual(18, tank.water.temperatureC, 0.2);
        }

        [Test]
        public void CleaningRemovesMostPollution()
        {
            var tank = Simulator.NewStarterTank(3);
            tank.water.pollution = 60;
            Simulator.CleanWater(tank);
            Assert.AreEqual(60 * WaterRules.CleaningKeepsPollution, tank.water.pollution, 1e-9);
        }

        [Test]
        public void RecessiveColorsNeedTwoCopies()
        {
            Assert.AreEqual(ColorAllele.Gri, Genetics.Phenotype(ColorAllele.Gri, ColorAllele.Altin));
            Assert.AreEqual(ColorAllele.Altin, Genetics.Phenotype(ColorAllele.Altin, ColorAllele.Altin));
            Assert.AreEqual(ColorAllele.Turuncu, Genetics.Phenotype(ColorAllele.Mavi, ColorAllele.Turuncu));
            Assert.AreEqual(ColorAllele.Gri, Genetics.Phenotype(ColorAllele.Altin, ColorAllele.Albino));
        }

        [Test]
        public void HungryNotificationTimeAccountsForFood()
        {
            var tank = Simulator.NewStarterTank(3);
            tank.food = 0;
            foreach (var f in tank.fish) f.satiety = GuppyRules.HungryThreshold + 40;
            Assert.AreEqual(10, Simulator.HoursUntilHungry(tank), 1e-9);
            tank.food = 4;
            Assert.Greater(Simulator.HoursUntilHungry(tank), 10);
        }

        [Test]
        public void DeadFishCanBeRemoved()
        {
            var tank = Simulator.NewStarterTank(3);
            var fish = tank.fish[0];
            Assert.IsFalse(Simulator.RemoveDead(tank, fish.id), "living fish cannot be removed");
            fish.alive = false;
            Assert.IsTrue(Simulator.RemoveDead(tank, fish.id));
            Assert.AreEqual(1, tank.fish.Count);
        }
    }
}
