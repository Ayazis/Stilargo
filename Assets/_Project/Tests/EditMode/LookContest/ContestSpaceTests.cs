using NUnit.Framework;
using Stilargo.Editor.LookContest;
using UnityEngine;

namespace Stilargo.Tests.EditMode.LookContest
{
    public sealed class ContestSpaceTests
    {
        private const float Tolerance = 1e-4f;

        [Test]
        public void Point_MirrorsX()
        {
            Vector3 point = ContestSpace.Point(new ContestPoint { x = 2f, y = 3f, z = 4f });

            Assert.That(point, Is.EqualTo(new Vector3(-2f, 3f, 4f)));
        }

        [TestCase(0f)]
        [TestCase(0.6f)]
        [TestCase(-2.1f)]
        public void Turn_FacesWhereTheMirroredModelFaces(float radians)
        {
            var facing = new ContestPoint { x = Mathf.Sin(radians), z = Mathf.Cos(radians) };

            Vector3 turned = ContestSpace.Turn(radians) * Vector3.forward;

            Assert.That(Vector3.Distance(turned, ContestSpace.Point(facing)), Is.LessThan(Tolerance));
        }
    }
}
