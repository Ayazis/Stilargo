using System.Numerics;

namespace Stilargo.Core.Sound
{
    /// <summary>One heard sound shown on the map until it fades.</summary>
    public sealed class NoisePulse
    {
        private readonly float _lifetimeSeconds;
        private float _ageSeconds;

        internal NoisePulse(HeardNoise noise, float lifetimeSeconds)
        {
            _lifetimeSeconds = lifetimeSeconds;
            Position = noise.Position;
            ErrorRadiusMetres = noise.ErrorRadiusMetres;
        }

        public Vector3 Position { get; private set; }

        public float ErrorRadiusMetres { get; private set; }

        /// <summary>1 when just heard, falling to 0 when the pulse expires.</summary>
        public float RemainingFraction => 1f - (_ageSeconds / _lifetimeSeconds);

        internal bool IsExpired => _ageSeconds >= _lifetimeSeconds;

        internal void Refresh(HeardNoise noise)
        {
            Position = noise.Position;
            if (noise.ErrorRadiusMetres < ErrorRadiusMetres)
            {
                ErrorRadiusMetres = noise.ErrorRadiusMetres;
            }

            _ageSeconds = 0f;
        }

        internal void Age(float deltaSeconds)
        {
            _ageSeconds = System.MathF.Min(_lifetimeSeconds, _ageSeconds + deltaSeconds);
        }
    }
}
