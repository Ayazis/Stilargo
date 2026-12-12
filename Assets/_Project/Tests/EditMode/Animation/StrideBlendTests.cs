using System;
using NUnit.Framework;
using Stilargo.Core.Animation;

namespace Stilargo.Tests.EditMode.Animation
{
    public sealed class StrideBlendTests
    {
        private const float Tolerance = 0.001f;
        private const float MaxWalkRate = 1.5f;

        private static readonly Gait Walk = new Gait(1f, 1.4f);
        private static readonly Gait Jog = new Gait(5f, 1f);

        private static StrideBlend Blend => new StrideBlend(Walk, Jog, MaxWalkRate);

        [Test]
        public void JogWeight_IsNoneUpToTheFastestWalk()
        {
            Assert.AreEqual(0f, Blend.JogWeight(Walk.MetresPerSecond * MaxWalkRate), Tolerance);
        }

        [Test]
        public void JogWeight_IsAllAtAJog()
        {
            Assert.AreEqual(1f, Blend.JogWeight(Jog.MetresPerSecond), Tolerance);
        }

        [Test]
        public void PlaybackRate_SpeedsUpTheWalkAlone()
        {
            Assert.AreEqual(1.4f, Blend.PlaybackRate(1.4f), Tolerance);
        }

        [Test]
        public void PlaybackRate_BetweenTheGaits_CoversTheSpeedWithTheMixedStride()
        {
            const float Speed = 3f;
            float weight = Blend.JogWeight(Speed);

            float stride = Walk.StrideMetres + ((Jog.StrideMetres - Walk.StrideMetres) * weight);
            float seconds = Walk.CycleSeconds + ((Jog.CycleSeconds - Walk.CycleSeconds) * weight);
            Assert.AreEqual(Speed, Blend.PlaybackRate(Speed) * stride / seconds, Tolerance);
        }

        [Test]
        public void PlaybackRate_ScalesTheJogBeyondItsSpeed()
        {
            Assert.AreEqual(1.2f, Blend.PlaybackRate(6f), Tolerance);
        }

        [Test]
        public void StrideBlend_RejectsAJogNoFasterThanTheFastestWalk()
        {
            Assert.That(() => new StrideBlend(Walk, new Gait(1.5f, 1f), MaxWalkRate), Throws.InstanceOf<ArgumentException>());
        }

        [Test]
        public void StrideBlend_RejectsASlowedMaximumWalkRate()
        {
            Assert.That(() => new StrideBlend(Walk, Jog, 0.9f), Throws.InstanceOf<ArgumentOutOfRangeException>());
        }
    }
}
