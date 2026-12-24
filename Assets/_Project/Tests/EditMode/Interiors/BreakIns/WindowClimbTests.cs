using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Interiors.BreakIns;

namespace Stilargo.Tests.EditMode.Interiors.BreakIns
{
    public sealed class WindowClimbTests
    {
        [Test]
        public void ItGoesUpOverTheSillAndDownOnTheOtherSide()
        {
            var climb = new WindowClimb(Vector3.Zero, new Vector3(2f, 0f, 0f), 0.9f, 2f);
            Assert.AreEqual(Vector3.Zero, climb.Feet);
            climb.Tick(1f);
            Assert.AreEqual(1f, climb.Feet.X, 0.001f);
            Assert.AreEqual(0.9f, climb.Feet.Y, 0.001f);
            Assert.IsFalse(climb.IsDone);
            climb.Tick(5f);
            Assert.IsTrue(climb.IsDone);
            Assert.AreEqual(2f, climb.Feet.X, 0.001f);
            Assert.AreEqual(0f, climb.Feet.Y, 0.001f);
        }

        [TestCase(0f, 0)]
        [TestCase(0.34f, 2)]
        [TestCase(0.5f, 3)]
        [TestCase(1f, 6)]
        public void TheClimbersAreAFixedShareOfTheMutants(float share, int climbersOutOfSix)
        {
            var climbers = new EvenShare(share);
            Assert.AreEqual(climbersOutOfSix, Enumerable.Range(0, 6).Count(_ => climbers.TakesNext()));
        }

        [Test]
        public void SettingsRefuseNonsense()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WindowSettings().WithStrength(0f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WindowSettings().WithClimbing(1.1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WindowSettings().WithClimbing(0.5f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WindowSettings().WithDetours(-1f, 0f));
        }
    }
}
