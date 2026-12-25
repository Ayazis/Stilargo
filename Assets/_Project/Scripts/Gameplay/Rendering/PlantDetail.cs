using System;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>From which distances plants get coarser, stop casting shadows and disappear.</summary>
    public sealed class PlantDetail
    {
        private readonly float[] _coarserFromMetres;

        /// <param name="coarserFromMetres">Where each next coarser mesh takes over, nearest first.</param>
        public PlantDetail(float[] coarserFromMetres, float shadowDistanceMetres, float drawDistanceMetres)
        {
            _coarserFromMetres = coarserFromMetres ?? throw new ArgumentNullException(nameof(coarserFromMetres));
            ShadowDistanceMetres = shadowDistanceMetres;
            DrawDistanceMetres = drawDistanceMetres;
        }

        public float ShadowDistanceMetres { get; }

        public float DrawDistanceMetres { get; }

        /// <summary>Whether water mirrors these plants; each one mirrored is drawn once more.</summary>
        public bool IsMirrored { get; private set; } = true;

        public PlantDetail Unmirrored()
        {
            IsMirrored = false;
            return this;
        }

        public int LevelAt(float distanceMetres)
        {
            int level = 0;
            while (level < _coarserFromMetres.Length && distanceMetres >= _coarserFromMetres[level])
            {
                level++;
            }

            return level;
        }
    }
}
