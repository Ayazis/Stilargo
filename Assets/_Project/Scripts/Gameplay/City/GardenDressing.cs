using System;
using System.Collections.Generic;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// A private garden between villas or in a house block's courtyard: lawn inside a low stone wall, fruit trees
    /// and the props from <c>OpenGround.json</c>. The same plot always gets the same garden.
    /// </summary>
    internal sealed class GardenDressing : IPlotDressing
    {
        private const float WallSegmentMetres = 2f;
        private const float SpotSpacingMetres = 3.5f;
        private const float SpotMarginMetres = 1.5f;

        private static readonly PropKind[] FruitTrees = { PropKind.FruitTreeA, PropKind.FruitTreeB, PropKind.FruitTreeC };

        private readonly PropModels _models;
        private readonly IReadOnlyList<PropKind> _furnishing;
        private readonly float _squareMetresPerTree;

        public GardenDressing(PropModels models, IReadOnlyList<PropKind> furnishing, VegetationSettings vegetation)
        {
            _furnishing = furnishing ?? throw new ArgumentNullException(nameof(furnishing));
            _models = models ?? throw new ArgumentNullException(nameof(models));
            _squareMetresPerTree = (vegetation ?? throw new ArgumentNullException(nameof(vegetation))).GardenSquareMetresPerTree;
        }

        public void Dress(PlotFrame frame, PropFactory props)
        {
            System.Random random = PlotRandom.For(frame.Plot);
            PlotEdges.Line(props, frame, _models[PropKind.GardenWall], WallSegmentMetres);

            var spots = new Queue<Vector3>(PropScatter.Spots(frame, SpotSpacingMetres, SpotMarginMetres, random));
            foreach (PropKind kind in Contents(frame.Width * frame.Depth, random))
            {
                if (spots.Count == 0)
                {
                    return;
                }

                props.Model(_models[kind], spots.Dequeue(), PropScatter.SquareHeading(random));
            }
        }

        private IEnumerable<PropKind> Contents(float area, System.Random random)
        {
            int trees = Math.Max(1, (int)(area / _squareMetresPerTree));
            for (int index = 0; index < trees; index++)
            {
                yield return FruitTrees[random.Next(FruitTrees.Length)];
            }

            foreach (PropKind kind in _furnishing)
            {
                yield return kind;
            }
        }
    }
}
