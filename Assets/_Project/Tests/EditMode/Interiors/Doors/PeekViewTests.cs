using System;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Camera;
using Stilargo.Core.Fog;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Tests.EditMode.Camera;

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
            _view = new PeekView(new ShutDoorPeek(DoorTestKit.Inside(DoorTestKit.Doors(settings))), WestRoom, settings);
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
        public void LookingTurnsTheViewUpToTheLimit()
        {
            _view.Look(new PeekLook(-18f, 0f, 0f));
            Assert.AreEqual(-18f, _view.TurnDegrees, Tolerance);
            _view.Look(new PeekLook(-90f, 0f, 0f));
            Assert.AreEqual(-40f, _view.TurnDegrees, Tolerance);
            Assert.IsTrue(_view.Covers(new WorldPoint(5f, 5f)));

            _view.Look(new PeekLook(90f, 0f, 0f));
            Assert.AreEqual(40f, _view.TurnDegrees, Tolerance);
        }

        [Test]
        public void TurningRightLooksRightAndMovesTheCameraThatWay()
        {
            _view.Look(new PeekLook(90f, 0f, 0f));

            // The view points east, so right is -Z (south).
            Assert.Less(_view.Facing.Y, 0f);
            Assert.AreEqual(0f, _view.CameraOffset.X, Tolerance);
            Assert.AreEqual(-DoorSettings.DefaultPeekCameraSlideMetres, _view.CameraOffset.Y, Tolerance);

            _view.Look(new PeekLook(-90f, 0f, 0f));
            Assert.Greater(_view.Facing.Y, 0f);
            Assert.AreEqual(DoorSettings.DefaultPeekCameraSlideMetres, _view.CameraOffset.Y, Tolerance);
        }

        [Test]
        public void LookingUpFlattensTheCameraWithinItsLimits()
        {
            Assert.AreEqual(DoorSettings.DefaultPeekCameraPitchDegrees, _view.CameraPitchDegrees, Tolerance);
            _view.Look(new PeekLook(0f, 5f, 0f));
            Assert.AreEqual(DoorSettings.DefaultPeekCameraPitchDegrees - 5f, _view.CameraPitchDegrees, Tolerance);
            _view.Look(new PeekLook(0f, 90f, 0f));
            Assert.AreEqual(DoorSettings.DefaultPeekCameraMinPitchDegrees, _view.CameraPitchDegrees, Tolerance);
            _view.Look(new PeekLook(0f, -90f, 0f));
            Assert.AreEqual(DoorSettings.DefaultPeekCameraMaxPitchDegrees, _view.CameraPitchDegrees, Tolerance);
        }

        [Test]
        public void TheCameraSwivelsAllTheWayRoundWithoutTurningTheView()
        {
            _view.Look(new PeekLook(0f, 0f, 270f));
            Assert.AreEqual(270f, _view.CameraSwivelDegrees, Tolerance);
            _view.Look(new PeekLook(0f, 0f, 100f));
            Assert.AreEqual(10f, _view.CameraSwivelDegrees, Tolerance);
            Assert.AreEqual(0f, _view.TurnDegrees, Tolerance);
        }

        [Test]
        public void LookingBackAtTheSoldierSwapsLeftAndRightToStayAsOnScreen()
        {
            _view.Look(new PeekLook(0f, 0f, 180f));
            _view.Look(new PeekLook(10f, 0f, 0f));
            Assert.AreEqual(-10f, _view.TurnDegrees, Tolerance);
        }

        [Test]
        public void TheKeysMoveTiltAndSwivelAndADragSwivelsAndTilts()
        {
            var steering = new PeekSteering(new DoorSettings().WithPeekTurning(40f, 90f));
            var camera = new OrbitSettings(100f, 0.5f, new PitchLimits(30f, 80f));
            var input = new FakePlayerInput { PanAxis = Vector2.UnitX, TurnAxis = 1f, PointerDelta = new Vector2(2f, 4f) };

            AssertLook(new PeekLook(9f, 0f, 10f), steering.Read(input, camera, 0.1f));

            input.IsOrbitDragHeld = true;
            AssertLook(new PeekLook(9f, 2f, 11f), steering.Read(input, camera, 0.1f));

            input.PanAxis = Vector2.UnitY;
            input.TurnAxis = 0f;
            input.IsOrbitDragHeld = false;
            AssertLook(new PeekLook(0f, 4f, 0f), steering.Read(input, camera, 0.1f));
            AssertLook(default, steering.Read(input, camera, 0f));
        }

        private static void AssertLook(PeekLook expected, PeekLook actual)
        {
            Assert.AreEqual(expected.TurnDegrees, actual.TurnDegrees, Tolerance);
            Assert.AreEqual(expected.TiltUpDegrees, actual.TiltUpDegrees, Tolerance);
            Assert.AreEqual(expected.SwivelDegrees, actual.SwivelDegrees, Tolerance);
        }

        [Test]
        public void SettingsRejectAnglesThatMakeNoSense()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings().WithPeek(6f, 181f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings().WithPeek(0f, 100f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings().WithPeekTurning(91f, 90f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings().WithPeekTurning(40f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings().WithPeekCameraMove(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings().WithPeekCameraSlide(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings().WithPeekCameraTilt(60f, 50f, 40f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DoorSettings().WithPeekCameraTilt(55f, 91f, 40f));
        }
    }
}
