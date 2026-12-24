using System;
using NUnit.Framework;
using Stilargo.Core.Rendering;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class FlashlightLightTests
    {
        private static readonly LampLight Lamp = new LampLight(1000f, 10f, 3000f);

        [TestCase(0f, 0.5f)]
        [TestCase(171f, 0.5f)]
        [TestCase(float.NaN, 0.5f)]
        [TestCase(50f, -0.1f)]
        [TestCase(50f, 1.1f)]
        public void Beam_OutOfRange_Throws(float coneDegrees, float innerShare)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SpotBeam(Lamp, coneDegrees, innerShare));
        }

        [Test]
        public void Beam_WithAnotherCone_KeepsItsLamp()
        {
            SpotBeam wide = new SpotBeam(Lamp, 50f, 0.4f).WithCone(100f);

            Assert.AreEqual((100f, 0.4f), (wide.ConeDegrees, wide.InnerConeShare));
            Assert.AreSame(Lamp, wide.Lamp);
        }

        [TestCase(-1f, 1f)]
        [TestCase(91f, 1f)]
        [TestCase(5f, -1f)]
        public void Flashlight_OutOfRange_Throws(float tiltDegrees, float lensNits)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FlashlightLight(new SpotBeam(Lamp, 50f, 0.4f), tiltDegrees, lensNits));
        }

        [TestCase(-0.1f, 1f)]
        [TestCase(1.1f, 1f)]
        [TestCase(1f, float.NaN)]
        public void Darkness_OutOfRange_Throws(float ambientShare, float windowShare)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HouseDarkness(ambientShare, windowShare));
        }

        [Test]
        public void EveningWithoutFlashlightValues_StillHasALitOne()
        {
            Assert.IsTrue(new EveningLight(12f, 12500f, 1f).Flashlight.Beam.Lamp.IsOn);
        }
    }
}
