using NUnit.Framework;
using Stilargo.Core.Selection;

namespace Stilargo.Tests.EditMode.Selection
{
    public sealed class SelectionFlashTests
    {
        private const float FlashSeconds = 0.4f;
        private const float PeakOpacity = 0.5f;
        private const string Target = "unit";

        private static SelectionFlash<string> CreateFlash()
        {
            return new SelectionFlash<string>(new HighlightSettings().WithFlash(FlashSeconds, PeakOpacity));
        }

        [Test]
        public void Start_BeginsAtThePeak()
        {
            SelectionFlash<string> flash = CreateFlash();

            flash.Start(Target);

            Assert.AreEqual(PeakOpacity, flash.OpacityOf(Target), 1e-5f);
        }

        [Test]
        public void Tick_FadesTheFlash()
        {
            SelectionFlash<string> flash = CreateFlash();
            flash.Start(Target);

            flash.Tick(FlashSeconds * 0.5f);

            Assert.That(flash.OpacityOf(Target), Is.GreaterThan(0f).And.LessThan(PeakOpacity));
        }

        [Test]
        public void Tick_EndsTheFlashAfterItsDuration()
        {
            SelectionFlash<string> flash = CreateFlash();
            flash.Start(Target);

            flash.Tick(FlashSeconds);

            Assert.AreEqual(0f, flash.OpacityOf(Target));
            Assert.IsEmpty(flash.Flashing);
        }

        [Test]
        public void Start_AgainRestartsWithoutListingTwice()
        {
            SelectionFlash<string> flash = CreateFlash();
            flash.Start(Target);
            flash.Tick(FlashSeconds * 0.5f);

            flash.Start(Target);

            Assert.AreEqual(PeakOpacity, flash.OpacityOf(Target), 1e-5f);
            Assert.AreEqual(1, flash.Flashing.Count);
        }

        [Test]
        public void OpacityOf_IsZeroForSomethingNotFlashing()
        {
            Assert.AreEqual(0f, CreateFlash().OpacityOf(Target));
        }
    }
}
