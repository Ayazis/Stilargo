using NUnit.Framework;
using Stilargo.Core.Hud;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class FirstHousePhaseTests
    {
        private bool _isInside = true;
        private bool _ownsBuilding;

        [SetUp]
        public void SetUp()
        {
            _isInside = true;
            _ownsBuilding = false;
        }

        [Test]
        public void EndsForGoodWhenSomeoneStepsOutside()
        {
            FirstHousePhase phase = Phase();
            Assert.IsTrue(phase.IsActive);

            _isInside = false;
            phase.Tick();
            Assert.IsFalse(phase.IsActive);

            _isInside = true;
            phase.Tick();
            Assert.IsFalse(phase.IsActive);
        }

        [Test]
        public void EndsWhenABuildingIsClaimedFromInside()
        {
            FirstHousePhase phase = Phase();
            _ownsBuilding = true;
            phase.Tick();
            Assert.IsFalse(phase.IsActive);
        }

        [Test]
        public void AMatchWithoutTheHouseNeverHasThePhase()
        {
            Assert.IsFalse(FirstHousePhase.Over().IsActive);
        }

        private FirstHousePhase Phase()
        {
            return new FirstHousePhase(() => _isInside, () => _ownsBuilding);
        }
    }
}
