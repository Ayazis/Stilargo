using NUnit.Framework;
using Stilargo.Core.Rendering;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class PinnedGraphicsChoicesTests
    {
        [Test]
        public void Options_StartFromThePinnedPreset_WhateverIsSavedLater()
        {
            GraphicsPresets presets = GraphicsFixtures.Presets();
            var store = new PinnedGraphicsChoices(GraphicsChoices.FromPreset(presets.Find("Low"), GraphicsFixtures.Display()));
            new GraphicsOptions(presets, GraphicsFixtures.Capabilities(new FakeUpscalerSupport()), store).NextPreset();

            var options = new GraphicsOptions(presets, GraphicsFixtures.Capabilities(new FakeUpscalerSupport()), store);

            Assert.AreEqual("Low", options.Choices.PresetName);
        }
    }
}
