using System;
using NUnit.Framework;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Infrastructure.Config;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Interiors
{
    public sealed class StartHouseWearConfigTests
    {
        [Test]
        public void Load_ShippedFile_IsValid()
        {
            Assert.DoesNotThrow(() => StartHouseWearConfig.Load());
        }

        [Test]
        public void ToSettings_EmptyFile_UsesDefaults()
        {
            WallWearSettings settings = Parse("{}");

            Assert.AreEqual(WallWearSettings.DefaultGroundPlasterShare, settings.GroundPlasterShare);
            Assert.AreEqual(WallWearSettings.DefaultLongestSheetMetres, settings.LongestSheetMetres);
        }

        [TestCase("{\"groundPlasterShare\": 1.2}")]
        [TestCase("{\"upperPlasterShare\": -0.1}")]
        [TestCase("{\"shortestSheetMetres\": 0}")]
        [TestCase("{\"shortestSheetMetres\": 4, \"longestSheetMetres\": 3}")]
        [TestCase("{\"footDampShare\": 2}")]
        [TestCase("{\"wallHoleShare\": -1}")]
        [TestCase("{\"innerWallHoleShare\": 3}")]
        [TestCase("{\"floorHoleShare\": 1.5}")]
        [TestCase("{\"floorHoleOverhangMetres\": -0.1}")]
        [TestCase("{\"floorHoleOverhangMetres\": 0.5}")]
        public void ToSettings_InvalidValue_NamesTheFile(string json)
        {
            var exception = Assert.Throws<InvalidOperationException>(() => Parse(json));

            StringAssert.Contains(StartHouseWearConfig.FileName, exception.Message);
        }

        private static WallWearSettings Parse(string json)
        {
            return JsonUtility.FromJson<StartHouseWearConfig>(json).ToSettings();
        }
    }
}
