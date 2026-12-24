using NUnit.Framework;
using Stilargo.Editor.LookContest;
using UnityEngine;

namespace Stilargo.Tests.EditMode.LookContest
{
    public sealed class ContestMeshesTests
    {
        private const float Tolerance = 1e-4f;

        private Mesh _mesh;

        [TearDown]
        public void DestroyMesh()
        {
            Object.DestroyImmediate(_mesh);
        }

        [Test]
        public void Create_KeepsAnUpwardTriangleFacingUp()
        {
            _mesh = ContestMeshes.Create(new ContestMesh
            {
                material = "Paving",
                positions = new[] { 0f, 0f, 0f, 0f, 0f, 1f, 1f, 0f, 0f },
                normals = new[] { 0f, 1f, 0f, 0f, 1f, 0f, 0f, 1f, 0f },
                uvs = new float[0],
                colors = new float[0]
            });

            _mesh.RecalculateNormals();

            Assert.That(_mesh.normals[0], Is.EqualTo(Vector3.up));
        }

        [Test]
        public void CreateRing_FacesUp()
        {
            _mesh = ContestMeshes.CreateRing();

            foreach (Vector3 normal in _mesh.normals)
            {
                Assert.That(Vector3.Distance(normal, Vector3.up), Is.LessThan(Tolerance));
            }
        }
    }
}
