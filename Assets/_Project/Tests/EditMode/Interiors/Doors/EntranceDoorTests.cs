using NUnit.Framework;
using Stilargo.Core.Interiors.Doors;

namespace Stilargo.Tests.EditMode.Interiors.Doors
{
    public sealed class EntranceDoorTests
    {
        [Test]
        public void TheFrontDoorStandsOpenAtFirstThenSwingsShutAfterTheDelay()
        {
            HouseDoors doors = DoorTestKit.DoorsWithEntranceOpenFor(1.5f);
            Door front = DoorTestKit.Front(doors);
            Assert.AreSame(front, doors.Entrance);
            Assert.IsFalse(front.IsShut);

            doors.Tick(1.0f);
            Assert.IsFalse(front.IsShut);

            doors.Tick(0.6f);
            Assert.IsTrue(front.IsShut);
        }

        [Test]
        public void ClosingTheEntranceIsReportedLikeAnyOtherClosing()
        {
            HouseDoors doors = DoorTestKit.DoorsWithEntranceOpenFor(0.5f);
            DoorHappening heard = DoorHappening.Opened;
            doors.Happened += (door, happening) => heard = happening;

            doors.Tick(0.5f);

            Assert.AreEqual(DoorHappening.Closed, heard);
        }

        [Test]
        public void ADoorTheSoldiersOpenedAgainIsNotClosedASecondTime()
        {
            HouseDoors doors = DoorTestKit.DoorsWithEntranceOpenFor(0.5f);
            doors.Tick(0.5f);
            doors.Entrance.TryOpen();

            doors.Tick(5f);

            Assert.IsFalse(doors.Entrance.IsShut);
        }

        [Test]
        public void ADelayOfZeroStartsTheFrontDoorShut()
        {
            HouseDoors doors = DoorTestKit.DoorsWithEntranceOpenFor(0f);

            Assert.IsTrue(doors.Entrance.IsShut);
        }

        [Test]
        public void TheFrontDoorStaysOpenWhenOutsideDoorsStartOpen()
        {
            var settings = new DoorSettings().WithOutsideDoorsStart(DoorState.Open).WithEntranceCloseDelay(0.5f);
            var doors = new HouseDoors(DoorTestKit.Layout(), settings, (doorway, floor) => new DoorSpot(System.Numerics.Vector3.Zero, System.Numerics.Vector3.UnitX));

            doors.Tick(2f);

            Assert.IsFalse(doors.Entrance.IsShut);
        }

        [Test]
        public void ANegativeDelayIsRejected()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new DoorSettings().WithEntranceCloseDelay(-1f));
        }
    }
}
