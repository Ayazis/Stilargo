using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Stilargo.Editor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class TreeCardsTests
    {
        private const int CornersPerCard = 4;
        private static readonly string[] Slots = { "PlaneLeafCard" };

        private Mesh _mesh;

        [TearDown]
        public void DestroyMesh()
        {
            Object.DestroyImmediate(_mesh);
        }

        [Test]
        public void ShowOneSetPerLevel_ShowsTwigsUpCloseAndBoughsFarAway()
        {
            // Boughs 0 and 6 lie between the twigs, as an exporter may order them.
            _mesh = Tree(levels: 4, boughs: new[] { 0, 6 }, cards: 12);

            int changed = TreeCards.ShowOneSetPerLevel(_mesh, Slots);

            Assert.AreEqual(1, changed);
            CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4, 5, 7, 8, 9, 10, 11 }, CardsAt(0));
            Assert.AreEqual(6, CardsAt(1).Length, "60 % of the twigs");
            CollectionAssert.IsSubsetOf(CardsAt(1), CardsAt(0));
            CollectionAssert.AreEquivalent(new[] { 0, 6 }, CardsAt(2));
            CollectionAssert.AreEquivalent(new[] { 0, 6 }, CardsAt(3));
        }

        [Test]
        public void ShowOneSetPerLevel_KeepsTheFlutterColours()
        {
            _mesh = Tree(levels: 3, boughs: new[] { 1 }, cards: 3);

            TreeCards.ShowOneSetPerLevel(_mesh, Slots);

            Assert.AreEqual(3 * CornersPerCard, _mesh.colors32.Length);
        }

        [Test]
        public void ShowOneSetPerLevel_LeavesOtherSlotsAlone()
        {
            _mesh = Tree(levels: 3, boughs: new[] { 1 }, cards: 3);

            Assert.AreEqual(0, TreeCards.ShowOneSetPerLevel(_mesh, new[] { "Bark" }));
            Assert.AreEqual(3, CardsAt(2).Length);
        }

        [Test]
        public void ShowOneSetPerLevel_RefusesATreeWithoutCoarserLevels()
        {
            _mesh = Tree(levels: 2, boughs: new[] { 1 }, cards: 3);

            Assert.Throws<InvalidOperationException>(() => TreeCards.ShowOneSetPerLevel(_mesh, Slots));
        }

        [Test]
        public void ShowOneSetPerLevel_RefusesATreeWithoutBoughs()
        {
            _mesh = Tree(levels: 3, boughs: new int[0], cards: 3);

            Assert.Throws<InvalidOperationException>(() => TreeCards.ShowOneSetPerLevel(_mesh, Slots));
        }

        // Cards of two triangles each (card k's corners are vertices 4k..4k+3), every level drawing all of them.
        private static Mesh Tree(int levels, int[] boughs, int cards)
        {
            var vertices = new List<Vector3>();
            var colours = new List<Color32>();
            var indices = new List<int>();
            for (int card = 0; card < cards; card++)
            {
                int first = vertices.Count;
                vertices.AddRange(new[] { new Vector3(card, 0, 0), new Vector3(card + 1, 0, 0), new Vector3(card + 1, 1, 0), new Vector3(card, 1, 0) });
                indices.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
                byte blue = boughs.Contains(card) ? byte.MaxValue : (byte)0;
                colours.AddRange(Enumerable.Repeat(new Color32(200, 90, blue, 255), CornersPerCard));
            }

            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetColors(colours);
            mesh.SetIndexBufferParams(indices.Count, IndexFormat.UInt32);
            mesh.SetIndexBufferData(indices, 0, 0, indices.Count);
            mesh.subMeshCount = 1;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, indices.Count));
            mesh.lodCount = levels;
            mesh.SetLods(Enumerable.Repeat(new MeshLodRange(0, (uint)indices.Count), levels).ToList(), 0, MeshUpdateFlags.Default);
            return mesh;
        }

        private int[] CardsAt(int level)
        {
            int[] indices = _mesh.GetIndices(submesh: 0, applyBaseVertex: false, meshLod: level);
            return indices.Select(index => index / CornersPerCard).Distinct().ToArray();
        }
    }
}
