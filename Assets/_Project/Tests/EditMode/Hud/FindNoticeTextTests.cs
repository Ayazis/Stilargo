using NUnit.Framework;
using Stilargo.Core.Capture;
using Stilargo.Core.Hud;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class FindNoticeTextTests
    {
        [TestCase(FoundKind.Key, 1, "Key")]
        [TestCase(FoundKind.Cash, 25, "+$25")]
        [TestCase(FoundKind.Rifle, 1, "Rifle")]
        [TestCase(FoundKind.Pistol, 1, "Pistol")]
        [TestCase(FoundKind.Rounds, 8, "+8 rounds")]
        [TestCase(FoundKind.Planks, 2, "+2 planks")]
        [TestCase(FoundKind.Bandage, 1, "Bandage")]
        [TestCase(FoundKind.Bottle, 1, "Bottle")]
        [TestCase(FoundKind.Flashlight, 1, "Flashlight")]
        [TestCase(FoundKind.Nothing, 0, "Empty")]
        public void EveryFindHasItsOwnShortText(FoundKind kind, int amount, string text)
        {
            Assert.AreEqual(text, FindNotices.TextOf(new FoundItem(kind, amount)));
        }
    }
}
