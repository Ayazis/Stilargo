using System;
using System.Collections.Generic;

namespace Stilargo.Core.City.CanalTown
{
    /// <summary>A shared shuttle. Riders board in arrival order. The boat rows back empty when called.</summary>
    public sealed class Ferry<T>
    {
        private readonly FerrySettings _settings;
        private readonly List<T> _north = new List<T>();
        private readonly List<T> _south = new List<T>();
        private readonly List<T> _aboard = new List<T>();
        private float _elapsed;

        public Ferry(FerrySettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _settings.Validate();
        }

        public CanalBank Departure { get; private set; } = CanalBank.North;

        public bool IsSailing { get; private set; }

        public float Progress => IsSailing ? _elapsed / _settings.CrossingSeconds : 0f;

        public IReadOnlyList<T> Passengers => _aboard;

        private List<T> Waiting => Departure == CanalBank.North ? _north : _south;

        public void Join(T rider, CanalBank bank)
        {
            if (_north.Contains(rider) || _south.Contains(rider) || _aboard.Contains(rider))
            {
                return;
            }

            List<T> queue = bank == CanalBank.North ? _north : _south;
            queue.Add(rider);
        }

        public void Remove(T rider)
        {
            _north.Remove(rider);
            _south.Remove(rider);
            _aboard.Remove(rider);
        }

        /// <summary>Returns riders due to disembark this tick, once per trip.</summary>
        public IReadOnlyList<T> Tick(float seconds)
        {
            if (!IsSailing && _north.Count + _south.Count == 0)
            {
                _elapsed = 0f;
                return Array.Empty<T>();
            }

            _elapsed += seconds;
            if (!IsSailing && _elapsed >= _settings.BoardingSeconds)
            {
                int count = Math.Min(Waiting.Count, _settings.Capacity);
                _aboard.AddRange(Waiting.GetRange(0, count));
                Waiting.RemoveRange(0, count);
                _elapsed -= _settings.BoardingSeconds;
                IsSailing = true;
            }

            if (!IsSailing || _elapsed < _settings.CrossingSeconds)
            {
                return Array.Empty<T>();
            }

            T[] arrivals = _aboard.ToArray();
            _aboard.Clear();
            _elapsed = 0f;
            Departure = Departure == CanalBank.North ? CanalBank.South : CanalBank.North;
            IsSailing = false;
            return arrivals;
        }
    }
}
