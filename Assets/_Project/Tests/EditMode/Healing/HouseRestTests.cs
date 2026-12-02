using NUnit.Framework;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;
using Stilargo.Core.Healing;
using Stilargo.Tests.EditMode.Rival;

namespace Stilargo.Tests.EditMode.Healing
{
    public sealed class HouseRestTests
    {
        private const float Tolerance = 0.0001f;
        private const float RatePerSecond = 0.1f;

        private RivalTestWorld _test;
        private HouseRest _rest;

        [SetUp]
        public void SetUp()
        {
            _test = new RivalTestWorld();
            _rest = new HouseRest(_test.Ledger, new HealingSettings().WithHouseHealing(RatePerSecond));
        }

        [Test]
        public void Tick_HealsASoldierRestingInItsOwnTeamsHouse()
        {
            FakePatient patient = Garrison(_test.ClaimHouse(), Team.Blue);

            _rest.Tick(2f);

            Assert.AreEqual(2f * RatePerSecond, patient.Healed, Tolerance);
        }

        [Test]
        public void Tick_DoesNotHealASoldierInTheOtherTeamsHouse()
        {
            FakePatient patient = Garrison(_test.ClaimRivalHouse(), Team.Blue);

            _rest.Tick(2f);

            Assert.AreEqual(0f, patient.Healed, Tolerance);
        }

        [Test]
        public void Tick_DoesNotHealInADestroyedHouse()
        {
            ClaimedHouse house = _test.ClaimHouse();
            FakePatient patient = Garrison(house, Team.Blue);
            house.TakeDamage(house.MaxHealth);

            _rest.Tick(2f);

            Assert.AreEqual(0f, patient.Healed, Tolerance);
        }

        [Test]
        public void Health_Heal_StopsAtTheMaximumAndLeavesTheDeadDead()
        {
            var health = new Health(100f);
            health.TakeDamage(30f);
            health.Heal(50f);
            Assert.AreEqual(100f, health.Current, Tolerance);

            health.TakeDamage(100f);
            health.Heal(50f);
            Assert.IsFalse(health.IsAlive);
        }

        private static FakePatient Garrison(ClaimedHouse house, Team team)
        {
            var patient = new FakePatient(team);
            Assert.IsTrue(house.Building.TryOccupy(patient, out _));
            return patient;
        }

        private sealed class FakePatient : IHealable
        {
            private readonly Team _team;

            public FakePatient(Team team)
            {
                _team = team;
            }

            public float Healed { get; private set; }

            public bool IsOnTeam(Team team)
            {
                return team == _team;
            }

            public void HealFraction(float fractionOfMax)
            {
                Healed += fractionOfMax;
            }
        }
    }
}
