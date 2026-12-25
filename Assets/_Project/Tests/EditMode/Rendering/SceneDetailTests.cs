using System;
using NUnit.Framework;
using Stilargo.Core.Rendering;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class SceneDetailTests
    {
        [TestCase(0f)]
        [TestCase(101f)]
        [TestCase(float.NaN)]
        public void PlantDistanceOutOfRange_IsRejected(float percent)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SceneDetail(MeshDetail.Default, percent));
        }

        [Test]
        public void ChangingAnotherSetting_KeepsTheSceneDetail()
        {
            var scene = new SceneDetail(new MeshDetail(10f), 60f);
            GraphicsQuality low = GraphicsFixtures.Quality(Upscaler.Dlss, 50f, GraphicsEffects.None).WithScene(scene);

            GraphicsQuality custom = low.WithShadows(ShadowQuality.Medium)
                .WithWater(WaterQuality.Ultra)
                .WithEffectToggled(GraphicsEffects.Reflections)
                .WithUpscaling(new UpscalingChoice(Upscaler.Fsr2, 67f));

            Assert.AreSame(scene, custom.Scene);
            Assert.AreEqual(WaterQuality.Ultra, custom.Water);
        }
    }
}
