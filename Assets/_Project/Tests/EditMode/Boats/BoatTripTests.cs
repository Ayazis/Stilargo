using System;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.Boats;

namespace Stilargo.Tests.EditMode.Boats
{
    public sealed class BoatTripTests
    {
        private const float Seconds = 22f;
        private const float Step = 0.05f;
        private const float Tolerance = 0.001f;

        private static float[] Moments()
        {
            return Enumerable.Range(0, (int)(Seconds / Step) + 1).Select(index => index * Step).ToArray();
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void EveryoneGoesFromOneLandingToTheOtherWithoutJumps(int riders)
        {
            var trip = new BoatTrip(riders, Seconds);
            for (int rider = 0; rider < riders; rider++)
            {
                RiderMotion before = trip.MotionOf(rider, 0f);
                Assert.AreEqual(-BoatGangway.LandingMetres, before.AlongMetres, Tolerance);
                foreach (float moment in Moments())
                {
                    RiderMotion now = trip.MotionOf(rider, moment);
                    Assert.Less(Math.Abs(now.AlongMetres - before.AlongMetres), 0.1f, $"Rider {rider} jumps at {moment:0.00} s.");
                    Assert.Less(Math.Abs(now.HeightMetres - before.HeightMetres), 0.13f, $"Rider {rider} leaps at {moment:0.00} s.");
                    before = now;
                }

                Assert.AreEqual(BoatGangway.LandingMetres, before.AlongMetres, Tolerance);
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void TheBoatOnlyMovesWhileEveryoneSits(int riders)
        {
            var trip = new BoatTrip(riders, Seconds);
            foreach (float moment in Moments().Where(moment => trip.Sailed(moment) > 0f && trip.Sailed(moment) < 1f))
            {
                for (int rider = 0; rider < riders; rider++)
                {
                    Assert.AreEqual(1f, trip.MotionOf(rider, moment).Sitting, Tolerance);
                }
            }

            Assert.AreEqual(0f, trip.Sailed(0f));
            Assert.AreEqual(1f, trip.Sailed(Seconds));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void ExactlyOneRowsAndLooksBack(int riders)
        {
            var trip = new BoatTrip(riders, Seconds);
            float midstream = Moments().First(moment => trip.Sailed(moment) > 0.5f);
            RiderMotion rower = Enumerable.Range(0, riders).Select(rider => trip.MotionOf(rider, midstream)).Single(motion => motion.IsRowing);
            Assert.AreEqual(-1, rower.Facing);
            Assert.AreEqual(1f, trip.OarsOut(midstream), Tolerance);
        }

        [Test]
        public void NobodyWalksThroughSomeoneElse()
        {
            var trip = new BoatTrip(BoatTrip.MostRiders, Seconds);
            foreach (float moment in Moments())
            {
                float[] places = Enumerable.Range(0, BoatTrip.MostRiders).Select(rider => trip.MotionOf(rider, moment).AlongMetres).ToArray();
                bool areAllOnTheirWay = places.All(place => Math.Abs(place) < BoatGangway.LandingMetres);
                Assert.IsTrue(!areAllOnTheirWay || (places[0] > places[1] && places[1] > places[2]), $"Out of order at {moment:0.00} s.");
            }
        }

        [Test]
        public void AFetchedBoatComesWithItsOarsInside()
        {
            var trip = new BoatTrip(0, Seconds);
            Assert.AreEqual(0.5f, trip.Sailed(Seconds / 2f), Tolerance);
            Assert.AreEqual(0f, trip.OarsOut(Seconds / 2f));
        }

        [Test]
        public void ACrossingTooShortToGetInAndOutIsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => BoatTrip.RequireTimeFor(BoatTrip.MostRiders, 12f));
            Assert.Throws<ArgumentOutOfRangeException>(() => BoatTrip.RequireTimeFor(BoatTrip.MostRiders + 1, Seconds));
        }

        [Test]
        public void TheBladesPullTheBoatForwardWhileTheyAreInTheWater()
        {
            const float StrokeStep = 0.02f;
            OarStroke before = OarStroke.At(0f);
            for (float moment = StrokeStep; moment < 10f; moment += StrokeStep)
            {
                OarStroke now = OarStroke.At(moment);
                if (before.InWater > 0.5f && now.InWater > 0.5f)
                {
                    Assert.LessOrEqual(now.SweepDegrees, before.SweepDegrees + Tolerance);
                }

                before = now;
            }
        }
    }
}
