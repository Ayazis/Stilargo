using System;
using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Garrison;
using Stilargo.Core.Territory;

namespace Stilargo.Tests.EditMode.Territory
{
    public sealed class TerritoryBlocksTests
    {
        private TerritoryTestTown _town;

        [SetUp]
        public void SetUp()
        {
            _town = new TerritoryTestTown();
        }

        [Test]
        public void BlockOf_PutsBuildingsInTheBlockTheyStandIn()
        {
            Assert.AreEqual(_town.Blocks.BlockOf(_town.West1), _town.Blocks.BlockOf(_town.West2));
            Assert.AreNotEqual(_town.Blocks.BlockOf(_town.West1), _town.Blocks.BlockOf(_town.Middle));
        }

        [Test]
        public void BlockOf_ABuildingOutsideEveryBlockIsABlockOfItsOwn()
        {
            int farmBlock = _town.Blocks.BlockOf(_town.Farm);

            Assert.AreEqual(5, _town.Blocks.Count);
            Assert.AreEqual(new[] { _town.Farm }, _town.Blocks.BuildingsIn(farmBlock));
        }

        [Test]
        public void NeighboursOf_LinksBlocksAcrossOneStreet()
        {
            int middle = _town.Blocks.BlockOf(_town.Middle);

            CollectionAssert.Contains(_town.Blocks.NeighboursOf(middle), _town.Blocks.BlockOf(_town.West1));
            CollectionAssert.Contains(_town.Blocks.NeighboursOf(middle), _town.Blocks.BlockOf(_town.East));
            CollectionAssert.Contains(_town.Blocks.NeighboursOf(middle), _town.Blocks.BlockOf(_town.North));
        }

        [Test]
        public void NeighboursOf_DoesNotLinkBlocksDiagonallyAcrossACrossing()
        {
            int west = _town.Blocks.BlockOf(_town.West1);

            CollectionAssert.DoesNotContain(_town.Blocks.NeighboursOf(west), _town.Blocks.BlockOf(_town.North));
        }

        [Test]
        public void NeighboursOf_DoesNotLinkBlocksWiderApartThanTheGap()
        {
            int west = _town.Blocks.BlockOf(_town.West1);

            CollectionAssert.DoesNotContain(_town.Blocks.NeighboursOf(west), _town.Blocks.BlockOf(_town.East));
        }

        [Test]
        public void BlockOf_AnUnknownBuilding_Throws()
        {
            var stranger = new GarrisonBuilding(new Plot(new GridRect(new GridPosition(0, 0), 1, 1), 1), Array.Empty<GarrisonSlot>(), System.Numerics.Vector3.Zero);

            Assert.Throws<ArgumentException>(() => _town.Blocks.BlockOf(stranger));
        }

        [Test]
        public void Constructor_NegativeGap_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TerritoryBlocks(new List<GridRect>(), new List<GarrisonBuilding>(), -1));
        }
    }
}
