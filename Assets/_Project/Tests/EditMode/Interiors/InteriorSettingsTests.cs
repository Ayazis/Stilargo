using System;
using NUnit.Framework;
using Stilargo.Core.Interiors;

namespace Stilargo.Tests.EditMode.Interiors
{
    public sealed class InteriorSettingsTests
    {
        private static readonly RoomKind Hall = new RoomKind("Hall", "Hall");

        [Test]
        public void Constructor_TemplateNamesUnknownKind_Throws()
        {
            var template = new InteriorTemplate(InteriorSettings.DefaultTemplateKey).WithGround(new FloorPlan(new[] { "Cellar" }, "Hall"));

            Assert.Throws<ArgumentException>(() => new InteriorSettings(new[] { Hall }, new[] { template }));
        }

        [Test]
        public void Constructor_DuplicateKindOrNoDefaultTemplate_Throws()
        {
            var defaults = new InteriorTemplate(InteriorSettings.DefaultTemplateKey).WithGround(new FloorPlan(new string[0], "Hall")).WithUpper(new FloorPlan(new string[0], "Hall"));

            Assert.Throws<ArgumentException>(() => new InteriorSettings(new[] { Hall, new RoomKind("Hall", "Other") }, new[] { defaults }));
            Assert.Throws<ArgumentException>(() => new InteriorSettings(new[] { Hall }, new[] { new InteriorTemplate("Row") }));
        }

        [Test]
        public void Values_Invalid_Throw()
        {
            InteriorSettings settings = InteriorTestKit.Settings();

            Assert.Throws<ArgumentOutOfRangeException>(() => settings.WithRoomsPerFloor(0, 1, 6));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.WithRoomsPerFloor(4, 3, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.WithTowers(-1, "Belfry"));
            Assert.Throws<ArgumentException>(() => settings.WithAtticRoom("Cellar"));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RoomKind("Hall", "Hall").WithSearchTime(0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RoomKind("Hall", "Hall").WithLoot(-1f, 1f));
            Assert.Throws<ArgumentException>(() => new FloorNames().WithFormats("Floor {1", "Tower {0}"));
        }

        [Test]
        public void FloorNames_NumberUpperAndTowerFloors()
        {
            var names = new FloorNames().WithFormats("Level {0}", "Spire {0}");

            Assert.AreEqual("Level 2", names.LabelFor(FloorKind.Upper, 2).Name);
            Assert.AreEqual("Spire 1", names.LabelFor(FloorKind.Tower, 1).Name);
            Assert.AreEqual("Ground", names.LabelFor(FloorKind.Ground, 0).Name);
        }
    }
}
