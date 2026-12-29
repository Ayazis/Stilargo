using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.City
{
    public sealed class SkylineProfileTests
    {
        [Test]
        public void Ring_ClosesWithoutASeam()
        {
            var profile = new SkylineProfile(80f, 3);

            Assert.AreEqual(profile.HeightAt(0f), profile.HeightAt(1f), 0.01f);
        }

        [Test]
        public void Heights_StayBetweenAQuarterAndTheMaximum()
        {
            var profile = new SkylineProfile(80f, 3);
            for (int i = 0; i <= 100; i++)
            {
                Assert.That(profile.HeightAt(i / 100f), Is.InRange(20f, 80f));
            }
        }

        [Test]
        public void ShippedFile_Loads()
        {
            Assert.DoesNotThrow(() => SkylineConfig.Load());
        }
    }
}
