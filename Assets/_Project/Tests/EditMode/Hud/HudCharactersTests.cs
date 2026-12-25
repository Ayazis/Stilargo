using System.Linq;
using NUnit.Framework;
using Stilargo.Core.Hud;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class HudCharactersTests
    {
        [TestCase(PauseMenu.Title)]
        [TestCase(PauseMenu.QuitLabel)]
        [TestCase(PauseMenu.InvalidMoneyMessage)]
        [TestCase("3840 \u00D7 2160 \u00B7 20\u00B0 \u2026")]
        public void All_CoversHudText(string text)
        {
            CollectionAssert.IsSubsetOf(text.Distinct(), HudCharacters.All);
        }

        [Test]
        public void All_ListsEachCharacterOnce()
        {
            CollectionAssert.AllItemsAreUnique(HudCharacters.All);
        }
    }
}
