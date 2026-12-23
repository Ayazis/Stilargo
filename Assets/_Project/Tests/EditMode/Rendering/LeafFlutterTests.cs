using System;
using NUnit.Framework;
using Stilargo.Core.Rendering;
using Stilargo.Editor.Rendering;
using Stilargo.Gameplay.Rendering;
using Stilargo.Infrastructure.Config;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class LeafFlutterTests
    {
        private const float Tolerance = 0.0001f;
        private const int AlphaTestedQueue = 2475;

        [Test]
        public void ShaderValues_AreInMetresAndRadiansPerSecond()
        {
            WindSettings wind = new WindSettings().WithGusts(0.4f, 10f).WithLeafFlutter(5f, 2f);

            Vector4 values = LeafFlutter.ShaderValuesOf(wind);

            Assert.AreEqual(0.05f, values.x, Tolerance);
            Assert.AreEqual(Mathf.PI, values.y, Tolerance);
            Assert.AreEqual(Mathf.PI / 5f, values.z, Tolerance);
            Assert.AreEqual(0.4f, values.w, Tolerance);
        }

        [Test]
        public void ShaderValues_AreZeroWithoutWind()
        {
            Assert.AreEqual(Vector4.zero, LeafFlutter.ShaderValuesOf(new WindSettings().Disabled()));
        }

        [TestCase("{ \"leafFlutterCentimetres\": -1 }")]
        [TestCase("{ \"leafFlutterCentimetres\": 60 }")]
        [TestCase("{ \"leafFlutterPeriodSeconds\": 0 }")]
        public void Config_RejectsImpossibleFlutter(string json)
        {
            var config = JsonUtility.FromJson<WindConfig>(json);

            Assert.Throws<InvalidOperationException>(() => config.ToSettings());
        }

        [Test]
        public void Shader_Compiles()
        {
            Shader shader = Shader.Find(HdrpMaterials.LeafFlutterShaderName);

            Assert.IsTrue(shader != null, "The shader is missing.");
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
        }

        [Test]
        public void MakeFluttering_KeepsTheMaterialsSettings()
        {
            Material material = HdrpMaterials.CreateLit(Color.white);
            try
            {
                // Not MakeFoliageCards: HDRP only gives saved materials a diffusion profile.
                HdrpMaterials.MakeDoubleSided(material);
                material.renderQueue = AlphaTestedQueue;

                HdrpMaterials.MakeFluttering(material);

                Assert.AreEqual(HdrpMaterials.LeafFlutterShaderName, material.shader.name);
                Assert.AreEqual(AlphaTestedQueue, material.renderQueue);
                Assert.IsTrue(material.IsKeywordEnabled("_DOUBLESIDED_ON"));
                Assert.IsTrue(material.GetShaderPassEnabled("MotionVectors"));
            }
            finally
            {
                Object.DestroyImmediate(material);
            }
        }
    }
}
