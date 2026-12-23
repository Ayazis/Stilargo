using NUnit.Framework;
using Stilargo.Core.Fog;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Tests.EditMode.Fog
{
    public sealed class CutawayFogTests
    {
        private const float StoreyHeight = 3.5f;
        private const int Floors = 2;
        private const int WholeHouse = -1;

        private static readonly WorldPoint Downstairs = new WorldPoint(1.5f, 1f, 1.5f);
        private static readonly WorldPoint Upstairs = new WorldPoint(1.5f, StoreyHeight + 1f, 1.5f);

        private VisibilityGrid _grid;
        private CutawayFog _fog;
        private int _viewedFloor;

        [SetUp]
        public void SetUp()
        {
            _grid = new VisibilityGrid(4, 4, 1f);
            _grid.DisableFog();
            _grid.Refresh();
            _fog = new CutawayFog(_grid, point => CutawayView.IsCutAway(CutawayView.FloorAt(point.Y, StoreyHeight, Floors), _viewedFloor));
        }

        [TestCase(0, false)]
        [TestCase(1, true)]
        [TestCase(WholeHouse, true)]
        public void Upstairs_IsHiddenOnlyWhileItsFloorIsCutAway(int viewedFloor, bool isShown)
        {
            _viewedFloor = viewedFloor;

            Assert.AreEqual(isShown, _fog.IsVisible(Upstairs));
            Assert.IsTrue(_fog.IsVisible(Downstairs));
        }

        [Test]
        public void Fog_StillHidesWhatItCovers()
        {
            _viewedFloor = 1;
            _grid.EnableFog();
            _grid.Refresh();

            Assert.IsFalse(_fog.IsVisible(Upstairs));
        }

        [Test]
        public void Refreshed_FollowsTheFogAndTheCutaway()
        {
            int refreshes = 0;
            _fog.Refreshed += () => refreshes++;

            _grid.Refresh();
            _fog.Recheck();

            Assert.AreEqual(2, refreshes);
        }
    }
}
