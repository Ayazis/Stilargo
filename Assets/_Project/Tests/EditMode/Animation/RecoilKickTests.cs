using System;
using NUnit.Framework;
using Stilargo.Core.Animation;

namespace Stilargo.Tests.EditMode.Animation
{
    public sealed class RecoilKickTests
    {
        private const float Recovery = 0.12f;
        private const float Tolerance = 0.0001f;

        [Test]
        public void Amount_BeforeAnyShot_IsZero()
        {
            Assert.That(new RecoilKick(Recovery).Amount, Is.EqualTo(0f));
        }

        [Test]
        public void Amount_RightAfterKick_IsOne()
        {
            var kick = new RecoilKick(Recovery);
            kick.Kick();
            Assert.That(kick.Amount, Is.EqualTo(1f).Within(Tolerance));
        }

        [Test]
        public void Amount_HalfwayThroughRecovery_EasesQuadratically()
        {
            var kick = new RecoilKick(Recovery);
            kick.Kick();
            kick.Tick(Recovery / 2f);
            Assert.That(kick.Amount, Is.EqualTo(0.25f).Within(Tolerance));
        }

        [Test]
        public void Amount_AfterRecovery_IsZero()
        {
            var kick = new RecoilKick(Recovery);
            kick.Kick();
            kick.Tick(Recovery * 2f);
            Assert.That(kick.Amount, Is.EqualTo(0f));
        }

        [Test]
        public void Constructor_NoRecoveryTime_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RecoilKick(0f));
        }
    }
}
