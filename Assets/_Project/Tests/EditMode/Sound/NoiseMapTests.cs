using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Sound;

namespace Stilargo.Tests.EditMode.Sound
{
    public sealed class NoiseMapTests
    {
        private const float Tolerance = 0.001f;
        private const float PulseSeconds = 4f;
        private const float MergeRadius = 12f;

        private NoiseMap _map;

        [SetUp]
        public void SetUp()
        {
            _map = new NoiseMap(new NoiseSettings().WithPulseDuration(PulseSeconds).WithMergeRadius(MergeRadius));
        }

        [Test]
        public void Report_FarApartNoises_AddSeparatePulses()
        {
            _map.Report(Noise(0f, 5f));
            _map.Report(Noise(50f, 5f));

            Assert.That(_map.Pulses.Count, Is.EqualTo(2));
        }

        [Test]
        public void Report_NearbyNoise_MergesKeepingSmallerErrorAndNewerPosition()
        {
            _map.Report(Noise(0f, 4f));
            _map.Report(Noise(10f, 8f));

            Assert.That(_map.Pulses.Count, Is.EqualTo(1));
            Assert.That(_map.Pulses[0].Position.X, Is.EqualTo(10f).Within(Tolerance));
            Assert.That(_map.Pulses[0].ErrorRadiusMetres, Is.EqualTo(4f).Within(Tolerance));
        }

        [Test]
        public void Report_Merge_ResetsAge()
        {
            _map.Report(Noise(0f, 4f));
            _map.Tick(3f);

            _map.Report(Noise(1f, 4f));

            Assert.That(_map.Pulses[0].RemainingFraction, Is.EqualTo(1f).Within(Tolerance));
        }

        [Test]
        public void Tick_FadesRemainingFraction()
        {
            _map.Report(Noise(0f, 4f));

            _map.Tick(1f);

            Assert.That(_map.Pulses[0].RemainingFraction, Is.EqualTo(0.75f).Within(Tolerance));
        }

        [Test]
        public void Tick_DropsExpiredPulses()
        {
            _map.Report(Noise(0f, 4f));

            _map.Tick(PulseSeconds);

            Assert.That(_map.Pulses, Is.Empty);
        }

        private static HeardNoise Noise(float x, float errorMetres)
        {
            return new HeardNoise(new Vector3(x, 0f, 0f), errorMetres);
        }
    }
}
