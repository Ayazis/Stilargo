using NUnit.Framework;
using Stilargo.Gameplay.Rendering;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class TintedMaterialsTests
    {
        private const float Tolerance = 1e-3f;
        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");

        private TintedMaterials _tinted;
        private Material _plaster;

        [SetUp]
        public void CreateMaterials()
        {
            _tinted = new TintedMaterials();
            _plaster = new Material(Shader.Find("HDRP/Lit")) { name = "PlasterOchre" };
            _plaster.SetColor(BaseColour, new Color(0.8f, 0.6f, 0.4f, 1f));
        }

        [TearDown]
        public void DestroyMaterials()
        {
            Object.DestroyImmediate(_plaster);
        }

        [Test]
        public void Multiplied_TintsACopyAndLeavesTheOriginal()
        {
            Material copy = _tinted.Multiplied(_plaster, new Color(0.5f, 1f, 1f));

            Assert.AreNotSame(_plaster, copy);
            Assert.AreEqual(0.4f, copy.GetColor(BaseColour).r, Tolerance);
            Assert.AreEqual(0.6f, copy.GetColor(BaseColour).g, Tolerance);
            Assert.AreEqual(0.8f, _plaster.GetColor(BaseColour).r, Tolerance);
        }

        [Test]
        public void SameTint_SharesOneCopy()
        {
            var tint = new Color(0.9f, 0.9f, 0.88f);

            Assert.AreSame(_tinted.Multiplied(_plaster, tint), _tinted.Multiplied(_plaster, tint));
            Assert.AreEqual(1, _tinted.Count);
        }

        [Test]
        public void TintOfOne_NeedsNoCopy()
        {
            Assert.AreSame(_plaster, _tinted.Multiplied(_plaster, Color.white));
            Assert.AreEqual(0, _tinted.Count);
        }

        [Test]
        public void Copy_KeepsTheNameThatSlotsAreFoundBy()
        {
            Assert.AreEqual("PlasterOchre", _tinted.Multiplied(_plaster, Color.grey).name);
        }
    }
}
