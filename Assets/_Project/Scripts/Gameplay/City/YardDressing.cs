using System;
using System.Collections.Generic;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// A farmyard or workshop yard: old paving with the props from <c>OpenGround.json</c>. All decoration, so units can
    /// still cross it. The same plot always looks the same.
    /// </summary>
    internal sealed class YardDressing : IPlotDressing
    {
        private const float SpotSpacingMetres = 4f;
        private const float SquareMetresPerItem = 30f;

        private readonly ScatteredProps _scatter;

        public YardDressing(PropModels models, IReadOnlyList<PropKind> kinds)
        {
            _scatter = new ScatteredProps(models, kinds, SpotSpacingMetres, SquareMetresPerItem);
        }

        public void Dress(PlotFrame frame, PropFactory props)
        {
            _scatter.Strew(frame, props);
        }
    }
}
