using System;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// A public park gone wild: plane trees and ashes, benches and, in a big enough park, a gazebo or a monument in the
    /// middle and a fallen tree. Units can cut across it. The same plot always gets the same park.
    /// </summary>
    internal sealed class ParkDressing : IPlotDressing
    {
        private const float TreeMarginMetres = 2f;
        private const int AshEvery = 3;
        private const float CentrepieceMinAreaSquareMetres = 300f;
        private const float CentrepieceClearanceMetres = 5f;
        private const int Benches = 2;
        private const float HalfTurnDegrees = 180f;
        private const float BenchOffsetMetres = 3f;
        private const float FallenTreeOffsetShare = 0.27f;
        private const float FallenTreeHeadingDegrees = 35f;
        private static readonly Vector3 FallenTreeFootprint = new Vector3(8f, 1f, 1.4f);
        private static readonly Vector3 GazeboFootprint = new Vector3(4.8f, 1f, 4.8f);
        private static readonly Vector3 MonumentFootprint = new Vector3(2.6f, 1f, 2.6f);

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
            if (hasCentrepiece)
            {
                AddFallenPlane(props, frame);
            }

            AddBenches(props, frame.GroundCentre, hasCentrepiece);
        }

        private void AddCentrepiece(PropFactory props, Vector3 centre, System.Random random)
        {
            bool gazebo = random.Next(2) == 0;
            props.Model(_models[gazebo ? PropKind.Gazebo : PropKind.Monument], centre, PropScatter.SquareHeading(random));
            props.Obstacle(centre, gazebo ? GazeboFootprint : MonumentFootprint);
        }

        // The biggest tree of every large park came down years ago; units walk round its trunk.
        private void AddFallenPlane(PropFactory props, PlotFrame frame)
        {
            Vector3 foot = frame.GroundCentre + new Vector3(-frame.Width * FallenTreeOffsetShare, 0f, -frame.Depth * FallenTreeOffsetShare);
            Quaternion heading = Quaternion.Euler(0f, FallenTreeHeadingDegrees, 0f);
            props.Model(_models[PropKind.PlaneFallen], foot, heading);
            props.Obstacle(foot, FallenTreeFootprint).transform.rotation = heading;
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

                PropKind tree = index % AshEvery == AshEvery - 1 ? PropKind.AshTreeA : PropKind.PlaneTree;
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
