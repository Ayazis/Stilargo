using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Stances;
using Stilargo.Core.Combat.Targeting;

namespace Stilargo.Tests.EditMode.Combat
{
    public sealed class UnitCombatSightingTests
    {
        private const float SightRange = 15f;
        private const float DeltaSeconds = 0.1f;
        private const float TargetHealth = 100f;

        private readonly List<ICombatTarget> _sighted = new List<ICombatTarget>();
        private UnitCombat _combat;

        [SetUp]
        public void SetUp()
        {
            var weapon = new Weapon(new WeaponSettings(10f, 5f, 1f));
            _combat = new UnitCombat(weapon, new NearestTargetPriority(), new CombatAwareness(SightRange));
            _combat.SetStance(new FakeStance(StanceAction.Idle));
            _combat.EnemySighted += _sighted.Add;
            _sighted.Clear();
        }

        [Test]
        public void EnemyComingIntoView_IsReportedOnce()
        {
            FakeCombatTarget enemy = TargetAt(10f);

            Tick(enemy);
            Tick(enemy);

            CollectionAssert.AreEqual(new[] { enemy }, _sighted);
        }

        [Test]
        public void EnemyOutOfRange_IsNotReported()
        {
            Tick(TargetAt(SightRange + 1f));

            Assert.IsEmpty(_sighted);
        }

        [Test]
        public void EnemyLeavingAndComingBack_IsReportedAgain()
        {
            FakeCombatTarget enemy = TargetAt(10f);

            Tick(enemy);
            enemy.Position = new Vector3(SightRange + 1f, 0f, 0f);
            Tick(enemy);
            enemy.Position = new Vector3(10f, 0f, 0f);
            Tick(enemy);

            Assert.AreEqual(2, _sighted.Count);
        }

        [Test]
        public void TwoEnemies_AreEachReported()
        {
            Tick(TargetAt(8f), TargetAt(12f));

            Assert.AreEqual(2, _sighted.Count);
        }

        private void Tick(params ICombatTarget[] enemies)
        {
            _combat.Tick(DeltaSeconds, new CombatSituation(new UnitCombatPose(Vector3.Zero, Vector3.Zero), false, enemies));
        }

        private static FakeCombatTarget TargetAt(float x)
        {
            return new FakeCombatTarget(new Vector3(x, 0f, 0f), TargetHealth);
        }
    }
}
