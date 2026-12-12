using NUnit.Framework;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.Audio
{
    public sealed class AudioConfigTests
    {
        [Test]
        public void Defaults_AreValid()
        {
            Assert.DoesNotThrow(() => new AudioConfig().ToSettings());
        }

        [Test]
        public void ShippedFile_Loads()
        {
            Assert.DoesNotThrow(() => AudioConfig.Load());
        }
    }
}
