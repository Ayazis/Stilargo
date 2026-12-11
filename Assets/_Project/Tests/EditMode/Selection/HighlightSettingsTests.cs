using System;
using NUnit.Framework;
using Stilargo.Core.Selection;

namespace Stilargo.Tests.EditMode.Selection
{
    public sealed class HighlightSettingsTests
    {
        [Test]
        public void WithOutline_RejectsAWidthBelowOnePixel()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HighlightSettings().WithOutline(0.5f, 1f, 1f));
        }

        [Test]
        public void WithFlash_RejectsAnOpacityAboveOne()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HighlightSettings().WithFlash(0.3f, 1.5f));
        }

        [Test]
        public void WithFlash_RejectsAZeroDuration()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HighlightSettings().WithFlash(0f, 0.5f));
        }
    }
}
