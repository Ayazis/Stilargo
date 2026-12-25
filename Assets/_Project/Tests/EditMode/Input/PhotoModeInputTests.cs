using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Hud;
using Stilargo.Core.Input;
using Stilargo.Tests.EditMode.Camera;

namespace Stilargo.Tests.EditMode.Input
{
    public sealed class PhotoModeInputTests
    {
        private FakePlayerInput _player;
        private PhotoMode _photoMode;
        private PhotoModeInput _input;

        [SetUp]
        public void SetUp()
        {
            _player = new FakePlayerInput
            {
                WasSelectPressedThisFrame = true,
                IsSelectHeld = true,
                WasSelectReleasedThisFrame = true,
                WasCommandPressedThisFrame = true,
                WasCrouchTogglePressedThisFrame = true,
                WasHoldStancePressedThisFrame = true,
                WasPauseMenuPressedThisFrame = true,
                WasPhotoModePressedThisFrame = true,
                PanAxis = Vector2.UnitY,
                ZoomDelta = 1f
            };
            _photoMode = new PhotoMode(0f);
            _input = new PhotoModeInput(_player, _photoMode);
        }

        [Test]
        public void WhilePlaying_EverythingPasses()
        {
            Assert.IsTrue(_input.WasSelectPressedThisFrame);
            Assert.IsTrue(_input.WasCommandPressedThisFrame);
            Assert.IsTrue(_input.WasCrouchTogglePressedThisFrame);
            Assert.IsTrue(_input.IsEdgeScrollEnabled);
        }

        [Test]
        public void InPhotoMode_NoOrderGetsThrough()
        {
            _photoMode.Enter();

            Assert.IsFalse(_input.WasSelectPressedThisFrame);
            Assert.IsFalse(_input.IsSelectHeld);
            Assert.IsFalse(_input.WasCommandPressedThisFrame);
            Assert.IsFalse(_input.WasCrouchTogglePressedThisFrame);
            Assert.IsFalse(_input.WasHoldStancePressedThisFrame);
        }

        [Test]
        public void InPhotoMode_TheCameraEscAndThePhotoKeyStillWork()
        {
            _photoMode.Enter();

            Assert.AreEqual(Vector2.UnitY, _input.PanAxis);
            Assert.AreEqual(1f, _input.ZoomDelta);
            Assert.IsTrue(_input.WasSelectReleasedThisFrame);
            Assert.IsTrue(_input.WasPauseMenuPressedThisFrame);
            Assert.IsTrue(_input.WasPhotoModePressedThisFrame);
            Assert.IsFalse(_input.IsEdgeScrollEnabled);
        }

        [Test]
        public void OverThePhotoMenu_TheWheelDoesNotZoom()
        {
            _photoMode.UseMenu(new PointerOverMenu());
            _photoMode.Enter();

            Assert.AreEqual(0f, _input.ZoomDelta);
        }

        private sealed class PointerOverMenu : IUiPointerBlocker
        {
            public bool IsPointerOverUi => true;
        }
    }
}
