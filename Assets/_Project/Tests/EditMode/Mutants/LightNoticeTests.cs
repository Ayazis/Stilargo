using System;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Mutants;

namespace Stilargo.Tests.EditMode.Mutants
{
    public sealed class LightNoticeTests
    {
        private static readonly Vector3 Lamp = new Vector3(0f, 0f, -5f);

        private MutantMind _mind;
        private LightNotice _notice;

        [SetUp]
        public void SetUp()
        {
            var settings = new MutantSettings();
            _mind = new MutantMind(new MutantSenses(settings, new FakeSightLine(), new FakeShelters()), settings, Array.Empty<ICombatTarget>());
            _notice = new LightNotice(_mind, new LightSettings().WithNotice(8f, 0.5f));
        }

        [Test]
        public void AQuickSweepPassesUnnoticed()
        {
            _notice.Tick(Lamp, 0.3f);
            _notice.Tick(null, 0.3f);
            _notice.Tick(Lamp, 0.3f);
            Assert.AreEqual(MutantAlert.Calm, _mind.Alert);
        }

        [Test]
        public void LightThatStaysOnItIsLookedInto()
        {
            _notice.Tick(Lamp, 0.3f);
            _notice.Tick(Lamp, 0.3f);
            Assert.AreEqual(MutantAlert.Investigating, _mind.Alert);
            Assert.AreEqual(Lamp, _mind.SearchPoint);
        }

        [TestCase(0f, 6f, true)]
        [TestCase(3f, 6f, true)]
        [TestCase(6f, 3f, false)]
        [TestCase(0f, 9f, false)]
        [TestCase(0f, -2f, false)]
        public void ABeamReachesWhatIsAheadAndNear(float east, float north, bool isReached)
        {
            var beam = new LightBeam(Vector3.Zero, Vector3.UnitZ, 74f, 8f);
            Assert.AreEqual(isReached, beam.Reaches(new Vector3(east, 0f, north)));
        }

        [Test]
        public void TheSwitchOnlyWorksWithAFlashlight()
        {
            var gear = new SurvivorGear(new GearSettings());
            gear.SwitchLight(true);
            Assert.IsFalse(gear.IsLightOn);

            gear.TakeFlashlight();
            Assert.IsTrue(gear.IsLightOn, "It lies there switched on.");
            gear.SwitchLight(false);
            Assert.IsFalse(gear.IsLightOn);
        }
    }
}
