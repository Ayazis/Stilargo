using NUnit.Framework;
using Stilargo.Editor.Rendering;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Rendering
{
    /// <summary>Bark fixed to the world slides over a trunk that leans in the wind; it must be fixed to the tree.</summary>
    public sealed class SwayingBarkTests
    {
        private const string MappingSpace = "_ObjectSpaceUVMapping";
        private const string BaseColorMap = "_BaseColorMap";
        private const float ObjectSpace = 1f;
        private const float WorldSpace = 0f;
        private const float MetresPerTile = 2f;
        private const float Tolerance = 0.0001f;

        [TestCase("Bark")]
        [TestCase("BarkDark")]
        public void TownBark_IsFixedToTheTree(string material)
        {
            var bark = AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/World/CanalTownMaterials/{material}.mat");

            Assert.AreEqual(ObjectSpace, bark.GetFloat(MappingSpace));
        }

        [Test]
        public void MappingSpace_CanBeSwitchedBothWaysWithTheSameTileSize()
        {
            Material material = HdrpMaterials.CreateLit(Color.white);
            SurfaceTextures textures = SurfaceTextures.Load("pine_bark");
            try
            {
                // HDRP ignores its world scale in object space, so the tile size has to sit in the texture scale.
                HdrpMaterials.ApplyObjectTriplanarTextures(material, textures, MetresPerTile);
                Assert.AreEqual(ObjectSpace, material.GetFloat(MappingSpace));
                Assert.AreEqual(1f / MetresPerTile, material.GetTextureScale(BaseColorMap).x, Tolerance);

                HdrpMaterials.ApplyTriplanarTextures(material, textures, MetresPerTile);
                Assert.AreEqual(WorldSpace, material.GetFloat(MappingSpace));
                Assert.AreEqual(1f, material.GetTextureScale(BaseColorMap).x, Tolerance);
            }
            finally
            {
                Object.DestroyImmediate(material);
            }
        }
    }
}
