using System;
using System.Collections.Generic;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// Open grassland in the countryside, and fields nobody farms any more: a lawn units walk over, with the props from
    /// <c>OpenGround.json</c>.
    /// </summary>
    internal sealed class MeadowDressing : IPlotDressing
    {
        private const float SpotSpacingMetres = 5f;
        private const float SquareMetresPerItem = 45f;

        private readonly ScatteredProps _scatter;

        public MeadowDressing(PropModels models, IReadOnlyList<PropKind> kinds)
        {
            _scatter = new ScatteredProps(models, kinds, SpotSpacingMetres, SquareMetresPerItem);
        }

        public void Dress(PlotFrame frame, PropFactory props)
        {
            _scatter.Strew(frame, props);
        }
    }
}
