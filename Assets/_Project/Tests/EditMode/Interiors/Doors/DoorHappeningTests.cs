using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.Interiors.Doors;

namespace Stilargo.Tests.EditMode.Interiors.Doors
{
    public sealed class DoorHappeningTests
    {
        private static readonly DoorSettings Settings = new DoorSettings().WithStrength(40f, 100f).WithBarricading(2, 8f, 4f).WithBarricadesBreaking(true);

        [Test]
        public void EveryDoorReportsWhatHappenedToItThroughTheHouse()
        {
            HouseDoors doors = DoorTestKit.Doors(Settings);
            var heard = new List<DoorHappening>();
            doors.Happened += (door, happening) => heard.Add(happening);
            Door front = DoorTestKit.Front(doors);

            front.TryOpen();
            front.TryClose();
            front.Barricade();
            front.TearDownBarricade();
            front.Barricade();
            front.Bash(60f);
            front.Bash(60f);
            front.Bash(40f);

            CollectionAssert.AreEqual(new[]
            {
                DoorHappening.Opened, DoorHappening.Closed, DoorHappening.Barricaded, DoorHappening.BarricadeTornDown,
                DoorHappening.Barricaded, DoorHappening.BarricadeBattered, DoorHappening.Broke
            }, heard);
        }

        [Test]
        public void AFailedTryAndABlowThatLeavesTheBarricadeUpReportNothing()
        {
            HouseDoors doors = DoorTestKit.Doors(Settings);
            var heard = new List<DoorHappening>();
            doors.Happened += (door, happening) => heard.Add(happening);
            Door front = DoorTestKit.Front(doors);

            front.TryClose();
            front.Barricade();
            front.TryOpen();
            heard.Clear();
            front.Bash(10f);

            CollectionAssert.IsEmpty(heard);
        }
    }
}
