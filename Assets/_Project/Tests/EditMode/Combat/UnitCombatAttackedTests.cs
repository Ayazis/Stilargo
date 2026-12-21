using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Targeting;

namespace Stilargo.Tests.EditMode.Combat
{
    public sealed class UnitCombatAttackedTests
    {
        private UnitCombat _combat;

        [SetUp]
        public void SetUp()
        {
            _combat = new UnitCombat(new Weapon(new WeaponSettings(1f, 1f, 1f)), new NearestTargetPriority(), new CombatAwareness(5f));
        }

        [TestCase(Posture.Crouched)]
        [TestCase(Posture.Prone)]
        public void AnIdleSoldierHitWhileSneakingStandsUpToFightBack(Posture posture)
        {
            _combat.Movement.Choose(posture);
            _combat.RespondToAttack(false);
            Assert.AreEqual(Posture.Standing, _combat.Movement.Current);
        }

        [Test]
        public void ASoldierFollowingAnOrderKeepsHisPosture()
        {
            _combat.Movement.Choose(Posture.Crouched);
            _combat.RespondToAttack(true);
            Assert.AreEqual(Posture.Crouched, _combat.Movement.Current);
        }
    }
}
