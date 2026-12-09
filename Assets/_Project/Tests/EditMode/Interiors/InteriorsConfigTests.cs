using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Core.Interiors;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.Interiors
{
    public sealed class InteriorsConfigTests
    {
        [Test]
        public void ShippedFile_LoadsWithAKindForEveryTemplate()
        {
            InteriorsConfig config = ConfigFile.Read<InteriorsConfig>(InteriorsConfig.FileName);

            InteriorSettings settings = config.ToSettings();

            Assert.IsNotNull(config.ToRoomSearchText());
            Assert.AreEqual("Stairwell", settings.TemplateFor(InteriorTestKit.Plot(2, 2, 2)).Upper.FirstRooms[0]);
            Assert.IsTrue(settings.TemplateFor(InteriorTestKit.Plot(2, 2, 1).Styled(HouseStyle.Detached, Facing.South)).HasAttic);
        }
    }
}
