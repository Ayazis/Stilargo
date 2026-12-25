using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Fog;

namespace Stilargo.Tests.EditMode.Fog
{
    /// <summary>What the fog says about where there is anything to see, so the rest needn't be drawn.</summary>
    public sealed class ExploredGroundTests
    {
        private const int Size = 200;
        private const float Radius = 3f;

        private static readonly Vector3 Eye = new Vector3(100f, 20f, 0f);
        private static readonly Vector3 DownNorth = Vector3.Normalize(new Vector3(0f, -0.3f, 1f));
        private static readonly WorldPoint Near = new WorldPoint(100.5f, 40.5f);
        private static readonly WorldPoint Far = new WorldPoint(100.5f, 150.5f);

        private VisibilityGrid _grid;
        private FakeVisionSource _source;

        [SetUp]
        public void SetUp()
        {
            _grid = new VisibilityGrid(Size, Size, 1f);
            _source = new FakeVisionSource(Near.X, Near.Z, Radius);
            _grid.Register(_source);
            _grid.Refresh();
        }

        [Test]
        public void EverythingSeen_LiesNearerThanTheFarthestDepth()
        {
            float farthest = _grid.FarthestExploredDepth(Eye, DownNorth);

            for (float height = -3f; height <= 12f; height += 5f)
            {
                var edge = new Vector3(Near.X + Radius, height, Near.Z + Radius);
                Assert.Less(Vector3.Dot(edge - Eye, DownNorth), farthest, $"At a height of {height} m.");
            }

            Assert.Less(farthest, 80f, "Nothing was seen further north.");
        }

        [Test]
        public void ExploredGround_CountsAfterEveryoneHasLeft()
        {
            _source.Position = Far;
            _grid.Refresh();
            float farthest = _grid.FarthestExploredDepth(Eye, DownNorth);
            _source.Position = Near;
            _grid.Refresh();

            Assert.AreEqual(farthest, _grid.FarthestExploredDepth(Eye, DownNorth));
            Assert.IsTrue(_grid.IsExploredAround(Far));
            Assert.IsFalse(_grid.IsExploredAround(new WorldPoint(20f, 20f)));
            Assert.IsFalse(_grid.IsExploredAround(new WorldPoint(-5f, 20f)), "Off the map there is nothing to see.");
        }

        [Test]
        public void FogLifted_EverythingMayShow()
        {
            _grid.DisableFog();
            _grid.Refresh();

            Assert.IsTrue(float.IsPositiveInfinity(_grid.FarthestExploredDepth(Eye, DownNorth)));
            Assert.IsTrue(_grid.IsExploredAround(new WorldPoint(20f, 20f)));
        }

        [Test]
        public void BothSidesShown_TheFartherOneCounts()
        {
            var rival = new VisibilityGrid(Size, Size, 1f);
            rival.Register(new FakeVisionSource(Far.X, Far.Z, Radius));
            var shown = new ShownFog(_grid, rival);
            rival.Refresh();
            float player = shown.FarthestExploredDepth(Eye, DownNorth);

            shown.ShowBothSides();

            Assert.Greater(shown.FarthestExploredDepth(Eye, DownNorth), player + 50f);
        }
    }
}
