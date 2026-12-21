using System;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Hud;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class HudTextTests
    {
        [Test]
        public void Money_ShowsBalance()
        {
            Assert.AreEqual("Money: 125", HudText.Money(125));
        }

        [TestCase(Posture.Standing, 12f, "Standing · 12 m")]
        [TestCase(Posture.Standing, 4.5f, "Standing · 4.5 m")]
        [TestCase(Posture.Crouched, 0f, "Crouched · silent")]
        public void Footsteps_TellPostureAndReach(Posture posture, float radius, string expected)
        {
            Assert.AreEqual(expected, HudText.Footsteps(posture, radius));
        }

        [TestCase(0f, "Time left: 00:00")]
        [TestCase(59.2f, "Time left: 01:00")]
        [TestCase(60f, "Time left: 01:00")]
        [TestCase(61f, "Time left: 01:01")]
        [TestCase(600f, "Time left: 10:00")]
        public void MatchTimer_RoundsUpToWholeSeconds(float seconds, string expected)
        {
            Assert.AreEqual(expected, HudText.MatchTimer(seconds));
        }

        [Test]
        public void MatchTimer_Negative_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => HudText.MatchTimer(-1f));
        }

        [Test]
        public void HouseHealth_ShowsWholeNumbers()
        {
            Assert.AreEqual("House: 80 / 120 HP", HudText.HouseHealth(HudText.HouseName, 79.6f, 120f));
        }

        [Test]
        public void NoHillStatus_IsInactive()
        {
            Assert.IsFalse(new NoHillStatus().IsActive);
        }
    }
}
