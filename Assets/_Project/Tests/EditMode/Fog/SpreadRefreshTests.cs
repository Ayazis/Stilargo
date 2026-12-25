using NUnit.Framework;
using Stilargo.Core.Fog;

namespace Stilargo.Tests.EditMode.Fog
{
    /// <summary>A refresh done in small parts over several frames, while the game goes on in between.</summary>
    public sealed class SpreadRefreshTests
    {
        private const int Size = 20;
        private const float Radius = 2.5f;

        private static readonly WorldPoint Here = new WorldPoint(3.5f, 3.5f);
        private static readonly WorldPoint There = new WorldPoint(15.5f, 15.5f);

        private VisibilityGrid _grid;
        private FakeVisionSource _source;

        [SetUp]
        public void SetUp()
        {
            _grid = new VisibilityGrid(Size, Size, 1f);
            _source = new FakeVisionSource(Here.X, Here.Z, Radius);
            _grid.Register(_source);
            _grid.Refresh();
        }

        [Test]
        public void UntilItEnds_ThePreviousPictureStays()
        {
            _source.Position = There;
            _grid.BeginRefresh();
            int parts = 0;
            while (!_grid.ContinueRefresh())
            {
                parts++;
                Assert.IsTrue(_grid.IsVisible(Here), "Someone still in sight must not vanish halfway.");
                Assert.IsFalse(_grid.IsVisible(There));
            }

            Assert.Greater(parts, 1);
            Assert.IsFalse(_grid.IsVisible(Here));
            Assert.IsTrue(_grid.IsVisible(There));
        }

        [Test]
        public void SourceThatLeavesHalfway_IsNoLongerLookedFrom()
        {
            var second = new FakeVisionSource(There.X, There.Z, Radius);
            _grid.Register(second);
            _grid.BeginRefresh();
            _grid.ContinueRefresh();
            _grid.Unregister(second);
            Finish();

            Assert.IsTrue(_grid.IsVisible(Here));
            Assert.IsFalse(_grid.IsVisible(There));
        }

        [Test]
        public void BegunAgain_ForgetsWhatWasGathered()
        {
            _source.Position = There;
            _grid.BeginRefresh();
            _grid.ContinueRefresh();
            _grid.ContinueRefresh();
            _source.Position = Here;
            _grid.BeginRefresh();
            Finish();

            Assert.AreEqual(VisibilityState.Unseen, _grid.GetState((int)There.X, (int)There.Z));
        }

        [Test]
        public void Version_GoesUpOnlyWhenThePictureChanges()
        {
            int before = _grid.Version;
            _grid.Refresh();
            Assert.AreEqual(before, _grid.Version, "Nobody moved.");

            _source.Position = There;
            _grid.Refresh();
            Assert.Greater(_grid.Version, before);
        }

        [Test]
        public void FogLiftedAndBack_LeavesTheRestExplored()
        {
            _grid.BeginRefresh();
            _grid.DisableFog();
            Finish();
            Assert.IsTrue(_grid.IsVisible(There));

            _grid.EnableFog();
            _grid.Refresh();
            Assert.IsTrue(_grid.IsVisible(Here));
            Assert.AreEqual(VisibilityState.Explored, _grid.GetState((int)There.X, (int)There.Z));
        }

        private void Finish()
        {
            while (!_grid.ContinueRefresh())
            {
            }
        }
    }
}
