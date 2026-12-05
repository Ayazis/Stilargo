using System;
using NUnit.Framework;
using Stilargo.Core.Fog;

namespace Stilargo.Tests.EditMode.Fog
{
    public sealed class ShownFogTests
    {
        private const int Size = 10;
        private const float CellSize = 1f;
        private const float Radius = 1.5f;

        private static readonly WorldPoint RivalSpot = new WorldPoint(7.5f, 7.5f);

        private VisibilityGrid _player;
        private VisibilityGrid _rival;
        private ShownFog _fog;
        private FakeVisionSource _rivalSource;

        [SetUp]
        public void SetUp()
        {
            _player = new VisibilityGrid(Size, Size, CellSize);
            _rival = new VisibilityGrid(Size, Size, CellSize);
            _player.Register(new FakeVisionSource(1.5f, 1.5f, Radius));
            _rivalSource = new FakeVisionSource(RivalSpot.X, RivalSpot.Z, Radius);
            _rival.Register(_rivalSource);
            _fog = new ShownFog(_player, _rival);
            _player.Refresh();
            _rival.Refresh();
        }

        [Test]
        public void PlayerSide_ShowsOnlyWhatThePlayerSees()
        {
            VisibilityState[] states = CopyStates();

            Assert.AreEqual(VisibilityState.Visible, states[IndexOf(1, 1)]);
            Assert.AreEqual(VisibilityState.Unseen, states[IndexOf(7, 7)]);
            Assert.IsFalse(_fog.IsVisible(RivalSpot));
        }

        [Test]
        public void BothSides_ShowWhatEitherSideSees()
        {
            _fog.ShowBothSides();

            VisibilityState[] states = CopyStates();

            Assert.AreEqual(VisibilityState.Visible, states[IndexOf(1, 1)]);
            Assert.AreEqual(VisibilityState.Visible, states[IndexOf(7, 7)]);
            Assert.AreEqual(VisibilityState.Unseen, states[IndexOf(4, 9)]);
            Assert.IsTrue(_fog.IsVisible(RivalSpot));
        }

        [Test]
        public void BothSides_ExploredByEitherSideShowsExplored()
        {
            _fog.ShowBothSides();
            _rival.Unregister(_rivalSource);

            _rival.Refresh();

            Assert.AreEqual(VisibilityState.Explored, CopyStates()[IndexOf(7, 7)]);
        }

        [Test]
        public void Refreshed_RaisedOnceBothSidesHaveRefreshed()
        {
            int raised = 0;
            _fog.Refreshed += () => raised++;

            _player.Refresh();
            Assert.AreEqual(0, raised);

            _rival.Refresh();
            Assert.AreEqual(1, raised);
        }

        [Test]
        public void Switching_RaisesRefreshed()
        {
            int raised = 0;
            _fog.Refreshed += () => raised++;

            _fog.ShowBothSides();
            _fog.ShowPlayerSide();

            Assert.AreEqual(2, raised);
            Assert.IsFalse(_fog.IsShowingBothSides);
        }

        [Test]
        public void FogLiftedForThePlayer_ShowsEverything()
        {
            _player.DisableFog();
            _player.Refresh();

            Assert.IsFalse(_fog.IsFogEnabled);
            Assert.AreEqual(VisibilityState.Visible, CopyStates()[IndexOf(7, 7)]);
        }

        [Test]
        public void Constructor_GridsOfDifferentSize_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ShownFog(_player, new VisibilityGrid(Size + 1, Size, CellSize)));
        }

        private VisibilityState[] CopyStates()
        {
            var states = new VisibilityState[Size * Size];
            _fog.CopyStatesTo(states);
            return states;
        }

        private static int IndexOf(int x, int y)
        {
            return (y * Size) + x;
        }
    }
}
