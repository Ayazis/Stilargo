using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;

namespace Stilargo.Tests.EditMode.Combat
{
    public sealed class LureFlightTests
    {
        private static readonly Vector3 Hand = Vector3.UnitY * 1.5f;
        private static readonly Vector3 Target = Vector3.UnitX * 9f;

        [Test]
        public void BottleLeavesThePackAtReleaseAndMakesNoiseOnlyOnceAtLanding()
        {
            var pack = new SurvivorGear(new GearSettings());
            pack.TryPack(PackItem.Bottle);
            pack.TryPack(PackItem.Bottle);
            var bottle = new LureFlight(Target, pack);
            int impacts = 0;
            bottle.Landed += landing =>
            {
                impacts++;
                Assert.AreEqual(Target, landing.Position);
                Assert.AreEqual(pack.Settings.BottleNoise, landing.NoiseRadius(new StealthSettings()));
            };
            bottle.Advance(3f, null);
            Assert.AreEqual(2, pack.Bottles);
            Assert.IsTrue(bottle.Release(Hand));
            Assert.IsFalse(bottle.Release(Hand));
            Assert.AreEqual(1, pack.Bottles);
            bottle.Advance(0.42f, null);
            Assert.Greater(bottle.Position.Y, Hand.Y);
            Assert.AreEqual(0, impacts);
            bottle.Advance(2f, null);
            bottle.Advance(2f, null);
            Assert.AreEqual(1, impacts);
        }

        [Test]
        public void PebbleHitsTheFirstObstructionEvenWhenTheAimPointIsFartherAway()
        {
            var pebble = new LureFlight(Target, null);
            var wall = new Vector3(3f, 2f, 0f);
            int impacts = 0;
            pebble.Landed += landing => impacts++;
            Assert.IsTrue(pebble.Release(Hand));
            pebble.Advance(0.5f, (a, b) => a.X < wall.X && b.X >= wall.X ? wall : null);
            pebble.Advance(1f, null);
            Assert.AreEqual(wall, pebble.Position);
            Assert.AreEqual(1, impacts);
            Assert.IsFalse(pebble.IsBottle);
            Assert.AreEqual(StealthSettings.DefaultLureNoise, pebble.NoiseRadius(new StealthSettings()));
        }

        [Test]
        public void NoBottleMeansNoFlightOrImpact()
        {
            var flight = new LureFlight(Target, new SurvivorGear(new GearSettings()));
            Assert.IsFalse(flight.Release(Hand));
            flight.Advance(2f, null);
            Assert.IsFalse(flight.HasLanded);
        }

        [Test]
        public void SameArcAtDifferentFrameRatesAndElevations()
        {
            var target = Target + 3.5f * Vector3.UnitY;
            var first = new LureFlight(target, null);
            var second = new LureFlight(target, null);
            first.Release(Hand);
            second.Release(Hand);
            first.Advance(0.5f, null);
            for (int i = 0; i < 50; i++)
            {
                second.Advance(0.01f, null);
            }

            Assert.Less(Vector3.Distance(first.Position, second.Position), 0.0001f);
            second.Advance(1f, null);
            Assert.AreEqual(target, second.Position);
        }
    }
}
