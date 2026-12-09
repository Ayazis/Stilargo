using System;
using NUnit.Framework;
using Stilargo.Editor.World;
using UnityEngine;

namespace Stilargo.Tests.EditMode.World
{
    public sealed class HouseMaterialLookTests
    {
        [Test]
        public void Glazed_IsSeeThroughAtItsOpacity()
        {
            HouseMaterialLook glass = HouseMaterialLook.Glazed(Color.black, 0.9f, 0.4f);

            Assert.IsTrue(glass.IsSeeThrough);
            Assert.AreEqual(0.4f, glass.Opacity);
            Assert.IsFalse(glass.IsTextured);
        }

        [Test]
        public void OtherLooks_AreOpaque()
        {
            HouseMaterialLook paint = HouseMaterialLook.Painted(Color.white, 0.2f);

            Assert.IsFalse(paint.IsSeeThrough);
            Assert.AreEqual(1f, paint.Opacity);
        }

        [Test]
        public void Baked_IsMappedThroughTheModelsOwnUvsUntintedAndUnworn()
        {
            HouseMaterialLook baked = HouseMaterialLook.Baked("House1Baked");

            Assert.AreEqual(SurfaceMapping.UniqueUv, baked.Mapping);
            Assert.AreEqual("House1Baked", baked.TextureSet);
            Assert.AreEqual(Color.white, baked.Color);
            Assert.IsFalse(baked.IsWorn);
            Assert.IsFalse(baked.IsSeeThrough);
        }

        [TestCase(0f)]
        [TestCase(1f)]
        [TestCase(-0.1f)]
        [TestCase(float.NaN)]
        public void Glazed_RejectsOpacityThatIsNotPartlySeeThrough(float opacity)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => HouseMaterialLook.Glazed(Color.black, 0.9f, opacity));
        }
    }
}
