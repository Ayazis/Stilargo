using System;
using System.Numerics;

namespace Stilargo.Core.Sound
{
    /// <summary>Where every sound that matters to the game is made, for whoever listens or draws it.</summary>
    public sealed class SoundField
    {
        private readonly SoundPropagation _propagation;

        public SoundField(SoundPropagation propagation)
        {
            _propagation = propagation ?? throw new ArgumentNullException(nameof(propagation));
        }

        /// <summary>Raised for every sound; the wave is only valid during the call.</summary>
        public event Action<SoundWave> SoundMade;

        /// <summary>A sound that needs an open way or a door to get through; one that carries zero metres is silent.</summary>
        public void Make(Vector3 source, float radiusMetres)
        {
            MakeLoud(source, radiusMetres, 0f);
        }

        /// <summary>A sound loud enough to be heard straight through walls up to <paramref name="throughWallsMetres"/>.</summary>
        public void MakeLoud(Vector3 source, float radiusMetres, float throughWallsMetres)
        {
            if (radiusMetres > 0f)
            {
                SoundMade?.Invoke(_propagation.Spread(source, radiusMetres, throughWallsMetres));
            }
        }
    }
}
