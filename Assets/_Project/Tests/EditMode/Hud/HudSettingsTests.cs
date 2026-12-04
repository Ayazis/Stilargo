using System;
using NUnit.Framework;
using Stilargo.Core.Hud;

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
        public void WithFontSizes_ZeroSize_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HudSettings().WithFontSizes(18, 0, 28));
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
