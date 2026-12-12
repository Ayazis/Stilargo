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

        [Test]
        public void For_LeavesTheInsideSheetToRuins()
        {
            Assert.IsFalse(BakedBuildingLooks.For("House1").ContainsKey("House1InsideBaked"));
        }

        [Test]
        public void ForRuin_KeepsEveryBakedBuildingLook()
        {
            IReadOnlyDictionary<string, HouseMaterialLook> looks = BakedBuildingLooks.ForRuin("House1Ruin");

            foreach (string slot in BakedBuildingLooks.For("House1Ruin").Keys)
            {
                Assert.IsTrue(looks.ContainsKey(slot), slot);
            }
        }

        [Test]
        public void ForRuin_BakesTheInsideSheetNamedAfterTheModel()
        {
            HouseMaterialLook inside = BakedBuildingLooks.ForRuin("House1Ruin")["House1RuinInsideBaked"];

            Assert.AreEqual("House1RuinInsideBaked", inside.TextureSet);
            Assert.AreEqual(SurfaceMapping.UniqueUv, inside.Mapping);
        }

        [TestCase("WeedGrass", "grass_medium_02")]
        [TestCase("WeedFern", "fern_02")]
        [TestCase("WeedBramble", "bramble_cards")]
        public void ForRuin_CutsTheWeedsFromTheirAtlases(string slot, string textureSet)
        {
            HouseMaterialLook weed = BakedBuildingLooks.ForRuin("House1Ruin")[slot];

            Assert.AreEqual(SurfaceMapping.LeafCards, weed.Mapping);
            Assert.AreEqual(textureSet, weed.TextureSet);
        }

        [Test]
        public void ForRuin_CutsTheIvyFromItsAtlasOnBarkStems()
        {
            IReadOnlyDictionary<string, HouseMaterialLook> looks = BakedBuildingLooks.ForRuin("House1Ruin");

            Assert.AreEqual(SurfaceMapping.LeafCards, looks["IvyLeaf"].Mapping);
            Assert.AreEqual("ivy_cards", looks["IvyLeaf"].TextureSet);
            Assert.AreEqual(SurfaceMapping.Projected, looks["IvyStem"].Mapping);
            Assert.IsTrue(looks["IvyStem"].IsTextured);
        }

        [Test]
        public void ForRuin_TilesTheIvyMassThroughItsUvsWithDepth()
        {
            HouseMaterialLook mass = BakedBuildingLooks.ForRuin("House1Ruin")["IvyMass"];

            Assert.AreEqual(SurfaceMapping.MetricUvRelief, mass.Mapping);
            Assert.AreEqual("ivy_mass", mass.TextureSet);
            Assert.Greater(mass.ParallaxCentimetres, 0f);
        }

        [Test]
        public void ForRuin_TintsThePaleGrassGreener()
        {
            HouseMaterialLook grass = BakedBuildingLooks.ForRuin("House1Ruin")["WeedGrass"];

            Assert.Greater(grass.Color.g, grass.Color.r);
            Assert.Greater(grass.Color.g, grass.Color.b);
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
