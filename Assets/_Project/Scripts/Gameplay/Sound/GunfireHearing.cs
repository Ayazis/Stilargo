using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Sound;
using UnityEngine;

namespace Stilargo.Gameplay.Sound
{
    /// <summary>
    /// Turns unseen rival gunfire into pulses on the player's noise map. Added at runtime and set up through
    /// <see cref="Construct"/>.
    /// </summary>
    public sealed class GunfireHearing : MonoBehaviour
    {
        private readonly List<System.Numerics.Vector3> _listenerPositions = new List<System.Numerics.Vector3>();

        private IReadOnlyList<ICombatTarget> _listeners;
        private IVisibilityQuery _playerVisibility;
        private NoiseHearing _hearing;
        private NoiseMap _map;

        public NoiseMap Map => _map;

        public void Construct(
            NoiseSettings settings,
            IReadOnlyList<ICombatTarget> listeners,
            IVisibilityQuery playerVisibility,
            IRandomSource random)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            _listeners = listeners ?? throw new ArgumentNullException(nameof(listeners));
            _playerVisibility = playerVisibility ?? throw new ArgumentNullException(nameof(playerVisibility));
            _hearing = new NoiseHearing(settings, random);
            _map = new NoiseMap(settings);
        }

        public void HearShot(System.Numerics.Vector3 shooterPosition)
        {
            RequireConstructed();
            if (_playerVisibility.IsVisible(shooterPosition))
            {
                return;
            }

            CollectLivingListenerPositions();
            if (_hearing.TryHear(shooterPosition, _listenerPositions, out HeardNoise noise))
            {
                _map.Report(noise);
            }
        }

        private void Update()
        {
            if (_map == null)
            {
                return;
            }

            _map.Tick(Time.deltaTime);
        }

        private void CollectLivingListenerPositions()
        {
            _listenerPositions.Clear();
            for (int i = 0; i < _listeners.Count; i++)
            {
                ICombatTarget listener = _listeners[i];
                if (listener.IsAlive)
                {
                    _listenerPositions.Add(listener.Position);
                }
            }
        }

        private void RequireConstructed()
        {
            if (_map == null)
            {
                throw new InvalidOperationException($"{nameof(GunfireHearing)} used before {nameof(Construct)}.");
            }
        }
    }
}
