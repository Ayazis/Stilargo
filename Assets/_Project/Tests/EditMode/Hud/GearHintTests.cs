using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Hud;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class GearHintTests
    {
        private SurvivorGear _gear;

        [SetUp]
        public void SetUp()
        {
            _gear = new SurvivorGear(new GearSettings().WithRifle(2, 6, 2f));
        }

        [Test]
        public void BareHands_GiveGeneralAdvice()
        {
            Assert.IsFalse(GearHint.IsUrgent(_gear, false));
            StringAssert.Contains("defend yourself", GearHint.For(_gear, false));
        }

        [Test]
        public void AimingBottle_IsUrgent_AndComesFirst()
        {
            Assert.IsTrue(GearHint.IsUrgent(_gear, true));
            StringAssert.Contains("Glass carries", GearHint.For(_gear, true));
        }

        [Test]
        public void LoadedRifle_IsNotUrgent()
        {
            _gear.TakeRifle();

            Assert.IsFalse(GearHint.IsUrgent(_gear, false));
            StringAssert.Contains("save ammunition", GearHint.For(_gear, false));
        }
    }
}
