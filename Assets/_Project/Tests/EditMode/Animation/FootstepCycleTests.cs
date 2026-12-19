using NUnit.Framework;
using Stilargo.Core.Animation;

namespace Stilargo.Tests.EditMode.Animation
{
    public sealed class FootstepCycleTests
    {
        [Test]
        public void Advance_PlaysBothPlantsOncePerLoop()
        {
            var cycle = new FootstepCycle();

            Assert.AreEqual(1, cycle.Advance(0f));
            Assert.AreEqual(0, cycle.Advance(0.49f));
            Assert.AreEqual(1, cycle.Advance(0.5f));
            Assert.AreEqual(0, cycle.Advance(0.5f));
            Assert.AreEqual(1, cycle.Advance(1f));
            Assert.AreEqual(1, cycle.Advance(1.51f));
        }

        [Test]
        public void Advance_CountsEveryPlantCrossedBetweenFrames()
        {
            var cycle = new FootstepCycle();
            cycle.Advance(0.2f);

            Assert.AreEqual(2, cycle.Advance(1.1f));
        }

        [Test]
        public void Reset_StartsWithTheFirstPlantAgain()
        {
            var cycle = new FootstepCycle();
            cycle.Advance(1.8f);

            cycle.Reset();

            Assert.AreEqual(1, cycle.Advance(0.1f));
        }
    }
}
