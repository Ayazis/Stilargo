using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;

namespace Stilargo.Tests.EditMode.City
{
    public sealed class GroundPartsTests
    {
        private static readonly GroundRect Ground = new GroundRect(0f, 0f, 30f, 20f);

        [Test]
        public void Around_BuildingInTheMiddle_CoversEverythingButTheBuilding()
        {
            var building = new GroundRect(10f, 5f, 20f, 15f);

            IReadOnlyList<GroundRect> parts = GroundParts.Around(Ground, building);

            Assert.AreEqual((30f * 20f) - (10f * 10f), parts.Sum(part => part.Width * part.Depth), 0.001f);
            Assert.IsFalse(parts.Any(part => part.Contains(15f, 10f)));
        }

        [Test]
        public void Around_BuildingOnTheEdge_LeavesOutEmptyParts()
        {
            Assert.AreEqual(3, GroundParts.Around(Ground, new GroundRect(0f, 5f, 20f, 15f)).Count);
        }

        [Test]
        public void Around_BuildingElsewhere_KeepsTheGroundWhole()
        {
            Assert.AreEqual(1, GroundParts.Around(Ground, new GroundRect(40f, 5f, 50f, 15f)).Count);
        }
    }
}
