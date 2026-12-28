using System;
using NUnit.Framework;
using Stilargo.Core.Injuries;
using Stilargo.Tests.EditMode.Combat;

namespace Stilargo.Tests.EditMode.Injuries
{
    public sealed class SoldierVitalsTests
    {
        private const float Tolerance = 0.0001f;
        private const float MaxHealth = 100f;
        private const float ArmRoll = 0.2f;
        private const float LegRoll = 0.8f;

        private InjurySettings _settings;

        [SetUp]
        public void SetUp()
        {
            _settings = new InjurySettings()
                .WithThresholds(0.75f, 0.4f)
                .WithDowned(30f, 0.25f)
                .WithPenalties(0.85f, 0.7f, 1f);
        }

        [Test]
        public void StartHurt_LimpsAndDoesNotHealUntilTreated()
        {
            SoldierVitals vitals = Vitals(ArmRoll);
            vitals.StartHurt(0.3f, InjurySite.Leg);
            vitals.Tick(10f, 1f);

            Assert.AreEqual(30f, vitals.Current, Tolerance);
            Assert.AreEqual(InjuryState.Injured, vitals.State);
            Assert.AreEqual(0.7f, vitals.MoveSpeedMultiplier, Tolerance);

            vitals.Treat(24f);

            Assert.AreEqual(54f, vitals.Current, Tolerance);
            Assert.IsFalse(vitals.IsWounded);
            Assert.AreEqual(1f, vitals.MoveSpeedMultiplier, Tolerance);
        }

        [Test]
        public void Treat_KeepsAWeakSoldierUnwoundedUntilTheNextHit()
        {
            SoldierVitals vitals = Vitals(ArmRoll);
            vitals.StartHurt(0.1f, InjurySite.Leg);
            vitals.Treat(5f);
            vitals.HealInShelter(5f);
            Assert.IsFalse(vitals.IsWounded);

            vitals.TakeDamage(1f);
            Assert.AreEqual(InjurySite.Arm, vitals.Site);
        }

        [Test]
        public void KnockOut_PreservesHealthAndWakesWithoutBleeding()
        {
            SoldierVitals vitals = Vitals(ArmRoll);
            vitals.TakeDamage(30f);
            int falls = 0;
            int wakes = 0;
            vitals.Downed += () => falls++;
            vitals.Rescued += () => wakes++;

            vitals.KnockOut(40f);
            vitals.Tick(39f, 1f);

            Assert.IsTrue(vitals.IsDown);
            Assert.IsTrue(vitals.IsUnconscious);
            Assert.IsFalse(vitals.IsAlive);
            Assert.AreEqual(1, falls);
            Assert.AreEqual(0, wakes);

            vitals.Tick(1f, 1f);
            Assert.AreEqual(1, wakes);
            Assert.IsFalse(vitals.IsUnconscious);
            Assert.IsTrue(vitals.IsAlive);
            Assert.AreEqual(70f, vitals.Current);
            Assert.AreEqual(InjuryState.LightlyInjured, vitals.State);
        }

        [Test]
        public void KnockOut_CannotPreventBleedingOfAFallenUnit()
        {
            SoldierVitals vitals = Vitals(ArmRoll);
            vitals.TakeDamage(MaxHealth);
            Assert.Throws<InvalidOperationException>(() => vitals.KnockOut(10f));
            Assert.IsFalse(vitals.IsUnconscious);
        }

        [Test]
        public void KnockOut_EarlyRescueCancelsTheTimer()
        {
            SoldierVitals vitals = Vitals(ArmRoll);
            Assert.Throws<ArgumentOutOfRangeException>(() => vitals.KnockOut(0f));
            vitals.KnockOut(10f);
            vitals.Rescue();
            Assert.IsFalse(vitals.IsUnconscious);
            Assert.AreEqual(MaxHealth, vitals.Current);
            vitals.TakeDamage(MaxHealth);
            vitals.Tick(30f, 1f);
            Assert.AreEqual(InjuryState.Dead, vitals.State);
        }

        [Test]
        public void New_IsHealthyAndAlive()
        {
            SoldierVitals vitals = Vitals(ArmRoll);

            Assert.AreEqual(InjuryState.Healthy, vitals.State);
            Assert.IsTrue(vitals.IsAlive);
            Assert.AreEqual(InjurySite.None, vitals.Site);
        }

        [Test]
        public void HealInShelter_HealsEvenASeriousInjuryButKeepsTheWound()
        {
            SoldierVitals vitals = Vitals(ArmRoll);
            vitals.TakeDamage(70f);

            vitals.HealInShelter(70f);

            Assert.AreEqual(MaxHealth, vitals.Current, Tolerance);
            Assert.AreEqual(InjuryState.Healthy, vitals.State);
            Assert.AreEqual(InjurySite.Arm, vitals.Site);
        }

        [Test]
        public void HealInShelter_DoesNotHelpADownedSoldier()
        {
            SoldierVitals vitals = Vitals(ArmRoll);
            vitals.TakeDamage(MaxHealth);

            vitals.HealInShelter(50f);

            Assert.IsTrue(vitals.IsDown);
            Assert.AreEqual(0f, vitals.Current, Tolerance);
        }

        [Test]
        public void Damage_BelowLightThreshold_IsLightlyInjuredWithoutWound()
        {
            SoldierVitals vitals = Vitals(ArmRoll);

            vitals.TakeDamage(30f);

            Assert.AreEqual(InjuryState.LightlyInjured, vitals.State);
            Assert.AreEqual(InjurySite.None, vitals.Site);
        }

        [Test]
        public void Damage_BelowInjuredThreshold_WoundsAnArm()
        {
            SoldierVitals vitals = Vitals(ArmRoll);

            vitals.TakeDamage(70f);

            Assert.AreEqual(InjuryState.Injured, vitals.State);
            Assert.AreEqual(InjurySite.Arm, vitals.Site);
            Assert.AreEqual(0.85f, vitals.HitChanceMultiplier, Tolerance);
            Assert.AreEqual(1f, vitals.MoveSpeedMultiplier, Tolerance);
        }

        [Test]
        public void Damage_BelowInjuredThreshold_WoundsALeg()
        {
            SoldierVitals vitals = Vitals(LegRoll);

            vitals.TakeDamage(70f);

            Assert.AreEqual(InjurySite.Leg, vitals.Site);
            Assert.AreEqual(0.7f, vitals.MoveSpeedMultiplier, Tolerance);
            Assert.AreEqual(1f, vitals.HitChanceMultiplier, Tolerance);
        }

        [Test]
        public void ZeroHealth_GoesDownInsteadOfDying()
        {
            SoldierVitals vitals = Vitals(ArmRoll);
            bool died = false;
            bool downed = false;
            vitals.Died += () => died = true;
            vitals.Downed += () => downed = true;

            vitals.TakeDamage(MaxHealth);

            Assert.IsTrue(downed);
            Assert.IsFalse(died);
            Assert.IsFalse(vitals.IsAlive);
            Assert.IsTrue(vitals.IsDown);
            Assert.AreEqual(30f, vitals.BleedOutRemainingSeconds, Tolerance);
        }

        [Test]
        public void Down_IgnoresFurtherDamage()
        {
            SoldierVitals vitals = Vitals(ArmRoll);
            vitals.TakeDamage(MaxHealth);

            vitals.TakeDamage(MaxHealth);

            Assert.AreEqual(InjuryState.Down, vitals.State);
        }

        [Test]
        public void Down_BleedsOutAndDies()
        {
            SoldierVitals vitals = Vitals(ArmRoll);
            bool died = false;
            vitals.Died += () => died = true;
            vitals.TakeDamage(MaxHealth);

            vitals.Tick(29f, 1f);
            Assert.IsFalse(died);
            vitals.Tick(1f, 1f);

            Assert.IsTrue(died);
            Assert.AreEqual(InjuryState.Dead, vitals.State);
        }

        [Test]
        public void FirstAid_SlowsBleeding()
        {
            SoldierVitals vitals = Vitals(ArmRoll);
            vitals.TakeDamage(MaxHealth);

            vitals.Tick(10f, 0.5f);

            Assert.AreEqual(25f, vitals.BleedOutRemainingSeconds, Tolerance);
        }

        [Test]
        public void Rescue_StandsUpInjuredWithTheSameWound()
        {
            SoldierVitals vitals = Vitals(LegRoll);
            bool rescued = false;
            vitals.Rescued += () => rescued = true;
            vitals.TakeDamage(MaxHealth);

            vitals.Rescue();

            Assert.IsTrue(rescued);
            Assert.IsTrue(vitals.IsAlive);
            Assert.AreEqual(InjuryState.Injured, vitals.State);
            Assert.AreEqual(InjurySite.Leg, vitals.Site);
            Assert.AreEqual(25f, vitals.Current, Tolerance);
        }

        [Test]
        public void Rescue_NotDown_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => Vitals(ArmRoll).Rescue());
        }

        [Test]
        public void LightInjury_HealsOverTime()
        {
            SoldierVitals vitals = Vitals(ArmRoll);
            vitals.TakeDamage(30f);

            vitals.Tick(30f, 1f);

            Assert.AreEqual(MaxHealth, vitals.Current, Tolerance);
            Assert.AreEqual(InjuryState.Healthy, vitals.State);
        }

        [Test]
        public void SeriousInjury_DoesNotHealOnItsOwn()
        {
            SoldierVitals vitals = Vitals(ArmRoll);
            vitals.TakeDamage(70f);

            vitals.Tick(60f, 1f);

            Assert.AreEqual(30f, vitals.Current, Tolerance);
        }

        [Test]
        public void Invulnerable_TakesNoDamageButStillNeedsItsFirstWoundTreated()
        {
            SoldierVitals vitals = Vitals(ArmRoll);
            vitals.ProtectWhile(() => true);
            vitals.StartHurt(0.3f, InjurySite.Leg);

            vitals.TakeDamage(MaxHealth);

            Assert.AreEqual(30f, vitals.Current, Tolerance);
            Assert.IsTrue(vitals.IsAlive);
            Assert.IsTrue(vitals.IsWounded);
        }

        [Test]
        public void ProtectionThatStartsWhileDown_StopsTheBleeding()
        {
            bool isProtected = false;
            SoldierVitals vitals = Vitals(ArmRoll);
            vitals.ProtectWhile(() => isProtected);
            vitals.TakeDamage(MaxHealth);

            isProtected = true;
            vitals.Tick(2f * _settings.BleedOutSeconds, 1f);

            Assert.IsTrue(vitals.IsDown);
        }

        private SoldierVitals Vitals(float roll)
        {
            return new SoldierVitals(MaxHealth, _settings, new FakeRandomSource(roll));
        }
    }
}
