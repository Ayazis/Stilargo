using NUnit.Framework;
using Stilargo.Core.Hud;
using Stilargo.UI.Hud;
using UnityEngine;
using UnityEngine.TextCore.Text;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class HudFontTests
    {
        private FontAsset _font;

        [SetUp]
        public void SetUp()
        {
            _font = HudFont.Load(HudSettings.DefaultFontFamily);
            if (_font == null)
            {
                Assert.Ignore($"{HudSettings.DefaultFontFamily} is not installed on this machine.");
            }
        }

        [TearDown]
        public void TearDown()
        {
            if (_font != null)
            {
                Object.DestroyImmediate(_font);
            }
        }

        [Test]
        public void Load_HasEveryHudCharacterBeforeTextIsDrawn()
        {
            Assert.IsTrue(_font.HasCharacters(HudCharacters.All));
        }

        [Test]
        public void Load_FitsAllCharactersInOneAtlasTexture()
        {
            Assert.AreEqual(1, _font.atlasTextureCount);
        }
    }
}
