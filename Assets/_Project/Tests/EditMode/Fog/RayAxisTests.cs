using System;
using NUnit.Framework;
using Stilargo.Core.Fog;

namespace Stilargo.Tests.EditMode.Fog
{
    public sealed class RayAxisTests
    {
        // Longer than any ray the game traces: 60 m of sight over 0.5 m fog cells is 120 steps.
        private const int MaxSteps = 250;

        [Test]
        public void EveryStep_MatchesMathRound_ForEveryDeltaUpToMaxSteps()
        {
            for (int steps = 1; steps <= MaxSteps; steps++)
            {
                for (int delta = -steps; delta <= steps; delta++)
                {
                    AssertMatchesMathRound(delta, steps);
                }
            }
        }

        // Each of these lands exactly on a half after the given step: 0.5, 1.5, 2.5, -0.5, -1.5.
        [TestCase(1, 2, 1, 0)]
        [TestCase(3, 4, 2, 2)]
        [TestCase(5, 6, 3, 2)]
        [TestCase(-1, 2, 1, 0)]
        [TestCase(-3, 4, 2, -2)]
        public void Halves_RoundToEven(int delta, int steps, int step, int expected)
        {
            var axis = new RayAxis(delta, steps);
            int offset = 0;
            for (int i = 0; i < step; i++)
            {
                offset = axis.Next();
            }

            Assert.AreEqual(expected, offset);
        }

        private static void AssertMatchesMathRound(int delta, int steps)
        {
            var axis = new RayAxis(delta, steps);
            for (int step = 1; step <= steps; step++)
            {
                int expected = (int)Math.Round((double)delta * step / steps);
                int actual = axis.Next();
                if (actual != expected)
                {
                    Assert.Fail($"delta {delta}, steps {steps}, step {step}: {actual} but Math.Round gives {expected}.");
                }
            }
        }
    }
}
