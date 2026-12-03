using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Sound;
using Stilargo.Tests.EditMode.Combat;

namespace Stilargo.Tests.EditMode.Sound
{
    public sealed class NoiseHearingTests
    {
        private const float Tolerance = 0.001f;

        private static readonly Vector3 Shot = new Vector3(0f, 0f, 0f);

        [Test]
        public void TryHear_ShotBeyondHearingRadius_IsNotHeard()
        {
            NoiseHearing hearing = CreateHearing(new FakeRandomSource(0f));

            bool isHeard = hearing.TryHear(Shot, Listeners(new Vector3(151f, 0f, 0f)), out _);

            Assert.That(isHeard, Is.False);
        }

        [Test]
        public void TryHear_NoListeners_IsNotHeard()
        {
            NoiseHearing hearing = CreateHearing(new FakeRandomSource(0f));

            Assert.That(hearing.TryHear(Shot, Listeners(), out _), Is.False);
        }

        [Test]
        public void TryHear_IgnoresHeightWhenMeasuringDistance()
        {
            NoiseHearing hearing = CreateHearing(new FakeRandomSource(0f));

            bool isHeard = hearing.TryHear(Shot, Listeners(new Vector3(100f, 500f, 0f)), out _);

            Assert.That(isHeard, Is.True);
        }

        [Test]
        public void TryHear_ErrorGrowsWithDistanceToNearestListener()
        {
            NoiseHearing hearing = CreateHearing(new FakeRandomSource(0f));

            hearing.TryHear(Shot, Listeners(new Vector3(140f, 0f, 0f), new Vector3(0f, 0f, 100f)), out HeardNoise noise);

            Assert.That(noise.ErrorRadiusMetres, Is.EqualTo(15f).Within(Tolerance));
        }

        [Test]
        public void TryHear_CloseShot_UsesMinimumError()
        {
            NoiseHearing hearing = CreateHearing(new FakeRandomSource(0f));

            hearing.TryHear(Shot, Listeners(new Vector3(5f, 0f, 0f)), out HeardNoise noise);

            Assert.That(noise.ErrorRadiusMetres, Is.EqualTo(3f).Within(Tolerance));
        }

        [Test]
        public void TryHear_OffsetsPositionWithinErrorRadius()
        {
            // Angle 0 and full radius: the guess lands exactly on the error circle along +X.
            NoiseHearing hearing = CreateHearing(new FakeRandomSource(0f, 0f, 1f));

            hearing.TryHear(Shot, Listeners(new Vector3(100f, 0f, 0f)), out HeardNoise noise);

            Assert.That(noise.Position.X, Is.EqualTo(15f).Within(Tolerance));
            Assert.That(noise.Position.Z, Is.EqualTo(0f).Within(Tolerance));
        }

        private static NoiseHearing CreateHearing(FakeRandomSource random)
        {
            return new NoiseHearing(new NoiseSettings(), random);
        }

        private static IReadOnlyList<Vector3> Listeners(params Vector3[] positions)
        {
            return positions;
        }
    }
}
