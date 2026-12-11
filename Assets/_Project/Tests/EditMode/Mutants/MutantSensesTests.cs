using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Mutants;
using Stilargo.Tests.EditMode.Combat;

namespace Stilargo.Tests.EditMode.Mutants
{
    public sealed class MutantSensesTests
    {
        private const float HumanHealth = 100f;
        private const float ViewAngleDegrees = 120f;
        private const float AlertSeconds = 4f;
        private const float ProvokedSeconds = 12f;

        private FakeSightLine _sightLine;
        private FakeShelters _shelters;

        // NUnit reuses one fixture instance for all tests, so the fakes must be fresh per test.
        [SetUp]
        public void CreateFakes()
        {
            _sightLine = new FakeSightLine();
            _shelters = new FakeShelters();
        }

        private MutantSenses CreateSenses()
        {
            var settings = new MutantSettings().WithSenses(ViewAngleDegrees, AlertSeconds, ProvokedSeconds);
            var senses = new MutantSenses(settings, _sightLine, _shelters);
            senses.Face(Vector3.UnitZ);
            return senses;
        }

        private static FakeCombatTarget HumanAt(float x, float z)
        {
            return new FakeCombatTarget(new Vector3(x, 0f, z), HumanHealth);
        }

        [Test]
        public void Allows_PreyAhead()
        {
            Assert.IsTrue(CreateSenses().Allows(Vector3.Zero, HumanAt(0f, 10f)));
        }

        [Test]
        public void Allows_NotPreyBehindACalmMutant()
        {
            Assert.IsFalse(CreateSenses().Allows(Vector3.Zero, HumanAt(0f, -10f)));
        }

        [Test]
        public void Allows_NotPreyBeyondTheEdgeOfTheCone()
        {
            Assert.IsFalse(CreateSenses().Allows(Vector3.Zero, HumanAt(10f, 1f)));
        }

        [Test]
        public void Allows_NotPreyBehindABuilding()
        {
            _sightLine.IsBlocked = true;

            Assert.IsFalse(CreateSenses().Allows(Vector3.Zero, HumanAt(0f, 10f)));
        }

        [Test]
        public void Allows_PreyBehindAnAlertMutant()
        {
            MutantSenses senses = CreateSenses();
            senses.Spot(Vector3.Zero, new List<ICombatTarget> { HumanAt(0f, 10f) });

            Assert.IsTrue(senses.Allows(Vector3.Zero, HumanAt(0f, -10f)));
        }

        [Test]
        public void Alertness_WearsOffAfterItsMemory()
        {
            MutantSenses senses = CreateSenses();
            senses.Spot(Vector3.Zero, new List<ICombatTarget> { HumanAt(0f, 10f) });

            senses.Tick(AlertSeconds + 0.1f);

            Assert.IsFalse(senses.IsAlert);
            Assert.IsFalse(senses.Allows(Vector3.Zero, HumanAt(0f, -10f)));
        }

        [Test]
        public void Allows_NotASoldierInABuildingWhileCalm()
        {
            FakeCombatTarget garrisoned = HumanAt(0f, 10f);
            _shelters.Sheltered.Add(garrisoned);

            Assert.IsFalse(CreateSenses().Allows(Vector3.Zero, garrisoned));
        }

        [Test]
        public void Allows_ASoldierInABuildingOnceProvoked()
        {
            FakeCombatTarget garrisoned = HumanAt(0f, -10f);
            _shelters.Sheltered.Add(garrisoned);
            MutantSenses senses = CreateSenses();

            senses.Provoke();

            Assert.IsTrue(senses.Allows(Vector3.Zero, garrisoned));
        }

        [Test]
        public void Provocation_WearsOffAfterItsMemory()
        {
            FakeCombatTarget garrisoned = HumanAt(0f, 10f);
            _shelters.Sheltered.Add(garrisoned);
            MutantSenses senses = CreateSenses();
            senses.Provoke();

            senses.Tick(ProvokedSeconds + 0.1f);

            Assert.IsFalse(senses.Allows(Vector3.Zero, garrisoned));
        }

        [Test]
        public void Spot_IgnoresPreyOutOfSightRange()
        {
            MutantSenses senses = CreateSenses();
            float beyondSight = MutantSettings.DefaultSightRangeMetres + 1f;

            Assert.IsFalse(senses.Spot(Vector3.Zero, new List<ICombatTarget> { HumanAt(0f, beyondSight) }));
        }

        [Test]
        public void Allows_NotTheDead()
        {
            FakeCombatTarget human = HumanAt(0f, 10f);
            human.TakeDamage(HumanHealth);

            Assert.IsFalse(CreateSenses().Allows(Vector3.Zero, human));
        }
    }
}
