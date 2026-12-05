using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;

namespace Stilargo.Core.Intel
{
    /// <summary>
    /// What one team knows about who owns each building. Its own houses it always knows; another building's owner it
    /// learns when a unit sees the door from close by, or a scout (high Recon) sees it within their sight. The
    /// knowledge then stays as it was until someone looks again, so it can be out of date.
    /// </summary>
    public sealed class OwnershipIntel
    {
        private readonly IntelSettings _settings;
        private readonly IVisibilityQuery _sight;
        private HouseLedger _ledger;
        private readonly Dictionary<GarrisonBuilding, KnownOwner> _known = new Dictionary<GarrisonBuilding, KnownOwner>();
        private readonly List<GarrisonBuilding> _buildings = new List<GarrisonBuilding>();

        // Reused every look-around, so observing allocates nothing per frame.
        private readonly List<ObserverSnapshot> _looking = new List<ObserverSnapshot>();

        public OwnershipIntel(Team team, IntelSettings settings, IVisibilityQuery sight)
        {
            Team = team;
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _sight = sight ?? throw new ArgumentNullException(nameof(sight));
        }

        public Team Team { get; }

        /// <summary>The ledger of owners and the buildings whose owner can be learned; call once before use.</summary>
        public OwnershipIntel Track(HouseLedger ledger, IEnumerable<GarrisonBuilding> buildings)
        {
            _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            _buildings.AddRange(buildings ?? throw new ArgumentNullException(nameof(buildings)));
            return this;
        }

        /// <summary>Lets the team's units look around; buildings they see well enough get their owner recorded.</summary>
        public void Observe(IEnumerable<IIntelObserver> observers)
        {
            if (observers == null)
            {
                throw new ArgumentNullException(nameof(observers));
            }

            RequireTracked();
            TakeSnapshots(observers);
            foreach (GarrisonBuilding building in _buildings)
            {
                if (_sight.IsVisible(building.Entrance) && IsMadeOutByAnyone(building))
                {
                    _known[building] = ActualOwnerOf(building);
                }
            }
        }

        /// <summary>The owner as the team knows it; false while it never looked closely. Own standing houses are always known.</summary>
        public bool TryGetKnownOwner(GarrisonBuilding building, out KnownOwner owner)
        {
            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            RequireTracked();

            if (_ledger.TryGetHouse(building, out ClaimedHouse house) && house.IsAlive && house.IsOwnedBy(Team))
            {
                owner = new KnownOwner(Team, true);
                return true;
            }

            return _known.TryGetValue(building, out owner);
        }

        /// <summary>Buildings the team believes the given team holds standing.</summary>
        public int CountKnownOwnedBy(Team team)
        {
            int count = 0;
            foreach (GarrisonBuilding building in _buildings)
            {
                if (TryGetKnownOwner(building, out KnownOwner owner) && owner.IsOwnedBy(team))
                {
                    count++;
                }
            }

            return count;
        }

        private void RequireTracked()
        {
            if (_ledger == null)
            {
                throw new InvalidOperationException($"{nameof(OwnershipIntel)} needs {nameof(Track)} before use.");
            }
        }

        private void TakeSnapshots(IEnumerable<IIntelObserver> observers)
        {
            _looking.Clear();
            foreach (IIntelObserver observer in observers)
            {
                if (observer != null && observer.IsAlive)
                {
                    _looking.Add(new ObserverSnapshot(observer));
                }
            }
        }

        private bool IsMadeOutByAnyone(GarrisonBuilding building)
        {
            foreach (ObserverSnapshot observer in _looking)
            {
                if (CanMakeOut(observer, building))
                {
                    return true;
                }
            }

            return false;
        }

        private bool CanMakeOut(ObserverSnapshot observer, GarrisonBuilding building)
        {
            float distance = GroundDistance.Between(observer.Position, building.Entrance);
            bool isClose = distance <= _settings.CloseLookMetres;
            bool isScouted = observer.ReconLevel >= _settings.ScoutReconLevel && distance <= observer.SightRadiusMetres;
            return isClose || isScouted;
        }

        private KnownOwner ActualOwnerOf(GarrisonBuilding building)
        {
            if (!_ledger.TryGetHouse(building, out ClaimedHouse house))
            {
                return KnownOwner.Unoccupied;
            }

            return new KnownOwner(house.Owner, house.IsAlive);
        }
    }
}
