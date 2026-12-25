using System;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Water;

namespace Stilargo.Tests.EditMode.Water
{
    public sealed class WaveGridTests
    {
        private const float Tolerance = 1e-4f;
        private static readonly GroundRect Canal = new GroundRect(0f, 70f, 272f, 94f);
        private static readonly GroundRect Pond = new GroundRect(40f, 20f, 50f, 28f);

        [Test]
        public void LongWater_IsSimulatedInAWindow()
        {
            var grid = new WaveGrid(Canal, 0.1f, 96f);

            Assert.IsTrue(grid.IsWindow);
            Assert.AreEqual(1024, grid.CellsAlong);
            Assert.AreEqual(256, grid.CellsAcross);
            Assert.AreEqual(96f, grid.LengthMetres, Tolerance);
        }

        [Test]
        public void ShortWater_IsLaidOutTwiceSoItsEndsReflect()
        {
            var grid = new WaveGrid(Pond, 0.1f, 96f);

            Assert.IsFalse(grid.IsWindow);
            Assert.AreEqual(256, grid.CellsAlong);
            Assert.AreEqual(20f, grid.LengthMetres, Tolerance);
        }

        [TestCase(0.1f)]
        [TestCase(0.05f)]
        public void Cells_AreAtLeastAsFineAsAskedAndEndAtTheBanks(float cellMetres)
        {
            var grid = new WaveGrid(Canal, cellMetres, 96f);

            Assert.LessOrEqual(grid.CellMetresAlong, cellMetres);
            Assert.LessOrEqual(grid.CellMetresAcross, cellMetres);
            Assert.AreEqual(Canal.Depth, grid.CellsAcross * grid.CellMetresAcross, Tolerance);
        }

        [Test]
        public void TooFineCells_AreCapped()
        {
            var grid = new WaveGrid(Canal, 0.001f, 96f);

            Assert.AreEqual(WaveGrid.MaxCellsAlong, grid.CellsAlong);
            Assert.AreEqual(WaveGrid.MaxCellsAcross, grid.CellsAcross);
        }

        [TestCase(0f, 96f)]
        [TestCase(0.1f, float.NaN)]
        public void Sizes_ThatAreNotPositive_Throw(float cellMetres, float windowMetres)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WaveGrid(Canal, cellMetres, windowMetres));
        }

        [Test]
        public void Window_FollowsTheViewButStaysInTheWater()
        {
            var grid = new WaveGrid(Canal, 0.1f, 96f);
            var window = new WaveWindow(grid);

            window.CentreOn(136f);
            Assert.AreEqual((136f - 48f) / grid.CellMetresAlong, window.StartCell, 1f);

            int before = window.StartCell;
            window.CentreOn(500f);
            Assert.AreEqual(before, window.PreviousStartCell);
            Assert.AreEqual(Canal.Width - 96f, window.StartCell * grid.CellMetresAlong, grid.CellMetresAlong);

            window.CentreOn(-500f);
            Assert.AreEqual(0, window.StartCell);
        }

        [Test]
        public void Window_OfAPondNeverMoves()
        {
            var window = new WaveWindow(new WaveGrid(Pond, 0.1f, 96f));

            window.CentreOn(1000f);

            Assert.AreEqual(0, window.StartCell);
        }
    }
}
