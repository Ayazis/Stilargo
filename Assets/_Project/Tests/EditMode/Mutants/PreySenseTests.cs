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
        private const float HumanHealth = 100f;

        [Test]
        public void TryFindNearest_PicksTheClosestLivingHuman()
        {
            var far = new FakeCombatTarget(new Vector3(40f, 0f, 0f), HumanHealth);
            var near = new FakeCombatTarget(new Vector3(10f, 0f, 0f), HumanHealth);
            var sense = new PreySense(new List<ICombatTarget> { far, near });

            Assert.IsTrue(sense.TryFindNearest(Vector3.Zero, out Vector3 prey));
            Assert.AreEqual(near.Position, prey);
        }

        [Test]
        public void TryFindNearest_IgnoresTheDead()
        {
            var human = new FakeCombatTarget(new Vector3(5f, 0f, 0f), HumanHealth);
            human.TakeDamage(HumanHealth);
            var sense = new PreySense(new List<ICombatTarget> { human });

            Assert.IsFalse(sense.TryFindNearest(Vector3.Zero, out _));
        }
    }
}
