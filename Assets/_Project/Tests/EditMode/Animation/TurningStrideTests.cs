using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Animation;

namespace Stilargo.Tests.EditMode.Animation
{
    public sealed class TurningStrideTests
    {
        private const float Tolerance = 0.001f;

        [Test]
        public void MustTurnFirst_WhenTheWayLeadsBack()
        {
            Assert.IsTrue(TurningStride.MustTurnFirst(Vector3.UnitZ, -Vector3.UnitZ));
        }

        [Test]
        public void MustTurnFirst_WhenTheWayLeadsSideways()
        {
            Assert.IsTrue(TurningStride.MustTurnFirst(Vector3.UnitZ, Vector3.UnitX));
        }

        [Test]
        public void MustTurnFirst_IsFalseForASlightBend()
        {
            Assert.IsFalse(TurningStride.MustTurnFirst(Vector3.UnitZ, new Vector3(0.2f, 0f, 1f)));
        }

        [Test]
        public void MustTurnFirst_IsFalseWithoutADirection()
        {
            Assert.IsFalse(TurningStride.MustTurnFirst(Vector3.UnitZ, Vector3.Zero));
        }

        [Test]
        public void CarriedVelocity_NeverGoesBackwards()
        {
            Assert.AreEqual(Vector3.Zero, TurningStride.CarriedVelocity(Vector3.UnitZ, new Vector3(0f, 0f, -3.8f)));
        }

        [Test]
        public void CarriedVelocity_DropsTheSidewaysSlip()
        {
            Vector3 carried = TurningStride.CarriedVelocity(Vector3.UnitZ, new Vector3(2f, 0f, 1f));
            Assert.AreEqual(0f, carried.X, Tolerance);
            Assert.AreEqual(1f, carried.Z, Tolerance);
        }
    }
}
