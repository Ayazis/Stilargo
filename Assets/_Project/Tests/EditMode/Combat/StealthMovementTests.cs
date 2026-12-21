using System;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Tests.EditMode.Combat
{
    public sealed class StealthMovementTests
    {
        [Test]
        public void StandingIsQuietWhenStillAndJoggingCarriesFurther()
        {
            var movement = new StealthMovement();
            Assert.AreEqual(0f, movement.Footsteps(0f, 1.4f));
            Assert.Greater(movement.Footsteps(3.8f, 1.4f), movement.Footsteps(1.4f, 1.4f));
            Assert.AreEqual(2f, movement.SpeedMultiplier(2f));
            Assert.AreEqual(1f, movement.VisibilityMultiplier);
        }

        [Test]
        public void TogglingTheHeldPostureStandsUp()
        {
            var movement = new StealthMovement();

            movement.Toggle(Posture.Crouched);
            Assert.AreEqual(Posture.Crouched, movement.Current);

            movement.Toggle(Posture.Crouched);
            Assert.AreEqual(Posture.Standing, movement.Current);
        }

        [Test]
        public void TogglingAnotherPostureSwitchesDirectly()
        {
            var movement = new StealthMovement();
            movement.Toggle(Posture.Crouched);

            movement.Toggle(Posture.Prone);
            Assert.AreEqual(Posture.Prone, movement.Current);

            movement.Toggle(Posture.Crouched);
            Assert.AreEqual(Posture.Crouched, movement.Current);
        }

        [Test]
        public void LowPosturesTradeSpeedForStealthAndPreventJogging()
        {
            var movement = new StealthMovement();
            movement.Choose(Posture.Crouched);
            float crouchedSpeed = movement.SpeedMultiplier(3f);
            float crouchedVisibility = movement.VisibilityMultiplier;
            float crouchedNoise = movement.Footsteps(1f, 1.4f);
            Assert.Less(crouchedSpeed, 1f);
            Assert.Less(crouchedVisibility, 1f);
            movement.Choose(Posture.Prone);
            Assert.Less(movement.SpeedMultiplier(3f), crouchedSpeed);
            Assert.Less(movement.VisibilityMultiplier, crouchedVisibility);
            Assert.AreEqual(0f, crouchedNoise);
            Assert.Greater(movement.Footsteps(1f, 1.4f), 0f);
            Assert.AreEqual(0f, movement.Footsteps(0f, 1.4f));
        }

        [Test]
        public void RejectsInvalidConfig()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new StartHouseSettings().WithRifleChance(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StealthSettings().WithCrouch(2f, 1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StealthSettings().WithCrouch(1f, 1f, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StealthSettings().WithProne(0f, 1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StealthSettings().WithDistraction(1f, 1f, -1f));
        }
    }
}
