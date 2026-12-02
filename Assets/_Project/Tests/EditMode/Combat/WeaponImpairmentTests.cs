using System;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;

namespace Stilargo.Tests.EditMode.Combat
{
    public sealed class WeaponImpairmentTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void HitChanceMultiplier_ScalesTheBoostedChance()
        {
            var weapon = new Weapon(new WeaponSettings(10f, 5f, 1f).WithHitChance(0.6f));
            weapon.SetHitChanceBonus(0.2f);

            weapon.SetHitChanceMultiplier(0.5f);

            Assert.AreEqual(0.4f, weapon.EffectiveHitChance, Tolerance);
        }

        [Test]
        public void HitChanceMultiplierZero_NeverHits()
        {
            var weapon = new Weapon(new WeaponSettings(10f, 5f, 1f), new FakeRandomSource(0f));
            weapon.SetHitChanceMultiplier(0f);

            FireOutcome outcome = weapon.TryFire(Vector3.Zero, new FakeCombatTarget(new Vector3(1f, 0f, 0f), 100f));

            Assert.AreEqual(FireOutcome.Missed, outcome);
        }

        [TestCase(-0.1f)]
        [TestCase(1.1f)]
        public void HitChanceMultiplier_OutOfRange_Throws(float multiplier)
        {
            var weapon = new Weapon(new WeaponSettings(10f, 5f, 1f));

            Assert.Throws<ArgumentOutOfRangeException>(() => weapon.SetHitChanceMultiplier(multiplier));
        }
    }
}
