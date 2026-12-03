using System;
using Stilargo.Core.Fog;

namespace Stilargo.Gameplay.Garrison
{
    /// <summary>Extra fog reveal for a unit standing on a roof: its own sight plus the roof's bonus, from where it stands.</summary>
    public sealed class RooftopVision : IVisionSource
    {
        private readonly IVisionSource _ownSight;
        private readonly Func<float> _bonusMetres;

        /// <param name="bonusMetres">The roof's sight bonus, read every time the fog asks, since it can change.</param>
        public RooftopVision(IVisionSource ownSight, Func<float> bonusMetres)
        {
            _ownSight = ownSight ?? throw new ArgumentNullException(nameof(ownSight));
            _bonusMetres = bonusMetres ?? throw new ArgumentNullException(nameof(bonusMetres));
        }

        public WorldPoint Position => _ownSight.Position;

        public float VisionRadius => _ownSight.VisionRadius + _bonusMetres();

        public float EyeHeightMetres => _ownSight.EyeHeightMetres;
    }
}
