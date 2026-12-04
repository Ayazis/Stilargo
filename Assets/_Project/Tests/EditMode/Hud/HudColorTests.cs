using System;
using NUnit.Framework;
using Stilargo.Core.Hud;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class HudColorTests
    {
        private const float Tolerance = 0.001f;

        [Test]
        public void Parse_SixDigits_IsOpaque()
        {
            HudColor color = HudColor.Parse("#FF8000");

            Assert.AreEqual(1f, color.R, Tolerance);
            Assert.AreEqual(128f / 255f, color.G, Tolerance);
            Assert.AreEqual(0f, color.B, Tolerance);
            Assert.AreEqual(1f, color.A, Tolerance);
        }

        [Test]
        public void Parse_EightDigits_ReadsAlpha()
        {
            HudColor color = HudColor.Parse("#00000080");

            Assert.AreEqual(128f / 255f, color.A, Tolerance);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("FF8000")]
        [TestCase("#FF80")]
        [TestCase("#GG8000")]
        public void Parse_Invalid_FailsWithClearMessage(string hex)
        {
            Assert.Throws<ArgumentException>(() => HudColor.Parse(hex));
        }
    }
}
