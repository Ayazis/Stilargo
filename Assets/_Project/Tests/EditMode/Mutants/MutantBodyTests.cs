using System;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Mutants;

namespace Stilargo.Tests.EditMode.Mutants
{
    public sealed class MutantBodyTests
    {
        private const float LieSeconds = 60f;
        private FakeFallenMutant _fallen;
        private FakeSightLine _line;
        private MutantBodies _bodies;

        [SetUp]
        public void SetUp()
        {
            _fallen = new FakeFallenMutant();
            _line = new FakeSightLine();
            _bodies = new MutantBodies(new BodySettings().WithLieTime(LieSeconds), _line);
        }

        [Test]
        public void ADeadBody_StaysForItsLieTimeAndIsThenLetGo()
        {
            _bodies.Add(_fallen);
            Assert.IsTrue(_fallen.HoldsCondition);

            _bodies.Tick(LieSeconds);

            Assert.IsFalse(_fallen.HoldsCondition);
        }

        [Test]
        public void ADeadBodyPastItsTime_StaysWhileItIsCarried()
        {
            MutantBody body = _bodies.Add(_fallen);
            body.PickUp();
            _bodies.Tick(LieSeconds);
            Assert.IsTrue(_fallen.HoldsCondition);

            body.PutDown(Vector3.Zero);
            Assert.IsFalse(_fallen.HoldsCondition);
        }

        [Test]
        public void AnUnconsciousMutant_WakesInTheOpenButNotWhenCarriedOrHidden()
        {
            _fallen.IsUnconscious = true;
            MutantBody body = _bodies.Add(_fallen);
            Assert.IsFalse(_fallen.HoldsCondition);

            body.PickUp();
            Assert.IsTrue(_fallen.HoldsCondition);

            body.Hide();
            Assert.IsTrue(_fallen.HoldsCondition);
            Assert.IsTrue(_fallen.HasVanished);
        }

        [Test]
        public void AMutantThatWokeUp_IsNoLongerABody()
        {
            _fallen.IsUnconscious = true;
            _bodies.Add(_fallen);
            _fallen.Wake();
            Assert.IsNull(_bodies.NearestTo(Vector3.Zero, 1f));

            _bodies.Tick(0f);

            Assert.IsEmpty(_bodies.All);
        }

        [Test]
        public void OnlyABodyInReachAndInSight_CanBePickedUp()
        {
            MutantBody body = _bodies.Add(_fallen);
            Assert.AreSame(body, _bodies.NearestTo(2f * Vector3.UnitX, 2.5f));
            Assert.IsNull(_bodies.NearestTo(3f * Vector3.UnitX, 2.5f));

            _line.IsBlocked = true;
            Assert.IsNull(_bodies.NearestTo(2f * Vector3.UnitX, 2.5f));
        }

        [Test]
        public void Settings_RejectBodiesSeenFromBeyondSight()
        {
            var bodies = new BodySettings().WithDiscovery(30f, 1f);

            Assert.Throws<ArgumentOutOfRangeException>(() => new MutantSettings().WithBodies(bodies));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BodySettings().WithLieTime(0f));
        }
    }
}
