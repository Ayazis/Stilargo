using System;
using NUnit.Framework;
using Stilargo.Core.Rendering;
using Stilargo.Infrastructure.Config;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class MeshDetailTests
    {
        [TestCase(Upscaler.Dlss, 100f, 2f)]
        [TestCase(Upscaler.Dlss, 50f, 4f)]
        [TestCase(Upscaler.Off, 50f, 2f)]
        public void ScreenError_GrowsAsFewerPixelsAreRendered(Upscaler upscaler, float renderScalePercent, float expected)
        {
            Assert.AreEqual(expected, new MeshDetail(2f).ScreenErrorPixelsFor(new UpscalingChoice(upscaler, renderScalePercent)), 1e-4f);
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        public void ErrorThatIsNotPositive_IsRejected(float errorPixels)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MeshDetail(errorPixels));
        }

        [Test]
        public void GraphicsJson_WithInvalidMeshDetail_FailsWithFileName()
        {
            const string json = "{\"defaultPresetName\":\"A\",\"meshDetailErrorPixels\":0,\"presets\":[{\"name\":\"A\",\"quality\":{\"upscaler\":\"dlss\",\"renderScalePercent\":67,\"shadowQuality\":\"high\"}}]}";
            var config = JsonUtility.FromJson<GraphicsConfig>(json);

            var exception = Assert.Throws<InvalidOperationException>(() => config.ToPresets());
            StringAssert.Contains(GraphicsConfig.FileName, exception.Message);
        }
    }
}
