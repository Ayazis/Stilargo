using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Stances;
using Stilargo.Core.Combat.Targeting;

namespace Stilargo.Tests.EditMode.Combat
{
    public sealed class ImpactTests
    {
        private UnitCombat _combat;
        private FakeCombatTarget _target;

        [SetUp]
        public void SetUp()
        {
            var weapon = new Weapon(new WeaponSettings(12f, 1.8f, 1.2f));
            _combat = new UnitCombat(weapon, new NearestTargetPriority(), new CombatAwareness(15f));
            _combat.SetStance(new AggressiveStance());
            _target = new FakeCombatTarget(Vector3.UnitX, 100f);
        }

        private void Tick(float seconds)
        {
            var pose = new UnitCombatPose(Vector3.Zero, Vector3.Zero);
            _combat.Tick(seconds, new CombatSituation(pose, false, new[] { _target }));
        }

        private void Sneak()
        {
            _combat.Carry(new SurvivorGear(new GearSettings()));
            _combat.Movement.Choose(Posture.Crouched);
            Tick(0f);
        }

        [Test]
        public void MutantTelegraphsBeforeDamageAndWaitsForNextSwing()
        {
            int starts = 0;
            int contacts = 0;
            _combat.UseMutantAttacks();
            _combat.SwingStarted += prey => starts++;
            _combat.Fired += prey => contacts++;
            Tick(0f);
            Assert.AreEqual(1, starts);
            Tick(0.5f);
            Assert.AreEqual(100f, _target.CurrentHealth);
            Tick(0.02f);
            Assert.AreEqual(88f, _target.CurrentHealth);
            Tick(0.69f);
            Assert.AreEqual(2, starts);
            Assert.AreEqual(1, contacts);
        }

        [Test]
        public void MutantCannotBiteSomeoneWhoEscapedDuringTheSwing()
        {
            _combat.UseMutantAttacks();
            Tick(0f);
            _target.Position = Vector3.UnitZ * 4f;
            Tick(0.6f);
            Assert.AreEqual(100f, _target.CurrentHealth);
            Assert.IsFalse(_combat.IsWindingUp);
        }

        [Test]
        public void AHitInterruptsTheLungeAndTheRecoveryWindowPreventsRepeatedStuns()
        {
            var reaction = new HitReaction(2f);
            _combat.UseMutantAttacks();
            _combat.ReactToHits(reaction);
            Tick(0f);
            reaction.Receive(0.05f, _combat);
            Assert.IsFalse(_combat.IsWindingUp);
            Assert.IsTrue(reaction.IsStaggered);
            Assert.Less(reaction.MoveSpeedMultiplier, 0.25f);
            Tick(0.7f);
            Assert.AreEqual(100f, _target.CurrentHealth);
            reaction.Receive(0.4f, _combat);
            Assert.IsFalse(reaction.IsActive);
            Tick(1.4f);
            reaction.Receive(0.25f, _combat);
            Assert.IsTrue(reaction.IsStaggered);
        }

        [Test]
        public void RivalFlinchesForLightDamageAndReturnsToFire()
        {
            var reaction = new HitReaction(2f);
            _combat.ReactToHits(reaction);
            reaction.Receive(0.1f, _combat);
            Assert.IsFalse(reaction.IsStaggered);
            Tick(0.1f);
            Assert.AreEqual(100f, _target.CurrentHealth);
            Tick(0.2f);
            Assert.AreEqual(88f, _target.CurrentHealth);
            Assert.AreEqual(1f, reaction.MoveSpeedMultiplier);
        }

        [Test]
        public void OutOfReachOrHiddenPunchDoesNotPlayImpactOrDealDamage()
        {
            Sneak();
            _combat.Struck += point => Assert.Fail("Unexpected hit");
            _combat.StrikeNoiseMade += (point, radius) => Assert.Fail("Unexpected noise");
            Assert.IsTrue(_combat.TryStrike(Vector3.Zero, _target));
            _target.Position = Vector3.UnitX * 5f;
            Tick(1f);
            _target.Position = Vector3.UnitX;
            Assert.IsTrue(_combat.TryStrike(Vector3.Zero, _target));
            _combat.UseTargetFilter(new RejectAllTargets());
            Tick(0.2f);
            Assert.AreEqual(100f, _target.CurrentHealth);
        }

        [Test]
        public void AnEmptyMagazineReloadsByItselfWhenRoundsAreInReserve()
        {
            var gear = new SurvivorGear(new GearSettings().WithRifle(1, 6, 2f));
            _combat.Carry(gear);
            gear.TakeRifle();
            gear.StoreRounds(6);
            Tick(0.1f);
            Assert.AreEqual(0, gear.Loaded);
            Tick(0.1f);
            Assert.IsTrue(gear.IsReloading);
            Tick(2.1f);
            Assert.AreEqual(5, gear.Reserve);
        }

        [Test]
        public void AnEmptyMagazineWithNoReserveDoesNotStartReloading()
        {
            var gear = new SurvivorGear(new GearSettings().WithRifle(1, 6, 2f));
            _combat.Carry(gear);
            gear.TakeRifle();
            Tick(0.1f);
            Assert.AreEqual(0, gear.Loaded);
            Tick(0.1f);
            Assert.IsFalse(gear.IsReloading);
        }

        [Test]
        public void AnInterruptedOrSwitchedAttackCannotResolveLater()
        {
            Sneak();
            Assert.IsTrue(_combat.TryStrike(Vector3.Zero, _target));
            _combat.Interrupt();
            Tick(2f);
            Assert.IsTrue(_combat.TryStrike(Vector3.Zero, _target));
            _combat.Gear.TakePistol();
            Tick(2f);
            Assert.AreEqual(100f, _target.CurrentHealth);
        }

        [Test]
        public void RearActionsRecheckTheOpeningOnlyAtContact()
        {
            Sneak();
            int checks = 0;
            Assert.IsTrue(_combat.TryKnockOut(_target, () => checks++));
            Tick(0.1f);
            Assert.AreEqual(0, checks);
            Tick(1f);
            Assert.AreEqual(1, checks);
            _combat.Gear.TakeKnife();
            Assert.IsTrue(_combat.TryAmbush(Vector3.Zero, _target, () =>
            {
                checks++;
                return 0f;
            }));
            Tick(1f);
            Assert.AreEqual(2, checks);
            Assert.AreEqual(100f, _target.CurrentHealth);
        }
    }
}
