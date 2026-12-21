using System;
using NUnit.Framework;
using Stilargo.Core.Interiors.Doors;

namespace Stilargo.Tests.EditMode.Interiors.Doors
{
    public sealed class DoorAppearanceTests
    {
        private static readonly DoorSettings Settings = new DoorSettings().WithStrength(40f, 100f).WithDamagedLook(0.5f).WithBarricadesBreaking(true);

        [Test]
        public void TheLeafShowsDamageBelowTheConfiguredShareAndBreaksAtZero()
        {
            Door door = DoorTestKit.Front(DoorTestKit.Doors(Settings));
            Assert.AreEqual(DoorCondition.Whole, DoorAppearance.ConditionOf(door, Settings));

            door.Bash(20f);
            Assert.AreEqual(DoorCondition.Whole, DoorAppearance.ConditionOf(door, Settings), "Exactly half is not below half.");

            door.Bash(1f);
            Assert.AreEqual(DoorCondition.Damaged, DoorAppearance.ConditionOf(door, Settings));

            door.Bash(19f);
            Assert.AreEqual(DoorCondition.Broken, DoorAppearance.ConditionOf(door, Settings));
        }

        [TestCase(100f, 4)]
        [TestCase(99f, 4)]
        [TestCase(50f, 2)]
        [TestCase(26f, 2)]
        [TestCase(1f, 1)]
        [TestCase(0f, 0)]
        public void BoardsComeOffOneByOneAndTheLastStaysUntilTheBarricadeIsGone(float barricadeLeft, int boardsShown)
        {
            Door door = DoorTestKit.Front(DoorTestKit.Doors(Settings));
            door.Barricade();
            door.Bash(100f - barricadeLeft);

            Assert.AreEqual(boardsShown, DoorAppearance.BoardsShown(door, 4));
        }

        [Test]
        public void AnUnbarricadedDoorShowsNoBoardsAndBadInputIsRefused()
        {
            Door door = DoorTestKit.Front(DoorTestKit.Doors(Settings));
            Assert.AreEqual(0, DoorAppearance.BoardsShown(door, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => DoorAppearance.BoardsShown(door, -1));
            Assert.Throws<ArgumentNullException>(() => DoorAppearance.ConditionOf(null, Settings));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings().WithDamagedLook(0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings().WithDamagedLook(1.5f));
        }

        [Test]
        public void TheShowcasePutsOutsideDoorsBehindBoardsAndCyclesInsideDoors()
        {
            HouseDoors doors = DoorTestKit.Doors(Settings);
            var lines = DoorShowcase.Apply(doors);

            Assert.IsTrue(DoorTestKit.Front(doors).IsBarricaded);
            Assert.AreEqual(DoorState.Open, DoorTestKit.Inside(doors).State);
            Assert.AreEqual(2, lines.Count);
            StringAssert.Contains("Barricaded", lines[0]);
        }
    }
}
