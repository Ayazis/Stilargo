using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Cover;

namespace Stilargo.Tests.EditMode.Cover
{
    public sealed class CoverPieceVarietyTests
    {
        private const int Variants = 6;

        private static readonly CoverPoint[] Street = Enumerable.Range(0, 60)
            .Select(index => new CoverPoint(new Vector3(index * 2f, 0f, 8f), Vector3.UnitZ, default(CombatProtection)))
            .ToArray();

        private readonly IReadOnlyList<CoverPieceLook> _looks = new CoverPieceVariety(Variants).LooksFor(Street);

        [Test]
        public void EveryPoint_GetsAPiece()
        {
            Assert.AreEqual(Street.Length, _looks.Count);
            Assert.IsTrue(_looks.All(look => look.Variant >= 0 && look.Variant < Variants));
        }

        [Test]
        public void EveryModel_IsUsedAndNeighboursDiffer()
        {
            Assert.AreEqual(Variants, _looks.Select(look => look.Variant).Distinct().Count());
            for (int index = 1; index < _looks.Count; index++)
            {
                Assert.AreNotEqual(_looks[index - 1].Variant, _looks[index].Variant);
            }
        }

        [Test]
        public void SameStreet_AlwaysLooksTheSame()
        {
            CollectionAssert.AreEqual(_looks, new CoverPieceVariety(Variants).LooksFor(Street));
        }

        [Test]
        public void Pieces_StayAlmostSquareToTheirCover()
        {
            foreach (CoverPieceLook look in _looks)
            {
                float offSquare = System.Math.Min(System.Math.Abs(look.YawDegrees), System.Math.Abs(look.YawDegrees - 180f));
                Assert.LessOrEqual(offSquare, 7f);
                Assert.LessOrEqual(System.Math.Abs(look.TiltDegrees), 4f);
            }
        }
    }
}
