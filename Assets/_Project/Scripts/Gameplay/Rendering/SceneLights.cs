using System;
using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>The scene's sun, its shadowless bounce fill and the scanned overcast sky, which <see cref="MatchLighting"/> sets per match.</summary>
    public sealed class SceneLights
    {
        private readonly Light _sun;
        private readonly Light _bounceFill;
        private readonly OvercastSky _overcastSky;

        public SceneLights(Light sun, Light bounceFill, AtmosphereAssets skies)
        {
            if (skies == null)
            {
                throw new ArgumentNullException(nameof(skies));
            }

            _overcastSky = skies.OvercastSky;
            DuskSky = skies.DuskSky;
            if (sun == null || bounceFill == null)
            {
                throw new ArgumentNullException(sun == null ? nameof(sun) : nameof(bounceFill), "The scene needs its sun and bounce fill light. Run Stilargo → Recreate Main Scene.");
            }

            _sun = sun;
            _bounceFill = bounceFill;
        }

        public Light Sun => _sun;

        public Light BounceFill => _bounceFill;

        public OvercastSky OvercastSky => _overcastSky;

        /// <summary>The painted sky of the blue hour.</summary>
        public Cubemap DuskSky { get; }
    }
}
