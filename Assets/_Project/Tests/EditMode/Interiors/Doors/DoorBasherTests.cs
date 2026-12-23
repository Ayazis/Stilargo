using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Interiors.Doors;

namespace Stilargo.Tests.EditMode.Interiors.Doors
{
    public sealed class DoorBasherTests
    {
        private static readonly Vector3 Inside = new Vector3(2f, 0f, 4f);

        private HouseDoors _doors;
        private Door _front;
        private DoorBasher _basher;
        private List<Door> _noises;
        private List<Door> _gave;

        [SetUp]
        public void SetUp()
        {
            var settings = new DoorSettings().WithStrength(40f, 100f).WithBashing(10f, 1.6f).WithBashNoise(20f, 1.5f).WithBarricadesBreaking(true).WithBashDelay(0f);
            _doors = DoorTestKit.Doors(settings);
            _front = DoorTestKit.Front(_doors);
            _basher = new DoorBasher(_doors);
            _noises = new List<Door>();
            _gave = new List<Door>();
            _basher.NoiseMade += _noises.Add;
            _basher.Gave += _gave.Add;
        }

        private void Tick(BasherState state, int seconds)
        {
            for (int second = 0; second < seconds; second++)
            {
                _basher.Tick(state, 1f);
            }
        }

        [Test]
        public void AStuckHunterBashesTheShutDoorToItsGoalLoudlyUntilItBreaks()
        {
            BasherState state = BasherState.Hunting(DoorTestKit.Street, 0, Inside, true);
            _basher.Tick(state, 0f);
            Assert.AreSame(_front, _basher.Target);
            Assert.AreEqual(Inside, _basher.Goal);

            Tick(state, 3);
            Assert.AreEqual(DoorState.Closed, _front.State);
            Assert.AreEqual(2, _noises.Count, "A blow carries at most once per interval.");

            Tick(state, 1);
            Assert.AreEqual(DoorState.Broken, _front.State);
            CollectionAssert.AreEqual(new[] { _front }, _gave);
            Assert.IsFalse(_basher.IsBashing);
        }

        [Test]
        public void AMutantLeavesDoorsAloneWhenNotHuntingMovingOrHeadingElsewhere()
        {
            _basher.Tick(BasherState.Idle(DoorTestKit.Street, 0), 1f);
            _basher.Tick(BasherState.Hunting(DoorTestKit.Street, 0, Inside, false), 1f);
            _basher.Tick(BasherState.Hunting(DoorTestKit.Street, 0, new Vector3(1.5f, 0f, -6f), true), 1f);
            _basher.Tick(BasherState.Hunting(new Vector3(1.5f, 0f, -4f), 0, Inside, true), 1f);
            Assert.IsFalse(_basher.IsBashing);
            Assert.AreEqual(1f, _front.HealthFraction);
        }

        [Test]
        public void BashingStopsWhenTheHuntEndsOrSomeoneOpensTheDoor()
        {
            BasherState state = BasherState.Hunting(DoorTestKit.Street, 0, Inside, true);
            _basher.Tick(state, 0f);
            _basher.Tick(BasherState.Idle(DoorTestKit.Street, 0), 1f);
            Assert.IsFalse(_basher.IsBashing);

            _basher.Tick(state, 0f);
            _front.TryOpen();
            _basher.Tick(state, 1f);
            Assert.IsFalse(_basher.IsBashing);
            CollectionAssert.AreEqual(new[] { _front }, _gave);
        }

        [Test]
        public void AMutantNeverStartsBashingAnUnbreakableBarricade()
        {
            var settings = new DoorSettings().WithStrength(40f, 100f).WithBashing(10f, 1.6f).WithBashNoise(20f, 1.5f);
            HouseDoors doors = DoorTestKit.Doors(settings);
            Door front = DoorTestKit.Front(doors);
            front.Barricade();
            var basher = new DoorBasher(doors);
            var noises = new List<Door>();
            basher.NoiseMade += noises.Add;
            BasherState state = BasherState.Hunting(DoorTestKit.Street, 0, Inside, true);

            for (int second = 0; second < 30; second++)
            {
                basher.Tick(state, 1f);
            }

            Assert.IsFalse(basher.IsBashing);
            CollectionAssert.IsEmpty(noises);
        }

        [Test]
        public void AMutantWaitsAtTheDoorBeforeItsFirstBlow()
        {
            HouseDoors doors = DoorTestKit.Doors(new DoorSettings().WithStrength(40f, 100f).WithBashing(10f, 1.6f).WithBashDelay(2f));
            var basher = new DoorBasher(doors);
            BasherState state = BasherState.Hunting(DoorTestKit.Street, 0, Inside, true);
            basher.Tick(state, 0f);
            basher.Tick(state, 1f);
            basher.Tick(state, 1f);
            Assert.AreEqual(1f, DoorTestKit.Front(doors).HealthFraction);

            basher.Tick(state, 1f);
            Assert.Less(DoorTestKit.Front(doors).HealthFraction, 1f);
        }

        [Test]
        public void ABarricadeHoldsMuchLonger()
        {
            _front.Barricade();
            BasherState state = BasherState.Hunting(DoorTestKit.Street, 0, Inside, true);
            _basher.Tick(state, 0f);
            Tick(state, 13);
            Assert.AreEqual(DoorState.Closed, _front.State);
            Tick(state, 1);
            Assert.AreEqual(DoorState.Broken, _front.State);
        }
    }
}
