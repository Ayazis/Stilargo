using NUnit.Framework;
using Stilargo.Core.Garrison;
using Stilargo.Core.Rival;

namespace Stilargo.Tests.EditMode.Rival
{
    public sealed class ClaimFreeBuildingChoiceTests
    {
        private RivalTestWorld _test;
        private ClaimFreeBuildingChoice _choice;

        [SetUp]
        public void SetUp()
        {
            _test = new RivalTestWorld();
            _choice = new ClaimFreeBuildingChoice();
        }

        [Test]
        public void TryChoose_FreeBuildingInReach_ChoosesIt()
        {
            Assert.IsTrue(_choice.TryChoose(_test.World, out GarrisonBuilding building));
            Assert.AreSame(_test.FreeBuilding, building);
        }

        [Test]
        public void TryChoose_ManyHousesOwned_StillExpands()
        {
            for (int house = 0; house < 6; house++)
            {
                _test.ClaimRivalHouse();
            }

            Assert.IsTrue(_choice.TryChoose(_test.World, out _));
        }

        [Test]
        public void TryChoose_OutOfReach_ChoosesNothing()
        {
            _test.Settings.Economy.WithGrowth(8, 0.1f);

            Assert.IsFalse(_choice.TryChoose(_test.World, out _));
        }

        [Test]
        public void TryChoose_PlayerHoldsIt_ChoosesNothing()
        {
            _test.Claim.TryClaim(_test.FreeBuilding);

            Assert.IsFalse(_choice.TryChoose(_test.World, out _));
        }

        [Test]
        public void Desire_KnownEnemiesAtTheDoor_IsLower()
        {
            float calm = _choice.Desire(_test.World, _test.FreeBuilding);
            for (int index = 0; index < 3; index++)
            {
                _test.AddPlayerUnit(_test.FreeBuilding.Entrance);
            }

            _test.Observe();

            Assert.Less(_choice.Desire(_test.World, _test.FreeBuilding), calm);
        }
    }
}
