using System;
using System.Numerics;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;

namespace Stilargo.Core.Injuries
{
    /// <summary>
    /// The doors of a team's standing claimed houses, where carried soldiers are saved. Knows no houses until
    /// <see cref="Use"/> is called, because the ledger is made after the units.
    /// </summary>
    public sealed class TeamShelters
    {
        private readonly Team _team;
        private readonly float _radiusMetres;
        private HouseLedger _ledger;

        public TeamShelters(Team team, float radiusMetres)
        {
            if (!(radiusMetres > 0f) || float.IsInfinity(radiusMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(radiusMetres), radiusMetres, "Radius must be positive and finite.");
            }

            _team = team;
            _radiusMetres = radiusMetres;
        }

        public void Use(HouseLedger ledger)
        {
            _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
        }

        public bool IsNear(Vector3 position)
        {
            if (_ledger == null)
            {
                return false;
            }

            foreach (ClaimedHouse house in _ledger.Houses)
            {
                if (house.IsAlive && house.IsOwnedBy(_team) && GroundDistance.Between(house.Position, position) <= _radiusMetres)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
