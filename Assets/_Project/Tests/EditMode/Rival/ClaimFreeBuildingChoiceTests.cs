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
            for (int house = 0; house < _test.Settings.Economy.TargetHouseCount; house++)
            {
                _test.ClaimRivalHouse();
            }
        }

        [Test]
        public void TryChoose_AtTheTargetBelowComfort_ClaimsNoMore()
        {
            Assert.IsFalse(_choice.TryChoose(_test.World, out _));
        }

        [Test]
        public void TryChoose_AtTheTargetButWealthy_ClaimsAnother()
        {
            _test.RivalWallet.Deposit(_test.Settings.Economy.ComfortMoney);

            Assert.IsTrue(_choice.TryChoose(_test.World, out GarrisonBuilding building));
            Assert.AreSame(_test.FreeBuilding, building);
        }

        [Test]
        public void TryChoose_AtTheMaximumEvenWhenWealthy_ClaimsNoMore()
        {
            _test.Settings.Economy.WithMaxHouseCount(_test.Settings.Economy.TargetHouseCount);
            _test.RivalWallet.Deposit(_test.Settings.Economy.ComfortMoney);

            Assert.IsFalse(_choice.TryChoose(_test.World, out _));
        }
    }
}
