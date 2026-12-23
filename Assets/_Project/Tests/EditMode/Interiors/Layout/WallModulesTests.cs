using System;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Tests.EditMode.Interiors.Layout
{
    public sealed class WallModulesTests
    {
        [Test]
        public void Fill_CoversEveryLengthExactly()
        {
            for (int length = 1; length <= 40; length++)
            {
                Assert.AreEqual(length, WallModules.Fill(length).Sum(), $"Length {length}");
            }
        }

        [Test]
        public void Fill_UsesASingleCellOnlyForAStretchOfOne()
        {
            CollectionAssert.AreEqual(new[] { 1 }, WallModules.Fill(1));
            for (int length = 2; length <= 40; length++)
            {
                CollectionAssert.DoesNotContain(WallModules.Fill(length), 1, $"Length {length}");
            }
        }

        [Test]
        public void Fill_NothingToFill_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => WallModules.Fill(0));
        }
    }
}
