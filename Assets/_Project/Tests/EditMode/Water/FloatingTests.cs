using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Water;

namespace Stilargo.Tests.EditMode.Water
{
    public sealed class FloatingTests
    {
        private const float FrameSeconds = 1f / 60f;
        private static readonly (float, float) Hull = (4f, 1.4f);

        [Test]
        public void Hull_LiftsItsBowAndPortSideWithTheWater()
        {
            var water = new HullWater((0.2f, 0f), (0.1f, 0f), Hull);

            Assert.AreEqual(0.075f, water.LevelMetres, 1e-5f);
            Assert.Greater(water.PitchDegrees, 0f);
            Assert.Greater(water.RollDegrees, water.PitchDegrees);
        }

        [Test]
        public void Floater_SwingsPastTheWaterAndThenSettlesOnIt()
        {
            var floater = new Floater(1.7f, 0.18f);
            var raised = new HullWater((0.1f, 0.1f), (0.1f, 0.1f), Hull);
            float highest = 0f;
            for (int frame = 0; frame < 1200; frame++)
            {
                floater.Tick(raised, FrameSeconds);
                highest = Math.Max(highest, floater.HeaveMetres);
            }

            Assert.Greater(highest, 0.12f);
            Assert.AreEqual(0.1f, floater.HeaveMetres, 1e-3f);
        }

        [Test]
        public void Floater_StaysSteadyThroughALongFrame()
        {
            var floater = new Floater(0.8f, 0.12f);

            floater.Tick(new HullWater((0.1f, 0.1f), (0.1f, 0.1f), Hull), 0.5f);

            Assert.Less(Math.Abs(floater.HeaveMetres), 0.25f);
        }

        [Test]
        public void Drifter_SlidesDownTheWavesAndStopsAtTheBank()
        {
            var pond = new GroundRect(0f, 0f, 6f, 6f);
            var bottle = new Drifter(pond, new Vector2(3f, 3f));

            bottle.Tick(new Vector2(0.1f, 0f), 0.5f);
            Assert.Less(bottle.Place.X, 3f);
            Assert.AreEqual(3f, bottle.Place.Y, 1e-5f);

            for (int frame = 0; frame < 600; frame++)
            {
                bottle.Tick(new Vector2(0.1f, 0f), FrameSeconds);
            }

            Assert.IsTrue(pond.Contains(bottle.Place.X, bottle.Place.Y));
        }

        [Test]
        public void Spray_FallsBackRoundTheSplash()
        {
            SplashSettings splash = new SplashSettings(0.4f, 0.2f).WithSpray(40, 3f);

            IReadOnlyList<SprayDroplet> drops = SprayPlan.For(splash, new Random(4));

            Assert.AreEqual(40, drops.Count);
            foreach (SprayDroplet drop in drops)
            {
                Assert.Greater(drop.Velocity.Y, 0f);
                Assert.LessOrEqual(drop.Velocity.Length(), 3.001f);
                Assert.AreEqual(0f, (drop.Velocity.Y * drop.FallSeconds) - (SprayPlan.GravityMetresPerSecondSquared * drop.FallSeconds * drop.FallSeconds * 0.5f), 1e-4f);
                Assert.Less(drop.Reach.Length(), 1f);
            }
        }

        [Test]
        public void Water_RestsOnceItsWavesAndDuckweedHaveSettled()
        {
            var rest = new WaveRest(new WaterWavesSettings().WithWaves(1f, 1f, 0f).WithSurface(1f, 1f, 9f));
            Assert.IsTrue(rest.IsCalm);

            rest.Disturb();
            rest.Tick(8.9f);
            Assert.IsFalse(rest.IsCalm);

            rest.Tick(0.2f);
            Assert.IsTrue(rest.IsCalm);
        }
    }
}
