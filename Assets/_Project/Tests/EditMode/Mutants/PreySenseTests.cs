using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Mutants;
using Stilargo.Tests.EditMode.Combat;

namespace Stilargo.Tests.EditMode.Mutants
{
    public sealed class PreySenseTests
    {
        private const float SightMetres = 25f;
        private const float HumanHealth = 100f;

        private static PreySense SenseOf(ICombatTarget human)
        {
            return new PreySense(SightMetres, new List<ICombatTarget> { human });
        }

        [Test]
        public void SeesPrey_TrueForALivingHumanInSight()
        {
            PreySense sense = SenseOf(new FakeCombatTarget(new Vector3(10f, 0f, 0f), HumanHealth));

            Assert.IsTrue(sense.SeesPrey(Vector3.Zero));
        }

        [Test]
        public void SeesPrey_FalseForAHumanOutOfSight()
        {
            PreySense sense = SenseOf(new FakeCombatTarget(new Vector3(40f, 0f, 0f), HumanHealth));

            Assert.IsFalse(sense.SeesPrey(Vector3.Zero));
        }

        [Test]
        public void SeesPrey_IgnoresTheDead()
        {
            var human = new FakeCombatTarget(new Vector3(5f, 0f, 0f), HumanHealth);
            human.TakeDamage(HumanHealth);

            Assert.IsFalse(SenseOf(human).SeesPrey(Vector3.Zero));
        }
    }
}
