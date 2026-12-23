using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Fog;
using Stilargo.Core.Sound;
using Stilargo.Tests.EditMode.Combat;

namespace Stilargo.Tests.EditMode.Sound
{
    public sealed class SoundAudienceTests
    {
        private static readonly Vector3 Source = new Vector3(20f, 0f, 20f);

        private SoundPropagation _sounds;
        private Sight _sight;
        private FakeCombatTarget _soldier;
        private SoundAudience _audience;

        [SetUp]
        public void Prepare()
        {
            _sounds = new SoundPropagation(new WorldSoundSpace(new VisibilityGrid(40, 40, 1f), 1.6f), new SoundTravelSettings());
            _sight = new Sight();
            _soldier = new FakeCombatTarget(Source + (5f * Vector3.UnitX), 100f);
            _audience = new SoundAudience(_sight, new[] { _soldier });
        }

        [Test]
        public void AnUnseenSoundIsNoticedOnlyWhereALivingSoldierHearsIt()
        {
            Assert.IsFalse(_audience.Notices(_sounds.Spread(Source, 4f)));
            Assert.IsTrue(_audience.Notices(_sounds.Spread(Source, 6f)));

            _soldier.TakeDamage(1000f);
            Assert.IsFalse(_audience.Notices(_sounds.Spread(Source, 6f)));
        }

        [Test]
        public void ASoundInSightIsAlwaysNoticed()
        {
            _sight.IsClear = true;
            Assert.IsTrue(_audience.Notices(_sounds.Spread(Source, 1f)));
        }

        [Test]
        public void AnUnseenGunshotIsLeftToTheRoughNoisePulse()
        {
            Assert.IsFalse(_audience.Notices(_sounds.Spread(Source, 20f, 10f)));
        }

        private sealed class Sight : IVisibilityQuery
        {
            public bool IsClear { get; set; }

            public bool IsVisible(Vector3 position)
            {
                return IsClear;
            }
        }
    }
}
