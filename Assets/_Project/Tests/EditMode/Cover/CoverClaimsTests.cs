using System.Numerics;
using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Cover;

namespace Stilargo.Tests.EditMode.Cover
{
    public sealed class CoverClaimsTests
    {
        private readonly object _abel = new object();
        private readonly object _bruno = new object();
        private CoverClaims _claims;
        private CoverPoint _first;
        private CoverPoint _second;

        [SetUp]
        public void SetUp()
        {
            _claims = new CoverClaims();
            _first = Point(0f);
            _second = Point(5f);
        }

        [Test]
        public void Claimed_IsTakenForOthersButFreeForTheHolder()
        {
            Assert.IsTrue(_claims.TryClaim(_first, _abel));

            Assert.IsFalse(_claims.IsFreeFor(_first, _bruno));
            Assert.IsTrue(_claims.IsFreeFor(_first, _abel));
            Assert.IsFalse(_claims.TryClaim(_first, _bruno));
        }

        [Test]
        public void NewClaim_GivesUpTheOldPoint()
        {
            _claims.TryClaim(_first, _abel);

            _claims.TryClaim(_second, _abel);

            Assert.IsTrue(_claims.IsFreeFor(_first, _bruno));
            Assert.IsTrue(_claims.TryGetClaim(_abel, out CoverPoint held));
            Assert.AreSame(_second, held);
        }

        [Test]
        public void Release_FreesThePoint()
        {
            _claims.TryClaim(_first, _abel);

            _claims.Release(_abel);

            Assert.IsTrue(_claims.IsFreeFor(_first, _bruno));
            Assert.IsFalse(_claims.TryGetClaim(_abel, out _));
        }

        private static CoverPoint Point(float x)
        {
            return new CoverPoint(new Vector3(x, 0f, 0f), new Vector3(1f, 0f, 0f), new CombatProtection(0.5f, 1f));
        }
    }
}
