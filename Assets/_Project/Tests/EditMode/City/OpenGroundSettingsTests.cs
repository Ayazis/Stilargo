using System;
using System.Linq;
using NUnit.Framework;
using Stilargo.Core.City;
using Stilargo.Gameplay.City;
using Stilargo.Infrastructure.Config;

namespace Stilargo.Tests.EditMode.City
{
    public sealed class OpenGroundSettingsTests
    {
        [Test]
        public void ShippedFile_NamesOnlyExistingProps()
        {
            OpenGroundSettings settings = OpenGroundConfig.Load();
            string[] known = Enum.GetNames(typeof(PropKind));

            foreach (string name in settings.GardenProps.Concat(settings.YardProps).Concat(settings.MeadowProps).Concat(settings.PlazaProps))
            {
                CollectionAssert.Contains(known, name);
            }
        }

        [Test]
        public void EmptyName_Throws()
        {
            Assert.Throws<ArgumentException>(() => new OpenGroundSettings().WithPlazaProps(new[] { "PlaneTree", " " }));
        }

        [Test]
        public void EmptyList_LeavesThePlotBare()
        {
            Assert.IsEmpty(new OpenGroundSettings().WithPlazaProps(Array.Empty<string>()).PlazaProps);
        }
    }
}
