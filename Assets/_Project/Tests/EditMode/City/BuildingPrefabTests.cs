using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Gameplay.City;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Tests.EditMode.City
{
    /// <summary>The town can't be built from a building whose prefab lost what the editor measured from its model.</summary>
    public sealed class BuildingPrefabTests
    {
        private static readonly string[] Buildings =
        {
            "RowHouse", "CornerHouse", "Townhouse", "DetachedHome", "Farmhouse", "Workshop", "Church", "School", "Tavern", "RowHouseNarrowA",
            "RowHouseNarrowB", "RowHouseMidA", "RowHouseMidB", "RowHouseMidShop", "RowHouseWideA", "RowHouseWideB", "RowHouseWideShop",
            "CornerHouseRuinA", "CornerHouseRuinB", "CornerHouseRuinC", "CornerHouseRuinD", "RowRuinMidA", "RowRuinMidB", "RowRuinLowA", "RowRuinLowB",
            "RowRuinWideA", "RowRuinWideB", "RowRuinWideLowA", "RowRuinWideLowB", "RowRuinNarrowA", "RowRuinNarrowB"
        };

        [TestCaseSource(nameof(Buildings))]
        public void Building_KnowsItsRoofAndWalls(string building)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/World/{building}/{building}.prefab");

            Assert.IsNotNull(prefab);
            Assert.IsNotNull(prefab.GetComponent<RoofProfile>(), "roof");
            Assert.IsNotNull(prefab.GetComponent<WallProfile>(), "walls");
        }

        [Test]
        public void TownHouses_HaveBareWallToGrowOn()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/World/CornerHouse/CornerHouse.prefab");

            IReadOnlyList<Core.City.Growth.WallFace> sides = prefab.GetComponent<WallProfile>().InWorld();

            Assert.AreEqual(4, sides.Count);
            Assert.IsTrue(sides.Any(side => side.Columns > 20 && side.Rows > 20));
        }
    }
}
