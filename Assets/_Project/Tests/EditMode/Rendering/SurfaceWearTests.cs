using System;
using NUnit.Framework;
using Stilargo.Core.Rendering;
using Stilargo.Gameplay.Rendering;
using Stilargo.Infrastructure.Config;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class SurfaceWearTests
    {
        [Test]
        public void ShippedFile_Loads()
        {
            Assert.DoesNotThrow(() => SurfaceWearConfig.Load());
        }

        [Test]
        public void ShaderValues_AreDampPuddlesAndPaving()
        {
            SurfaceWearSettings settings = new SurfaceWearSettings(0.9f, 1.2f).WithPuddles(-0.1f, 0.8f);

            Assert.AreEqual(new Vector4(0.9f, -0.1f, 0.8f, 1.2f), SurfaceWearView.ShaderValuesOf(settings));
        }

        [TestCase("{\"dampShare\": 2}")]
        [TestCase("{\"pavingBrightness\": -1}")]
        [TestCase("{\"puddleShift\": 0.9}")]
        [TestCase("{\"puddleSmoothness\": 1.5}")]
        public void ConfigWithInvalidValue_FailsNamingTheFile(string json)
        {
            var config = new SurfaceWearConfig();
            JsonUtility.FromJsonOverwrite(json, config);

            InvalidOperationException failure = Assert.Throws<InvalidOperationException>(() => config.ToSettings());

            StringAssert.Contains(SurfaceWearConfig.FileName, failure.Message);
        }
    }
}
