using System.Linq;
using NUnit.Framework;
using Stilargo.Editor.Rendering;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class CoplanarFaceFixTests
    {
        private const float Tolerance = 0.0001f;
        private const int Wall = 0;
        private const int Brick = 1;

        private Mesh _mesh;

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_mesh);
        }

        [Test]
        public void BrickOnAWall_MovesTheWallBehindTheBrick()
        {
            _mesh = WallWithBrick(0.2f, 0.2f, 0.4f, 0.3f);

            (int removed, int recessed) = CoplanarFaceFix.Apply(_mesh);

            Assert.AreEqual(0, removed);
            Assert.AreEqual(2, recessed);
            Assert.That(CornersOf(Wall).All(corner => Mathf.Abs(corner.z - CoplanarFaceFix.RecessMetres) < Tolerance));
            Assert.That(CornersOf(Brick).All(corner => Mathf.Abs(corner.z) < Tolerance));
        }

        [Test]
        public void BrickBesideAWall_StaysAsItIs()
        {
            _mesh = WallWithBrick(1f, 0f, 1.5f, 1f);

            (int removed, int recessed) = CoplanarFaceFix.Apply(_mesh);

            Assert.AreEqual(0, removed);
            Assert.AreEqual(0, recessed);
            Assert.That(CornersOf(Wall).All(corner => Mathf.Abs(corner.z) < Tolerance));
        }

        [Test]
        public void SameFaceInTwoMaterials_KeepsOneCopy()
        {
            _mesh = WallWithBrick(0f, 0f, 1f, 1f);

            (int removed, int recessed) = CoplanarFaceFix.Apply(_mesh);

            Assert.AreEqual(2, removed);
            Assert.AreEqual(0, recessed);
            Assert.AreEqual(2, (_mesh.GetTriangles(Wall).Length + _mesh.GetTriangles(Brick).Length) / 3);
        }

        [Test]
        public void MovedWall_KeepsItsNormalsAndUvs()
        {
            _mesh = WallWithBrick(0.2f, 0.2f, 0.4f, 0.3f);

            CoplanarFaceFix.Apply(_mesh);

            int corner = _mesh.GetTriangles(Wall)[0];
            Assert.AreEqual(Vector3.back, _mesh.normals[corner]);
            var uvs = new System.Collections.Generic.List<Vector2>();
            _mesh.GetUVs(0, uvs);
            Assert.AreEqual(_mesh.vertexCount, uvs.Count);
        }

        [Test]
        public void SingleMaterial_IsLeftAlone()
        {
            _mesh = Quad(0f, 0f, 1f, 1f);

            Assert.AreEqual((0, 0), CoplanarFaceFix.Apply(_mesh));
        }

        // A 1 m wall quad and a brick quad in the plane z = 0, both facing -z, as two materials.
        private static Mesh WallWithBrick(float left, float bottom, float right, float top)
        {
            Mesh wall = Quad(0f, 0f, 1f, 1f);
            Mesh brick = Quad(left, bottom, right, top);
            var mesh = new Mesh();
            mesh.SetVertices(wall.vertices.Concat(brick.vertices).ToArray());
            mesh.SetNormals(wall.normals.Concat(brick.normals).ToArray());
            mesh.SetUVs(0, wall.uv.Concat(brick.uv).ToArray());
            mesh.subMeshCount = 2;
            mesh.SetTriangles(wall.triangles, Wall);
            mesh.SetTriangles(brick.triangles.Select(index => index + 4).ToArray(), Brick);
            Object.DestroyImmediate(wall);
            Object.DestroyImmediate(brick);
            return mesh;
        }

        private static Mesh Quad(float left, float bottom, float right, float top)
        {
            var mesh = new Mesh
            {
                vertices = new[] { new Vector3(left, bottom, 0f), new Vector3(left, top, 0f), new Vector3(right, top, 0f), new Vector3(right, bottom, 0f) },
                normals = Enumerable.Repeat(Vector3.back, 4).ToArray(),
                uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            return mesh;
        }

        private Vector3[] CornersOf(int submesh)
        {
            Vector3[] vertices = _mesh.vertices;
            return _mesh.GetTriangles(submesh).Select(index => vertices[index]).ToArray();
        }
    }
}
