using System.Collections.Generic;

namespace Stilargo.Gameplay.Water
{
    /// <summary>Everything that touches one water in one frame.</summary>
    internal sealed class WaveDisturbances
    {
        public const int MaxSplashes = 128;
        public const int MaxHulls = 32;

        private readonly List<WaveSplash> _splashes = new List<WaveSplash>();
        private readonly List<WaveHull> _hulls = new List<WaveHull>();

        public List<WaveSplash> Splashes => _splashes;

        public List<WaveHull> Hulls => _hulls;

        public bool IsAny => _splashes.Count > 0 || _hulls.Count > 0;

        /// <summary>Leaves out what the simulation has no room for; nobody misses the 129th drop.</summary>
        public void Add(WaveSplash splash)
        {
            if (_splashes.Count < MaxSplashes)
            {
                _splashes.Add(splash);
            }
        }

        public bool TryAdd(WaveHull hull)
        {
            if (_hulls.Count >= MaxHulls)
            {
                return false;
            }

            _hulls.Add(hull);
            return true;
        }

        public void Clear()
        {
            _splashes.Clear();
            _hulls.Clear();
        }
    }
}
