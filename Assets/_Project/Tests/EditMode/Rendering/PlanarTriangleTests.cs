using NUnit.Framework;
using Stilargo.Editor.Rendering;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Rendering
{
    public sealed class PlanarTriangleTests
    {
        private const float Tolerance = 0.0005f;

        private static readonly PlanarTriangle Base = new PlanarTriangle(Vector2.zero, new Vector2(0f, 1f), new Vector2(1f, 0f));

        [Test]
        public void Overlapping_Overlaps()
        {
            var inside = new PlanarTriangle(new Vector2(0.1f, 0.1f), new Vector2(0.1f, 0.3f), new Vector2(0.3f, 0.1f));

            Assert.IsTrue(Base.Overlaps(inside, Tolerance));
            Assert.IsTrue(inside.Overlaps(Base, Tolerance));
        }

        [Test]
        public void SharingOnlyAnEdge_DoesNotOverlap()
        {
            var neighbour = new PlanarTriangle(new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));

            Assert.IsFalse(Base.Overlaps(neighbour, Tolerance));
        }

        [Test]
        public void ApartFromEachOther_DoNotOverlap()
        {
            var far = new PlanarTriangle(new Vector2(5f, 5f), new Vector2(5f, 6f), new Vector2(6f, 5f));

            Assert.IsFalse(Base.Overlaps(far, Tolerance));
        }

        [Test]
        public void InPlane_KeepsDistancesWithinThePlane()
        {
            PlanarTriangle flat = PlanarTriangle.InPlane(Vector3.back, Vector3.zero, new Vector3(2f, 0f, 0f), new Vector3(0f, 3f, 0f));

            Assert.AreEqual(2f, flat.MaxX - flat.MinX, 0.0001f);
        }
    }
}
