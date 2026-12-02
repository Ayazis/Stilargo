using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Cover;

namespace Stilargo.Tests.EditMode.Cover
{
    public sealed class CoverChoiceTests
    {
        private const float Tolerance = 0.0001f;
        private static readonly Vector3 FacingEast = new Vector3(1f, 0f, 0f);
        private static readonly Vector3 FacingWest = new Vector3(-1f, 0f, 0f);
        private static readonly Vector3 ThreatEast = new Vector3(20f, 0f, 0f);

        private CoverChoice _choice;

        [SetUp]
        public void SetUp()
        {
            SuppressionSettings settings = new SuppressionSettings()
                .WithCoverSearchRadius(10f, 1f)
                .WithCoverSearchTime(2f, 0.5f, 0.5f)
                .WithFlankAngle(70f);
            _choice = new CoverChoice(settings);
        }

        [Test]
        public void SearchRadius_GrowsWithAssault()
        {
            Assert.AreEqual(10f, _choice.SearchRadiusFor(0), Tolerance);
            Assert.AreEqual(14f, _choice.SearchRadiusFor(4), Tolerance);
        }

        [Test]
        public void SearchSeconds_ShrinkWithAssault_DownToTheMinimum()
        {
            Assert.AreEqual(2f, _choice.SearchSecondsFor(0), Tolerance);
            Assert.AreEqual(1f, _choice.SearchSecondsFor(2), Tolerance);
            Assert.AreEqual(0.5f, _choice.SearchSecondsFor(10), Tolerance);
        }

        [Test]
        public void IsFlanked_ShooterInFront_IsFalse()
        {
            Assert.IsFalse(_choice.IsFlanked(Point(0f, FacingEast, 0.5f), ThreatEast));
        }

        [Test]
        public void IsFlanked_ShooterAlongTheWall_IsTrue()
        {
            Assert.IsTrue(_choice.IsFlanked(Point(0f, FacingEast, 0.5f), new Vector3(0f, 0f, 20f)));
        }

        [Test]
        public void IsFlanked_ShooterBehind_IsTrue()
        {
            Assert.IsTrue(_choice.IsFlanked(Point(0f, FacingWest, 0.5f), ThreatEast));
        }

        [Test]
        public void Choose_SkipsFlankedAndTakenPoints()
        {
            CoverPoint flanked = Point(1f, FacingWest, 0.5f);
            CoverPoint taken = Point(2f, FacingEast, 0.5f);
            CoverPoint free = Point(3f, FacingEast, 0.5f);

            CoverPoint chosen = _choice.Choose(new[] { flanked, taken, free }, ThreatEast, point => point != taken);

            Assert.AreSame(free, chosen);
        }

        [Test]
        public void Choose_PrefersBetterProtection_ThenNearest()
        {
            CoverPoint nearWeak = Point(1f, FacingEast, 0.7f);
            CoverPoint farStrong = Point(3f, FacingEast, 0.4f);
            CoverPoint farthestStrong = Point(4f, FacingEast, 0.4f);

            CoverPoint chosen = _choice.Choose(new[] { nearWeak, farStrong, farthestStrong }, ThreatEast, point => true);

            Assert.AreSame(farStrong, chosen);
        }

        [Test]
        public void Choose_NothingSuitable_ReturnsNull()
        {
            Assert.IsNull(_choice.Choose(new[] { Point(1f, FacingWest, 0.5f) }, ThreatEast, point => true));
        }

        private static CoverPoint Point(float x, Vector3 normal, float hitChanceMultiplier)
        {
            return new CoverPoint(new Vector3(x, 0f, 0f), normal, new CombatProtection(hitChanceMultiplier, 1f));
        }
    }
}
