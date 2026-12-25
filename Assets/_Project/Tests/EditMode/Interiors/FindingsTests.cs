using System.Linq;
using NUnit.Framework;
using Stilargo.Gameplay.Interiors;

namespace Stilargo.Tests.EditMode.Interiors
{
    public sealed class FindingsTests
    {
        [Test]
        public void Default_HasNothingSmall()
        {
            Assert.IsEmpty(default(Findings).Small);
        }

        [Test]
        public void With_KeepsTheRestAndAddsTheSmallFinds()
        {
            Findings findings = new Findings(true, false, true).With(new[] { SmallFind.Bandage, SmallFind.Knife });

            Assert.IsTrue(findings.HasCash);
            Assert.IsFalse(findings.HasKey);
            Assert.IsTrue(findings.HasRifle);
            CollectionAssert.AreEqual(new[] { SmallFind.Bandage, SmallFind.Knife }, findings.Small.ToArray());
        }
    }
}
