using System;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Mutants;

namespace Stilargo.Tests.EditMode.Mutants
{
    public sealed class AvertedLookTests
    {
        private const float ViewDegrees = 120f;
        private const float Step = 5f;

        [TestCase(0f, 90f, 180f, 5f)]
        [TestCase(0f, 90f, 45f, -5f)]
        [TestCase(0f, -90f, -45f, 5f)]
        [TestCase(350f, 80f, 20f, 345f)]
        public void ItTurnsTheWayThatDoesNotLeadPastTheSoldier(float facing, float goal, float soldier, float expected)
        {
            Assert.AreEqual(expected, AvertedLook.Turn(facing, goal, soldier, Step), 0.001f);
        }

        [Test]
        public void TheLongWayRoundArrivesWithoutEverFacingTheSoldier()
        {
            const float goal = 120f;
            const float soldier = 60f;
            float facing = 0f;
            for (int step = 0; step < 72 && Off(facing, goal) > 0.01f; step++)
            {
                facing = AvertedLook.Turn(facing, goal, soldier, Step);
                Assert.Greater(Off(facing, soldier), 50f);
            }

            Assert.AreEqual(0f, Off(facing, goal), 0.01f);
        }

        [Test]
        public void LookingRoundNeverBringsTheSoldierIntoView()
        {
            var look = new AvertedLook(ViewDegrees, 20f);
            for (float seconds = 0f; seconds <= 40f; seconds += 0.25f)
            {
                Assert.Greater(Off(look.BearingAt(seconds, 30f), 30f), ViewDegrees / 2f);
            }
        }

        [Test]
        public void ItDoesLookToBothSides()
        {
            var look = new AvertedLook(ViewDegrees, 20f);
            Assert.AreEqual(180f, Off(look.BearingAt(5f, 0f), look.BearingAt(15f, 0f)), 0.01f);
        }

        [TestCase(0f, 1f, 0f)]
        [TestCase(1f, 0f, 90f)]
        [TestCase(0f, -1f, 180f)]
        public void BearingsRunClockwiseFromNorth(float east, float north, float bearing)
        {
            Assert.AreEqual(bearing, AvertedLook.BearingOf(new Vector3(east, 0f, north)), 0.001f);
        }

        private static float Off(float bearing, float other)
        {
            float turned = Math.Abs(bearing - other) % 360f;
            return Math.Min(turned, 360f - turned);
        }
    }
}
