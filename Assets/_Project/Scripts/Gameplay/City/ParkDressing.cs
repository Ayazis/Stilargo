using System;
using System.Linq;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// A public park: a lawn under plane trees and umbrella pines, benches, wildflowers and, in a
    /// big enough park, a gazebo or a monument in the middle. Units can cut across it. The same plot always gets the
    /// same park.
    /// </summary>
    internal sealed class ParkDressing : IPlotDressing
    {
        private const float TreeMarginMetres = 2f;
        private const int PineEvery = 3;
        private const float CentrepieceMinAreaSquareMetres = 300f;
        private const float CentrepieceClearanceMetres = 5f;
        private const int Benches = 2;
        private const float HalfTurnDegrees = 180f;
        private const float BenchOffsetMetres = 3f;
        private const float SquareMetresPerFlowerClump = 40f;
        private static readonly Vector3 GazeboFootprint = new Vector3(4.8f, 1f, 4.8f);
        private static readonly Vector3 MonumentFootprint = new Vector3(2.6f, 1f, 2.6f);

        // Wildflower clumps are scattered on their own grid, independent of how far apart the trees stand.
        private const float FlowerSpacingMetres = 3.5f;

        private readonly PropModels _models;
        private readonly TreePlanter _trees;
        private readonly float _treeSpacingMetres;

        public ParkDressing(PropModels models, TreePlanter trees, VegetationSettings vegetation)
        {
            _models = models ?? throw new ArgumentNullException(nameof(models));
            _trees = trees ?? throw new ArgumentNullException(nameof(trees));
            _treeSpacingMetres = (vegetation ?? throw new ArgumentNullException(nameof(vegetation))).ParkTreeSpacingMetres;
        }

        public void Dress(PlotFrame frame, PropFactory props)
        {
            System.Random random = PlotRandom.For(frame.Plot);
            bool hasCentrepiece = frame.Width * frame.Depth >= CentrepieceMinAreaSquareMetres;
            if (hasCentrepiece)
            {
                AddCentrepiece(props, frame.GroundCentre, random);
            }

            AddTrees(props, frame, random, hasCentrepiece);
            AddBenches(props, frame.GroundCentre, hasCentrepiece);
            int clumps = (int)(frame.Width * frame.Depth / SquareMetresPerFlowerClump);
            foreach (Vector3 spot in PropScatter.Spots(frame, FlowerSpacingMetres, 1f, random).Take(clumps))
            {
                props.Model(_models[PropKind.WildflowerClump], spot, PropScatter.AnyHeading(random));
            }
        }

        private void AddCentrepiece(PropFactory props, Vector3 centre, System.Random random)
        {
            bool gazebo = random.Next(2) == 0;
            props.Model(_models[gazebo ? PropKind.Gazebo : PropKind.Monument], centre, PropScatter.SquareHeading(random));
            props.Obstacle(centre, gazebo ? GazeboFootprint : MonumentFootprint);
        }

        private void AddTrees(PropFactory props, PlotFrame frame, System.Random random, bool hasCentrepiece)
        {
            int index = 0;
            foreach (Vector3 spot in PropScatter.Spots(frame, _treeSpacingMetres, TreeMarginMetres, random))
            {
                if (hasCentrepiece && Vector3.Distance(spot, frame.GroundCentre) < CentrepieceClearanceMetres)
                {
                    continue;
                }

                PropKind tree = index % PineEvery == PineEvery - 1 ? PropKind.UmbrellaPine : PropKind.PlaneTree;
                _trees.Plant(props, tree, spot);
                index++;
            }
        }

        // Benches either side of the middle, facing it.
        private void AddBenches(PropFactory props, Vector3 centre, bool hasCentrepiece)
        {
            float offset = hasCentrepiece ? CentrepieceClearanceMetres - 1f : BenchOffsetMetres;
            for (int index = 0; index < Benches; index++)
            {
                // A bench's front faces +Z unrotated, so the one south of the middle needs no turn.
                float side = index == 0 ? -1f : 1f;
                Quaternion facingCentre = Quaternion.Euler(0f, index == 0 ? 0f : HalfTurnDegrees, 0f);
                props.Model(_models[PropKind.ParkBench], centre + new Vector3(0f, 0f, side * offset), facingCentre);
            }
        }
    }
}
