using NUnit.Framework;
using Stilargo.Core.City;

namespace Stilargo.Tests.EditMode.City
{
    public sealed class TreeClearingTests
    {
        private const float CellSize = 4f;
        private static readonly GridPosition North = new GridPosition(0, 1);

        private readonly TreeClearing _clearing = new TreeClearing(new GroundRect(20f, 20f, 40f, 40f), 9f);

        [TestCase(7, 3, false)]
        [TestCase(7, 2, true)]
        [TestCase(3, 3, false)]
        [TestCase(2, 2, true)]
        public void Allows_TreesOnlyBeyondTheClearing(int x, int y, bool isAllowed)
        {
            var tree = new StreetProp(StreetPropKind.Tree, new GridPosition(x, y), North);

            Assert.AreEqual(isAllowed, _clearing.Allows(tree, CellSize));
        }

        [Test]
        public void Allows_OtherPropsAnywhere()
        {
            var lamp = new StreetProp(StreetPropKind.Lamp, new GridPosition(7, 4), North);

            Assert.IsTrue(_clearing.Allows(lamp, CellSize));
        }
    }
}
