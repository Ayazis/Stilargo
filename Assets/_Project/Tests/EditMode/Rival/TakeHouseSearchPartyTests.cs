using System.Linq;
using System.Numerics;
using NUnit.Framework;

namespace Stilargo.Tests.EditMode.Rival
{
    public sealed class TakeHouseSearchPartyTests
    {
        private RivalTestWorld _test;

        [SetUp]
        public void SetUp()
        {
            _test = new RivalTestWorld();
        }

        [Test]
        public void Enter_SendsOnlyTheSearchParty_NearestFirst()
        {
            _test.Settings.Economy.WithSearchPartySize(1);
            _test.Units[0].Position = new Vector3(30f, 0f, 30f);

            _test.Strategies.ClaimHouse.Enter(_test.World);

            Assert.IsFalse(_test.Units[0].IsBoundFor(_test.FreeBuilding));
            Assert.IsTrue(_test.Units[1].IsBoundFor(_test.FreeBuilding));
        }

        [Test]
        public void Tick_PartyAlreadyInside_SendsNoMore()
        {
            _test.Settings.Economy.WithSearchPartySize(1);
            _test.Strategies.ClaimHouse.Enter(_test.World);

            _test.Strategies.ClaimHouse.Tick(_test.World, 0.1f);

            Assert.AreEqual(1, _test.Units.Count(unit => unit.IsBoundFor(_test.FreeBuilding)));
        }

        [Test]
        public void Enter_PartyLargerThanTheSquad_SendsEveryone()
        {
            _test.Settings.Economy.WithSearchPartySize(5);

            _test.Strategies.ClaimHouse.Enter(_test.World);

            Assert.IsTrue(_test.Units.All(unit => unit.IsBoundFor(_test.FreeBuilding)));
        }
    }
}
