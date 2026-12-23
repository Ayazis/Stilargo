using System;
using System.Collections.Generic;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// Builds the street life the Core planner placed: lamps, street trees, crates, barrels, planters and handcarts,
    /// each pushed against the wall or kerb beside its pavement cell. All of it is decoration, so it never blocks
    /// a unit or a click.
    /// </summary>
    internal sealed class StreetPropBuilder
    {
        private const float Half = 0.5f;
        private const float WallGapMetres = 0.6f;
        private const float QuarterTurnDegrees = 90f;

        private readonly PropModels _models;
        private readonly TreePlanter _trees;
        private readonly Dictionary<StreetPropKind, PropKind> _kinds;

        public StreetPropBuilder(PropModels models, TreePlanter trees)
        {
            _models = models ?? throw new ArgumentNullException(nameof(models));
            _trees = trees ?? throw new ArgumentNullException(nameof(trees));
            _kinds = new Dictionary<StreetPropKind, PropKind>
            {
                { StreetPropKind.Lamp, PropKind.StreetLamp },
                { StreetPropKind.Crates, PropKind.CrateStack },
                { StreetPropKind.Barrels, PropKind.BarrelGroup },
                { StreetPropKind.Planter, PropKind.StreetPlanter },
                { StreetPropKind.Cart, PropKind.Handcart },
            };
        }

        public void Build(StreetProp prop, float cellSize, PropFactory props)
        {
            var towards = new Vector3(prop.Towards.X, 0f, prop.Towards.Y);
            var centre = new Vector3((prop.Cell.X + Half) * cellSize, 0f, (prop.Cell.Y + Half) * cellSize);
            Vector3 foot = centre + (towards * ((cellSize * Half) - WallGapMetres));

            if (prop.Kind == StreetPropKind.Tree)
            {
                _trees.Plant(props, StreetTree(prop.Cell), foot);
                return;
            }

            if (!_kinds.TryGetValue(prop.Kind, out PropKind kind))
            {
                throw new InvalidOperationException($"No street prop look for {prop.Kind}.");
            }

            // Long props run along the wall, which lies across the direction towards the plot.
            Quaternion alongWall = prop.Towards.X != 0 ? Quaternion.Euler(0f, QuarterTurnDegrees, 0f) : Quaternion.identity;
            props.Model(_models[kind], foot, alongWall);
        }

        // Plane trees and umbrella pines alternate down a street.
        private static PropKind StreetTree(GridPosition cell)
        {
            return (cell.X + cell.Y) % 2 == 0 ? PropKind.PlaneTree : PropKind.UmbrellaPine;
        }
    }
}
