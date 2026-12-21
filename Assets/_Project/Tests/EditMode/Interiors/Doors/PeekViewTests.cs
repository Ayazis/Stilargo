using System;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Fog;
using Stilargo.Core.Interiors.Doors;

namespace Stilargo.Tests.EditMode.Interiors.Doors
{
    public sealed class PeekViewTests
    {
        private const float Tolerance = 0.01f;

        // West of the inside door at x 4, z 2.5, so the view points east.
        private static readonly Vector3 WestRoom = new Vector3(3f, 0f, 2.5f);

        private PeekView _view;

        [SetUp]
        public void SetUp()
        {
            DoorSettings settings = new DoorSettings().WithPeek(6f, 100f).WithPeekTurning(40f, 90f);
            _view = new PeekView(DoorTestKit.Inside(DoorTestKit.Doors(settings)), WestRoom, settings);
        }

        [Test]
        public void TheEyeIsJustPastTheDoorLookingAwayFromTheSoldier()
        {
            Assert.Greater(_view.Position.X, 4f);
            Assert.Less(_view.Position.X, 4.5f);
            Assert.AreEqual(1f, _view.Facing.X, Tolerance);
            Assert.AreEqual(6f, _view.VisionRadius);
        }

        [Test]
        public void TheViewIsWideButNotAllRound()
        {
            Assert.IsTrue(_view.Covers(new WorldPoint(7f, 2.5f)));
            Assert.IsTrue(_view.Covers(new WorldPoint(6f, 4.5f)), "45 degrees off is inside a 100 degree view.");
            Assert.IsFalse(_view.Covers(new WorldPoint(5f, 5f)));
            Assert.IsFalse(_view.Covers(new WorldPoint(2f, 2.5f)));
        }

        [Test]
        public void SteeringTurnsAtItsSpeedUpToTheLimitAndBack()
        {
            _view.Steer(Vector2.UnitY, 0.2f);
            Assert.AreEqual(18f, _view.TurnDegrees, Tolerance);
            _view.Steer(Vector2.UnitY, 5f);
            Assert.AreEqual(40f, _view.TurnDegrees, Tolerance);
            Assert.IsTrue(_view.Covers(new WorldPoint(5f, 5f)));

            _view.Steer(-Vector2.UnitY, 5f);
            Assert.AreEqual(-40f, _view.TurnDegrees, Tolerance);
            _view.Steer(Vector2.UnitX, 5f);
            Assert.AreEqual(0f, _view.TurnDegrees, Tolerance);
        }

        [Test]
        public void WithoutADirectionTheViewStays()
        {
            _view.Steer(Vector2.UnitY, 5f);
            _view.Steer(Vector2.Zero, 5f);
            Assert.AreEqual(40f, _view.TurnDegrees, Tolerance);
        }

        [Test]
        public void PointingBackStraightensTheView()
        {
            _view.Steer(Vector2.UnitY, 5f);
            _view.Steer(-Vector2.UnitX, 5f);
            Assert.AreEqual(0f, _view.TurnDegrees, Tolerance);
        }

        [Test]
        public void EveryPanKeyMapsToTheScreenOfTheHeldCamera()
        {
            // The view points east, so up the screen is +X and right is -Z (south).
            Assert.AreEqual(Vector2.UnitX, _view.GroundDirectionOf(Vector2.UnitY));
            Assert.AreEqual(-Vector2.UnitX, _view.GroundDirectionOf(-Vector2.UnitY));
            Assert.AreEqual(-Vector2.UnitY, _view.GroundDirectionOf(Vector2.UnitX));
            Assert.AreEqual(Vector2.UnitY, _view.GroundDirectionOf(-Vector2.UnitX));
        }

        [Test]
        public void TheRightKeyTurnsTheViewRightAndTheLeftKeyLeft()
        {
            _view.Steer(_view.GroundDirectionOf(Vector2.UnitX), 5f);
            Assert.Less(_view.Facing.Y, 0f, "Right of an east-facing view is south.");
            _view.Steer(_view.GroundDirectionOf(-Vector2.UnitX), 5f);
            Assert.Greater(_view.Facing.Y, 0f);
        }

        [Test]
        public void TheBackKeyAloneStraightensTheView()
        {
            _view.Steer(_view.GroundDirectionOf(Vector2.UnitX), 5f);
            _view.Steer(_view.GroundDirectionOf(-Vector2.UnitY), 5f);
            Assert.AreEqual(0f, _view.TurnDegrees, Tolerance);
        }

        [Test]
        public void SettingsRejectAnglesThatMakeNoSense()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings().WithPeek(6f, 181f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings().WithPeek(0f, 100f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings().WithPeekTurning(91f, 90f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings().WithPeekTurning(40f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings().WithPeekCameraMove(-1f));
        }
    }
}
