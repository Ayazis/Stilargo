using System;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.Scenarios;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.Scenarios
{
    public sealed class ScenarioStartTests
    {
        [Test]
        public void EveryPlaceSkipsMoreOfTheStoryThanTheOneBefore()
        {
            int before = -1;
            foreach (StartPlace place in Enum.GetValues(typeof(StartPlace)))
            {
                int done = new ScenarioStart(place, 1).Done.Count();
                Assert.Greater(done, before, place.ToString());
                before = done;
            }

            Assert.IsEmpty(ScenarioStart.Normal.Done);
        }

        [Test]
        public void TheGoalAtTheBoatIsToCross()
        {
            var run = new PharmacyRun(new PharmacySettings());
            foreach (PharmacyMilestone milestone in new ScenarioStart(StartPlace.Boat, 2).Done)
            {
                run.Reach(milestone);
            }

            Assert.AreEqual(PharmacyMilestone.CanalCrossed, run.Goal);
        }

        [Test]
        public void TheCommandLinePicksPlaceAndSoldiers()
        {
            Assert.IsNull(StartArguments.Parse(new[] { "Stilargo.exe" }));
            ScenarioStart alone = StartArguments.Parse(new[] { "Stilargo.exe", "-start", "storeroom" });
            Assert.AreEqual((StartPlace.Storeroom, 1), (alone.Place, alone.Soldiers));
            ScenarioStart squad = StartArguments.Parse(new[] { "Stilargo.exe", "-start", "Boat", "-soldiers", "3" });
            Assert.AreEqual((StartPlace.Boat, 3), (squad.Place, squad.Soldiers));
        }

        [TestCase("Moon", "1")]
        [TestCase("7", "1")]
        [TestCase("Boat", "0")]
        [TestCase("Boat", "4")]
        [TestCase("Boat", "two")]
        public void AnImpossibleStartIsRefused(string place, string soldiers)
        {
            Assert.Throws<InvalidOperationException>(() => StartArguments.Parse(new[] { "-start", place, "-soldiers", soldiers }));
        }
    }
}
