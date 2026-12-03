using System;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Mutants;

namespace Stilargo.Tests.EditMode.Mutants
{
    public sealed class MutantSettingsTests
    {
        [Test]
        public void ToWeaponSettings_MapsTheMeleeAttack()
        {
            WeaponSettings weapon = new MutantSettings().WithAttack(2f, 15f, 1.5f).WithHitChance(0.7f).ToWeaponSettings();

            Assert.AreEqual(15f, weapon.Damage);
            Assert.AreEqual(2f, weapon.Range);
            Assert.AreEqual(1.5f, weapon.CooldownSeconds);
            Assert.AreEqual(0.7f, weapon.HitChance);
        }

        [Test]
        public void WithGroupSize_RejectsAMaxBelowTheMin()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MutantSettings().WithGroupSize(4, 2));
        }

        [Test]
        public void WithAttack_RejectsARangeBeyondSight()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MutantSettings().WithAttack(100f, 10f, 1f));
        }

        [Test]
        public void WithHitChance_RejectsValuesAboveOne()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MutantSettings().WithHitChance(1.5f));
        }
    }
}
