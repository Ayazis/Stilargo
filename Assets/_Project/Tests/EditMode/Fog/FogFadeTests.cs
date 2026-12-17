using NUnit.Framework;
using Stilargo.Core.Fog;

namespace Stilargo.Tests.EditMode.Fog
{
    public sealed class FogFadeTests
    {
        private const float Tolerance = 0.0001f;
        private const float RefreshInterval = 0.05f;

        [Test]
        public void FirstState_ShowsAtOnce()
        {
            var fade = new FogFade(RefreshInterval);

            fade.Restart(10f);

            Assert.AreEqual(1f, fade.FractionAt(10f), Tolerance);
        }

        [Test]
        public void NextState_FadesOverOneRefreshIntervalEvenAfterALateRefresh()
        {
            var fade = new FogFade(RefreshInterval);
            fade.Restart(10d);

            fade.Restart(10.2d);

            Assert.AreEqual(0f, fade.FractionAt(10.2d), Tolerance);
            Assert.AreEqual(0.5f, fade.FractionAt(10.225d), Tolerance);
            Assert.AreEqual(1f, fade.FractionAt(10.25d), Tolerance);
        }

        [Test]
        public void Fraction_StaysAtOneAfterTheFade()
        {
            var fade = new FogFade(RefreshInterval);
            fade.Restart(10f);
            fade.Restart(10.2f);

            Assert.AreEqual(1f, fade.FractionAt(20f), Tolerance);
        }

        [Test]
        public void TwoStatesAtTheSameMoment_ShowTheNewestAtOnce()
        {
            var fade = new FogFade(RefreshInterval);
            fade.Restart(10f);

            fade.Restart(10f);

            Assert.AreEqual(1f, fade.FractionAt(10f), Tolerance);
        }

        [Test]
        public void BeforeAnyState_ShowsTheNewest()
        {
            Assert.AreEqual(1f, new FogFade(RefreshInterval).FractionAt(5f), Tolerance);
        }
    }
}
