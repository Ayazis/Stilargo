using System;
using System.Numerics;
using Stilargo.Core.City;

namespace Stilargo.Core.Water
{
    /// <summary>Something small and loose on the water: it slides down the waves' slopes and stays between the banks.</summary>
    public sealed class Drifter
    {
        private const float GravityMetresPerSecondSquared = 9.81f;
        private const float DragPerSecond = 0.7f;
        private const float BankMetres = 0.3f;

        private readonly GroundRect _water;
        private Vector2 _velocity;

        public Drifter(GroundRect water, Vector2 place)
        {
            _water = water;
            Place = place;
        }

        /// <summary>World x and z.</summary>
        public Vector2 Place { get; private set; }

        /// <param name="slope">How much the water rises per metre along x and z.</param>
        public void Tick(Vector2 slope, float seconds)
        {
            _velocity -= slope * GravityMetresPerSecondSquared * seconds;
            _velocity *= MathF.Exp(-DragPerSecond * seconds);
            Vector2 next = Place + (_velocity * seconds);
            Place = new Vector2(
                Math.Clamp(next.X, _water.MinX + BankMetres, _water.MaxX - BankMetres),
                Math.Clamp(next.Y, _water.MinZ + BankMetres, _water.MaxZ - BankMetres));
        }
    }
}
