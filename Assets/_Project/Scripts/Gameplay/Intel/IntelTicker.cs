using System;
using System.Collections.Generic;
using Stilargo.Core.Intel;
using UnityEngine;

namespace Stilargo.Gameplay.Intel
{
    /// <summary>Lets both teams look at buildings and keeps the player's last-known enemy markers, on game time.</summary>
    public sealed class IntelTicker : MonoBehaviour
    {
        private readonly List<(OwnershipIntel Intel, IEnumerable<IIntelObserver> Observers)> _teams =
            new List<(OwnershipIntel Intel, IEnumerable<IIntelObserver> Observers)>();

        private LastKnownSightings _sightings;

        public void Construct(LastKnownSightings sightings)
        {
            if (_sightings != null)
            {
                throw new InvalidOperationException($"{nameof(IntelTicker)} is already constructed.");
            }

            _sightings = sightings ?? throw new ArgumentNullException(nameof(sightings));
        }

        /// <summary>Adds a team whose units learn building owners every frame.</summary>
        public void Watch(OwnershipIntel intel, IEnumerable<IIntelObserver> observers)
        {
            _teams.Add((intel ?? throw new ArgumentNullException(nameof(intel)), observers ?? throw new ArgumentNullException(nameof(observers))));
        }

        private void Update()
        {
            if (_sightings == null)
            {
                return;
            }

            foreach ((OwnershipIntel intel, IEnumerable<IIntelObserver> observers) in _teams)
            {
                intel.Observe(observers);
            }

            _sightings.Tick(Time.deltaTime);
        }
    }
}
