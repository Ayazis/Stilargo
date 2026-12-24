using System;
using System.Collections.Generic;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// A paved square, after the church-square concept art: the props from <c>OpenGround.json</c>, a café
    /// terrace while people live here, and a compass-rose inlay in the middle of a big open square. Units cross the paving freely.
    /// </summary>
    internal sealed class PlazaDressing : IPlotDressing
    {
        private const float PavingHeightMetres = 0.04f;
        private const float InlayMinSizeMetres = 10f;
        private const float InlayClearanceMetres = 4f;
        private const float SpotSpacingMetres = 6f;
        private const float SpotMarginMetres = 1.5f;
        private const float TerraceMinAreaSquareMetres = 80f;

        private readonly PropModels _models;
        private readonly TreePlanter _trees;
        private readonly IReadOnlyList<PropKind> _furniture;

        /// <summary>Whether a big square gets a café terrace.</summary>
        public bool HasCafeTerrace { get; set; }

        public PlazaDressing(PropModels models, TreePlanter trees, IReadOnlyList<PropKind> furniture)
        {
            _furniture = furniture ?? throw new ArgumentNullException(nameof(furniture));
            _models = models ?? throw new ArgumentNullException(nameof(models));
            _trees = trees ?? throw new ArgumentNullException(nameof(trees));
        }

        public void Dress(PlotFrame frame, PropFactory props)
        {
            System.Random random = PlotRandom.For(frame.Plot);
            bool hasInlay = Mathf.Min(frame.Width, frame.Depth) >= InlayMinSizeMetres;
            if (hasInlay)
            {
                props.Model(_models[PropKind.SquareInlay], frame.GroundCentre + (Vector3.up * PavingHeightMetres), Quaternion.identity);
            }

            var spots = new Queue<Vector3>(PropScatter.Spots(frame, SpotSpacingMetres, SpotMarginMetres, random));
            if (HasCafeTerrace && frame.Width * frame.Depth >= TerraceMinAreaSquareMetres && spots.Count > 0)
            {
                props.Model(_models[PropKind.CafeTerrace], spots.Dequeue(), PropScatter.SquareHeading(random));
            }

            int index = 0;
            while (spots.Count > 0 && _furniture.Count > 0)
            {
                Vector3 spot = spots.Dequeue();
                if (hasInlay && Vector3.Distance(spot, frame.GroundCentre) < InlayClearanceMetres)
                {
                    continue;
                }

                Furnish(props, _furniture[index % _furniture.Count], spot, random);
                index++;
            }
        }

        private void Furnish(PropFactory props, PropKind kind, Vector3 spot, System.Random random)
        {
            if (kind == PropKind.PlaneTree)
            {
                _trees.Plant(props, kind, spot);
                return;
            }

            props.Model(_models[kind], spot, PropScatter.SquareHeading(random));
        }
    }
}
