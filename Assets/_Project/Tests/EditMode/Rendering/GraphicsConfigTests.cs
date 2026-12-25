using System;
using System.IO;
using NUnit.Framework;
using Stilargo.Core.Rendering;
using Stilargo.Infrastructure.Config;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class GraphicsConfigTests
    {
        private string _path;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Path.GetTempPath(), $"GraphicsChoices-{Guid.NewGuid():N}.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (File.Exists(_path))
            {
                File.Delete(_path);
            }
        }

        [Test]
        public void ShippedGraphicsJson_LoadsWithHighAsDefault()
        {
            GraphicsPresets presets = GraphicsConfig.Load();

            Assert.AreEqual("High", presets.Default.Name);
            Assert.AreEqual(Upscaler.Dlss, presets.Default.Quality.Upscaling.Upscaler);
        }

        [Test]
        public void UnknownUpscaler_FailsWithFileName()
        {
            const string json = "{\"defaultPresetName\":\"A\",\"presets\":[{\"name\":\"A\",\"quality\":{\"upscaler\":\"magic\",\"renderScalePercent\":67,\"shadowQuality\":\"high\"}}]}";
            var config = JsonUtility.FromJson<GraphicsConfig>(json);

            var exception = Assert.Throws<InvalidOperationException>(() => config.ToPresets());
            StringAssert.Contains(GraphicsConfig.FileName, exception.Message);
        }

        [Test]
        public void ChoicesFile_RoundTrips()
        {
            var file = new GraphicsChoicesFile(_path);
            GraphicsQuality quality = GraphicsFixtures.Quality(Upscaler.Fsr2, 58f, GraphicsEffects.ContactShadows | GraphicsEffects.AmbientOcclusion)
                .WithScene(new SceneDetail(new MeshDetail(7f), 40f));
            var display = new DisplayChoice(GraphicsFixtures.Hd, WindowMode.Windowed, FrameRateLimit.Capped(144));
            file.Save(new GraphicsChoices(null, quality, display));

            Assert.IsTrue(file.TryLoad(out GraphicsChoices loaded));

            Assert.IsTrue(loaded.IsCustom);
            Assert.AreEqual(Upscaler.Fsr2, loaded.Quality.Upscaling.Upscaler);
            Assert.AreEqual(58f, loaded.Quality.Upscaling.RenderScalePercent);
            Assert.AreEqual(quality.Effects, loaded.Quality.Effects);
            Assert.AreEqual(7f, loaded.Quality.Scene.Models.ErrorPixels);
            Assert.AreEqual(40f, loaded.Quality.Scene.PlantDistancePercent);
            Assert.AreEqual(display, loaded.Display);
        }

        [Test]
        public void MissingChoicesFile_LoadsNothing()
        {
            Assert.IsFalse(new GraphicsChoicesFile(_path).TryLoad(out GraphicsChoices _));
        }

        [Test]
        public void BrokenChoicesFile_FailsWithItsPath()
        {
            File.WriteAllText(_path, "{\"windowMode\":\"sideways\",\"widthPixels\":800,\"heightPixels\":600}");

            var exception = Assert.Throws<InvalidOperationException>(() => new GraphicsChoicesFile(_path).TryLoad(out GraphicsChoices _));
            StringAssert.Contains(_path, exception.Message);
        }
    }
}
