using System;
using System.Collections.Generic;
using NUnit.Framework;
using Stilargo.Editor.World;

namespace Stilargo.Tests.EditMode.World
{
    public sealed class BakedBuildingLooksTests
    {
        [Test]
        public void For_BakesBothSheetsNamedAfterTheModel()
        {
            IReadOnlyDictionary<string, HouseMaterialLook> looks = BakedBuildingLooks.For("RowHouseMidA");

            Assert.AreEqual("RowHouseMidABaked", looks["RowHouseMidABaked"].TextureSet);
            Assert.AreEqual(SurfaceMapping.UniqueUv, looks["RowHouseMidABaked"].Mapping);
            Assert.AreEqual("RowHouseMidARoofBaked", looks["RowHouseMidARoofBaked"].TextureSet);
            Assert.AreEqual(SurfaceMapping.UniqueUv, looks["RowHouseMidARoofBaked"].Mapping);
        }

        [TestCase("Glass")]
        [TestCase("LampGlow")]
        [TestCase("PlantPink")]
        [TestCase("PlantRed")]
        [TestCase("RoofUnder")]
        [TestCase("PartyWall")]
        public void For_CoversEverySlotTheBakeLeavesOut(string slot)
        {
            Assert.IsTrue(BakedBuildingLooks.For("House1").ContainsKey(slot));
        }

        [Test]
        public void For_KeepsGlassSeeThroughAndPlantsOnTheirOwnUvs()
        {
            IReadOnlyDictionary<string, HouseMaterialLook> looks = BakedBuildingLooks.For("House1");

            Assert.IsTrue(looks["Glass"].IsSeeThrough);
            Assert.AreEqual(SurfaceMapping.ScannedFoliage, looks["PlantPink"].Mapping);
            Assert.AreEqual(SurfaceMapping.ScannedFoliage, looks["PlantRed"].Mapping);
        }

        [Test]
        public void For_GivesEachBuildingItsOwnSheets()
        {
            IReadOnlyDictionary<string, HouseMaterialLook> house1 = BakedBuildingLooks.For("House1");

            Assert.IsFalse(house1.ContainsKey("RowHouseMidABaked"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("  ")]
        public void For_RejectsAMissingModelName(string model)
        {
            Assert.Throws<ArgumentException>(() => BakedBuildingLooks.For(model));
        }
    }
}
