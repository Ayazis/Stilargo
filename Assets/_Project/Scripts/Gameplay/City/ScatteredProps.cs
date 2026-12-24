using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>Strews props over a plot, each picked at random from a list; how thickly depends on the plot's area.</summary>
    internal sealed class ScatteredProps
    {
        private const float SpotMarginMetres = 1f;

        private readonly PropModels _models;
        private readonly IReadOnlyList<PropKind> _kinds;
        private readonly float _spacingMetres;
        private readonly float _squareMetresPerItem;

        public ScatteredProps(PropModels models, IReadOnlyList<PropKind> kinds, float spacingMetres, float squareMetresPerItem)
        {
            _models = models ?? throw new ArgumentNullException(nameof(models));
            _kinds = kinds ?? throw new ArgumentNullException(nameof(kinds));
            _spacingMetres = spacingMetres;
            _squareMetresPerItem = squareMetresPerItem;
        }

        public void Strew(PlotFrame frame, PropFactory props)
        {
            if (_kinds.Count == 0)
            {
                return;
            }

            System.Random random = PlotRandom.For(frame.Plot);
            int count = Math.Max(1, (int)(frame.Width * frame.Depth / _squareMetresPerItem));
            foreach (Vector3 spot in PropScatter.Spots(frame, _spacingMetres, SpotMarginMetres, random).Take(count))
            {
                props.Model(_models[_kinds[random.Next(_kinds.Count)]], spot, PropScatter.AnyHeading(random));
            }
        }
    }
}
