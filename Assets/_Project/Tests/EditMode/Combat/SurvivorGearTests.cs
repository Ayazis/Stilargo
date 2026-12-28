using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Animation;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Stances;
using Stilargo.Core.Combat.Targeting;
using Stilargo.Core.Economy;
using Stilargo.Core.Hud;
using Stilargo.Core.Injuries;
using Stilargo.Core.Selection;
using Stilargo.Core.Soldiers;
using Stilargo.Tests.EditMode.Orders;

namespace Stilargo.Tests.EditMode.Combat
{
    public sealed class SurvivorGearTests
    {
        private SurvivorGear _gear;
        private UnitCombat _combat;
        private FakeCombatTarget _target;

        [SetUp]
        public void SetUp()
        {
            _gear = new SurvivorGear(new GearSettings().WithRifle(2, 6, 2f));
            var stats = new WeaponSettings(10f, 14f, 1f).WithHitChance(0.5f);
            var weapon = new Weapon(stats, new FakeRandomSource(0f, 0.9f));
            _combat = new UnitCombat(weapon, new NearestTargetPriority(), new CombatAwareness(20f));
            _combat.SetStance(new HoldStance());
            _combat.Carry(_gear);
            _target = new FakeCombatTarget(Vector3.UnitX * 5, 100f);
        }

        private void Tick(float seconds)
        {
            _combat.Tick(seconds, new CombatSituation(new UnitCombatPose(Vector3.Zero, Vector3.Zero), false, new[] { _target }));
        }

        private static SoldierVitals Vitals()
        {
            return new SoldierVitals(100f, new InjurySettings(), new FakeRandomSource(0f));
        }

        [Test]
        public void HitAndMissEachCostOneRoundButCooldownAndEmptyTriggerCostNothing()
        {
            _gear.TakeRifle();
            Tick(0f);
            Assert.AreEqual(100f, _target.CurrentHealth);
            Assert.AreEqual(1, _gear.Loaded);
            Tick(0.1f);
            Assert.AreEqual(1, _gear.Loaded);
            Tick(1f);
            Tick(1f);
            Assert.AreEqual(90f, _target.CurrentHealth);
            Assert.AreEqual(0, _gear.Loaded);
        }

        [TestCase(Equipment.Rifle, SoldierActions.RifleReload)]
        [TestCase(Equipment.Pistol, SoldierActions.PistolReload)]
        public void ReloadMotionFollowsTheMagazineClockAndCancelsOnSwitch(Equipment weapon, string state)
        {
            var actions = new SoldierActions(_gear);
            _gear.TakePistol();
            _gear.TakeRifle();
            _gear.Equip(weapon);
            _gear.StoreRounds(1);
            Tick(0f);
            _gear.Reload();
            _gear.Tick(1f);
            Assert.AreEqual(state, actions.UpperBody(UnitPose.Run, 0f));
            Assert.AreEqual(0.5f, actions.Progress);
            _gear.Equip(Equipment.Melee);
            Assert.IsFalse(actions.IsBusy);
            Assert.IsNull(actions.UpperBody(UnitPose.Idle, 1f));
        }

        [Test]
        public void ReloadBlocksFireUntilCompleteAndNeverCreatesSpareRounds()
        {
            _gear.TakeRifle();
            _gear.StoreRounds(1);
            Tick(0f);
            Tick(1f);
            _gear.Reload();
            Tick(1.9f);
            Assert.AreEqual(90f, _target.CurrentHealth);
            Assert.AreEqual(1, _gear.Reserve);
            Tick(0.2f);
            Assert.AreEqual(80f, _target.CurrentHealth);
            Assert.AreEqual(0, _gear.Reserve);
            Assert.IsFalse(_gear.CanReload);
        }

        [Test]
        public void WeaponSwitchCancelsReloadAndPreservesBothMagazines()
        {
            _gear.TakeRifle();
            _gear.TakePistol();
            _gear.StoreRounds(6);
            Tick(0f);
            _gear.Reload();
            _gear.Equip(Equipment.Pistol);
            Assert.AreEqual(3, _gear.Loaded);
            Assert.IsFalse(_gear.IsReloading);
            _target.Position = Vector3.UnitX * 12f;
            Tick(3f);
            Assert.AreEqual(3, _gear.Loaded);
            _gear.Equip(Equipment.Rifle);
            Assert.AreEqual(1, _gear.Loaded);
            Assert.AreEqual(6, _gear.Reserve);
            _gear.Reload();
            _gear.Tick(2f);
            Assert.AreEqual(2, _gear.Loaded);
            Assert.AreEqual(5, _gear.Reserve);
        }

        [Test]
        public void StandingDefendsAtCloseRangeWithoutGunEventsAndRespectsRecovery()
        {
            _combat.Fired += target => Assert.Fail("Strike reported a gunshot");
            int noises = 0;
            _combat.StrikeNoiseMade += (point, radius) => noises++;
            Tick(0f);
            Assert.AreEqual(100f, _target.CurrentHealth);
            _target.Position = Vector3.UnitX;
            Tick(0f);
            Assert.AreEqual(100f, _target.CurrentHealth);
            Assert.AreEqual(0, noises);
            Tick(0.2f);
            Assert.AreEqual(91f, _target.CurrentHealth);
            _gear.TakeKnife();
            Tick(1f);
            Assert.AreEqual(91f, _target.CurrentHealth);
            Tick(0.28f);
            Assert.AreEqual(67f, _target.CurrentHealth);
            Assert.AreEqual(2, noises);
        }

        [Test]
        public void UpCloseAGunWithRoundsIsDrawnInsteadOfTheKnife()
        {
            _gear.TakeKnife();
            _gear.TakeRifle();
            _gear.Equip(Equipment.Melee);
            _target.Position = Vector3.UnitX;
            Tick(0f);
            Assert.AreEqual(Equipment.Rifle, _gear.Equipped);
            Assert.AreEqual(2, _gear.Loaded);
            Tick(0.1f);
            Assert.AreEqual(1, _gear.Loaded, "The first shot, a miss, costs a round");
            Assert.AreEqual(100f, _target.CurrentHealth);
            Tick(1f);
            Assert.AreEqual(90f, _target.CurrentHealth, "The second shot hits with the rifle's damage, not the knife's");
        }

        [Test]
        public void WithoutAnyRoundsLeftAnArmedSoldierStillFightsByHand()
        {
            _gear.TakeRifle();
            _target.Position = Vector3.UnitX * 5f;
            Tick(0f);
            Tick(1f);
            Assert.AreEqual(0, _gear.Loaded);
            _target.Position = Vector3.UnitX;
            float before = _target.CurrentHealth;
            Tick(1f);
            Tick(0.5f);
            Assert.Less(_target.CurrentHealth, before);
        }

        [Test]
        public void SneakingRequiresExplicitStrikeAndRechecksVisibilityAndVerticalReach()
        {
            _combat.Movement.Choose(Posture.Crouched);
            _target.Position = Vector3.UnitX;
            Tick(1f);
            Assert.AreEqual(100f, _target.CurrentHealth);
            _target.Position = Vector3.UnitY * 3.5f;
            Assert.IsFalse(_combat.TryStrike(Vector3.Zero, _target));
            _target.Position = Vector3.UnitX;
            Assert.IsTrue(_combat.TryStrike(Vector3.Zero, _target));
            Assert.IsFalse(_combat.TryStrike(Vector3.Zero, _target));
            Tick(2f);
            _combat.UseTargetFilter(new RejectAllTargets());
            Assert.IsFalse(_combat.TryStrike(Vector3.Zero, _target));
        }

        [Test]
        public void AmbushRequiresSneakingWithAKnifeAndDoesNotBroadcastNoise()
        {
            _combat.StrikeNoiseMade += (point, radius) => Assert.Fail("Silent takedown made noise");
            _target.Position = Vector3.UnitX;
            _combat.Movement.Choose(Posture.Crouched);
            Tick(0f);
            Assert.IsFalse(_combat.TryAmbush(Vector3.Zero, _target, () => _target.CurrentHealth));
            _gear.TakeKnife();
            _combat.Movement.Choose(Posture.Standing);
            Assert.IsFalse(_combat.CanAmbush);
            _combat.Movement.Choose(Posture.Crouched);
            _target.Position = Vector3.UnitX * 5;
            Assert.IsFalse(_combat.TryAmbush(Vector3.Zero, _target, () => _target.CurrentHealth));
            _target.Position = Vector3.UnitX;
            Assert.IsTrue(_combat.TryAmbush(Vector3.Zero, _target, () => _target.CurrentHealth));
            Tick(ContactTiming.ContactSeconds(HandAction.Takedown) - 0.05f);
            Assert.IsTrue(_target.IsAlive);
            Tick(0.1f);
            Assert.IsFalse(_target.IsAlive);
        }

        [Test]
        public void EmptyRifleDefendsButReloadLeavesAnOpening()
        {
            _gear.TakeRifle();
            Tick(0f);
            Tick(1f);
            _target.Position = Vector3.UnitX;
            Tick(1f);
            Tick(0.15f);
            Assert.AreEqual(81f, _target.CurrentHealth);
            _gear.StoreRounds(1);
            _gear.Reload();
            Tick(1.2f);
            Assert.AreEqual(81f, _target.CurrentHealth);
        }

        [Test]
        public void SuppliesShareSpaceAndBandageIsOnlySpentOnLivingInjuredSoldier()
        {
            int treatments = 0;
            _gear.Bandaged += () => treatments++;
            SoldierVitals vitals = Vitals();
            Assert.IsTrue(_gear.TryPack(PackItem.Bandage));
            Assert.IsTrue(_gear.TryPack(PackItem.Bottle));
            Assert.IsTrue(_gear.TryPack(PackItem.Bandage));
            while (_gear.HasSpace)
            {
                Assert.IsTrue(_gear.TryPack(PackItem.Plank));
            }

            Assert.IsFalse(_gear.TryPack(PackItem.Bottle));
            Assert.IsFalse(_gear.TryBandage(vitals));
            vitals.TakeDamage(70f);
            Assert.IsTrue(_gear.TryBandage(vitals));
            Assert.AreEqual(90f, vitals.Current);
            vitals.TakeDamage(100f);
            Assert.IsFalse(_gear.TryBandage(vitals));
            Assert.AreEqual(1, _gear.Bandages);
            Assert.AreEqual(1, treatments);
            Assert.IsTrue(_gear.TryThrowBottle());
            Assert.IsFalse(_gear.TryThrowBottle());
        }

        [Test]
        public void HandoffsTransferTheActualMagazineAndRespectCapacity()
        {
            var ally = new SurvivorGear(_gear.Settings);
            _gear.TakePistol();
            Tick(0f);
            Assert.IsTrue(_gear.GivePistol(ally));
            Assert.IsFalse(_gear.HasPistol);
            Assert.AreEqual(2, ally.Loaded);
            Assert.AreEqual(Equipment.Melee, _gear.Equipped);
            _gear.StoreRounds(5);
            ally.StoreRounds(5);
            Assert.AreEqual(1, _gear.ShareRounds(ally));
            Assert.AreEqual(4, _gear.Reserve);
            Assert.AreEqual(6, ally.Reserve);
            Assert.IsTrue(_gear.TryPack(PackItem.Bandage));
            Assert.IsTrue(_gear.GiveBandage(ally));
            Assert.AreEqual(0, _gear.Bandages);
            Assert.AreEqual(1, ally.Bandages);
        }

        [Test]
        public void AStaleHandoffCannotReachThroughAWallOrAcrossTheMap()
        {
            var one = new FakeSelectable(Vector3.Zero);
            var two = new FakeSelectable(Vector3.UnitX);
            var selection = new UnitSelection();
            selection.Add(new[] { one });
            var ally = new UnitCombat(new Weapon(new WeaponSettings(1, 1, 1)), new NearestTargetPriority(), new CombatAwareness(2));
            ally.Carry(new SurvivorGear(_gear.Settings));
            var units = new Dictionary<ISelectable, UnitCombat> { { one, _combat }, { two, ally } };
            var lives = new Dictionary<ISelectable, SoldierVitals> { { one, Vitals() }, { two, Vitals() } };
            bool clear = true;
            var menu = new GearMenu(selection, units, lives).WithTeam(new Dictionary<ISelectable, Soldier>(), (from, to) => clear);
            _gear.StoreRounds(4);
            Assert.AreSame(two, menu.Neighbour());
            clear = false;
            menu.ShareAmmo(two);
            clear = true;
            two.Position = Vector3.UnitX * 4f;
            menu.ShareAmmo(two);
            Assert.AreEqual(4, _gear.Reserve);
            two.Position = Vector3.UnitX;
            menu.ShareAmmo(two);
            Assert.AreEqual(2, ally.Gear.Reserve);
        }

        [Test]
        public void ResupplyOnlyChargesForAFullBundle()
        {
            var wallet = new Wallet();
            Assert.IsFalse(_gear.TryBuyAmmo(wallet));
            wallet.Deposit(50);
            Assert.IsTrue(_gear.TryBuyAmmo(wallet));
            Assert.AreEqual(38, wallet.Balance);
            _gear.StoreRounds(3);
            Assert.IsFalse(_gear.TryBuyAmmo(wallet));
            Assert.AreEqual(38, wallet.Balance);
        }

        [Test]
        public void RejectsInvalidEquipmentSettings()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new GearSettings().WithRifle(1, 1, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GearSettings().WithEquipment(0, 3, 10));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GearSettings().WithMelee(1f, 2f, float.PositiveInfinity));
        }

        [Test]
        public void PlanksShareThePackAndAreUsedOnlyAsAFullSet()
        {
            var gear = new SurvivorGear(new GearSettings().WithEquipment(2, 3, 10));
            Assert.IsTrue(gear.TryPack(PackItem.Plank));
            Assert.IsTrue(gear.TryPack(PackItem.Bottle));
            Assert.IsFalse(gear.TryPack(PackItem.Plank));
            Assert.AreEqual(1, gear.Planks);
            Assert.AreEqual(2, gear.Packed);
            Assert.IsFalse(gear.TryUsePlanks(2));
            Assert.AreEqual(1, gear.Planks);
            Assert.IsTrue(gear.TryUsePlanks(1));
            Assert.AreEqual(0, gear.Planks);
            Assert.Throws<ArgumentOutOfRangeException>(() => gear.TryUsePlanks(0));
        }
    }
}
