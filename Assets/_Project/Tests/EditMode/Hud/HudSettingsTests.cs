using System;
using NUnit.Framework;
using Stilargo.Core.Hud;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class HudSettingsTests
    {
        [Test]
        public void Defaults_AreValid()
        {
            var settings = new HudSettings();

            Assert.Greater(settings.LeftColumnWidthPixels, 0f);
            Assert.Greater(settings.FontSizePixels, 0);
            Assert.AreEqual(HudPalette.DefaultText, settings.Palette.Text);
        }

        [Test]
        public void WithRefreshInterval_OutOfRange_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HudSettings().WithRefreshInterval(-0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HudSettings().WithRefreshInterval(float.NaN));
        }

        [Test]
        public void WithLayout_ZeroWidthColumn_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HudSettings().WithLayout(10f, 0f, 300f));
        }

        [Test]
        public void WithPortraitSize_NotPositive_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HudSettings().WithPortraitSize(0f));
        }

        [Test]
        public void WithPortraitSize_StoresSize()
        {
            Assert.AreEqual(128f, new HudSettings().WithPortraitSize(128f).PortraitSizePixels);
        }

        [Test]
        public void WithCommandSlotHeight_NotPositive_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HudSettings().WithCommandSlotHeight(0f));
        }

        [TestCase(0f, 180f)]
        [TestCase(520f, 0f)]
        [TestCase(180f, 180f)]
        public void WithWeaponPopup_InvalidSizes_Throws(float widthPixels, float picturePixels)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HudSettings().WithWeaponPopup(widthPixels, picturePixels));
        }

        [TestCase(null)]
        [TestCase(" ")]
        public void WithFontFamily_Blank_Throws(string familyName)
        {
            Assert.Throws<ArgumentException>(() => new HudSettings().WithFontFamily(familyName));
        }

        [Test]
        public void ShippedConfig_Loads()
        {
            HudSettings shipped = HudConfig.Load();

            Assert.Greater(shipped.CommandSlotHeightPixels, 0f);
            Assert.IsNotEmpty(shipped.FontFamily);
        }

        [Test]
        public void WithHidesTownInFirstHouse_DefaultsToHiding_AndCanBeTurnedOff()
        {
            Assert.IsTrue(new HudSettings().HidesTownInFirstHouse);
            Assert.IsFalse(new HudSettings().WithHidesTownInFirstHouse(false).HidesTownInFirstHouse);
        }

        [Test]
        public void WithFontSizes_ZeroSize_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HudSettings().WithFontSizes(18, 0, 28));
        }

        [Test]
        public void WithActionButtonColor_ReplacesColour_AndDefaultsApartFromPlainButtons()
        {
            HudColor red = HudColor.Parse("#FF0000");

            Assert.AreNotEqual(HudPalette.DefaultButton, new HudPalette().ActionButton);
            Assert.AreEqual(red, new HudPalette().WithActionButtonColor(red).ActionButton);
        }

        [Test]
        public void WithPalette_ReplacesColours()
        {
            HudColor red = HudColor.Parse("#FF0000");
            HudPalette palette = new HudPalette().WithTextColors(red, red);

            HudSettings settings = new HudSettings().WithPalette(palette);

            Assert.AreEqual(red, settings.Palette.Text);
        }
    }
}
