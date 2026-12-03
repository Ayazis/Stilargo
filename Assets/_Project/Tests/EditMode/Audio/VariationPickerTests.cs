using System;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.Audio;

namespace Stilargo.Tests.EditMode.Audio
{
    public sealed class VariationPickerTests
    {
        private const int Draws = 500;

        [Test]
        public void PickIndex_NeverRepeatsTheLastTake()
        {
            var picker = new VariationPicker(new Random(1), 0.05f);
            int previous = picker.PickIndex(3);

            for (int draw = 0; draw < Draws; draw++)
            {
                int pick = picker.PickIndex(3);
                Assert.AreNotEqual(previous, pick);
                previous = pick;
            }
        }

        [Test]
        public void PickIndex_UsesEveryTake()
        {
            var picker = new VariationPicker(new Random(2), 0.05f);

            int[] picks = Enumerable.Range(0, Draws).Select(_ => picker.PickIndex(4)).ToArray();

            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3 }, picks.Distinct());
        }

        [Test]
        public void PickIndex_WithOneTake_AlwaysPicksIt()
        {
            var picker = new VariationPicker(new Random(3), 0.05f);

            Assert.AreEqual(0, picker.PickIndex(1));
            Assert.AreEqual(0, picker.PickIndex(1));
        }

        [Test]
        public void PickIndex_RejectsNoTakes()
        {
            Assert.That(() => new VariationPicker(new Random(4), 0.05f).PickIndex(0), Throws.InstanceOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void PickPitch_StaysWithinTheVariation()
        {
            var picker = new VariationPicker(new Random(5), 0.1f);

            for (int draw = 0; draw < Draws; draw++)
            {
                float pitch = picker.PickPitch();
                Assert.That(pitch, Is.InRange(0.9f, 1.1f));
            }
        }

        [Test]
        public void Constructor_RejectsVariationOfOneOrMore()
        {
            Assert.That(() => new VariationPicker(new Random(6), 1f), Throws.InstanceOf<ArgumentOutOfRangeException>());
        }
    }
}
