using NUnit.Framework;
using Stilargo.Core.Mutants;

namespace Stilargo.Tests.EditMode.Mutants
{
    public sealed class MutantPopulationTests
    {
        private const float IntervalSeconds = 20f;
        private const float ThinOutMinutes = 10f;
        private const float ThinOutSeconds = 600f;

        private MutantPopulation _population;

        [SetUp]
        public void SetUp()
        {
            MutantSettings settings = new MutantSettings()
                .WithPopulation(5, 1, ThinOutMinutes)
                .WithSpawning(IntervalSeconds, 45f);
            _population = new MutantPopulation(settings);
        }

        [Test]
        public void DesiredGroupCount_StartsAtTheStartCount()
        {
            Assert.AreEqual(5, _population.DesiredGroupCountAt(0f));
        }

        [Test]
        public void DesiredGroupCount_ThinsHalfwayThrough()
        {
            Assert.AreEqual(3, _population.DesiredGroupCountAt(ThinOutSeconds / 2f));
        }

        [Test]
        public void DesiredGroupCount_StaysAtTheEndCountAfterThinningOut()
        {
            Assert.AreEqual(1, _population.DesiredGroupCountAt(ThinOutSeconds * 3f));
        }

        [Test]
        public void Tick_SpawnsAGroupRightAwayWhenBelowTheDesiredCount()
        {
            Assert.AreEqual(1, _population.Tick(0.1f, 0));
        }

        [Test]
        public void Tick_SpawnsAtMostOneGroupPerInterval()
        {
            _population.Tick(0.1f, 0);

            Assert.AreEqual(0, _population.Tick(IntervalSeconds - 1f, 1));
            Assert.AreEqual(1, _population.Tick(1f, 1));
        }

        [Test]
        public void Tick_SpawnsNothingAtOrAboveTheDesiredCount()
        {
            Assert.AreEqual(0, _population.Tick(0.1f, 5));
        }

        [Test]
        public void Tick_SpawnsNothingLateInTheMatchWhenTheLastGroupLives()
        {
            Assert.AreEqual(0, _population.Tick(ThinOutSeconds, 1));
        }
    }
}
