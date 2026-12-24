using System;
using Stilargo.Core.City;
using Stilargo.Gameplay.Interiors;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>A walkable house to build and the spot it got: in the middle of the city cells it takes up.</summary>
    internal sealed class WalkableHouseSite
    {
        private const float Half = 0.5f;

        private readonly StartHouseSite _site;
        private readonly float _cellSize;

        public WalkableHouseSite(StartHouseBlueprint blueprint, StartHouseSite site, float cellSize)
        {
            Blueprint = blueprint ?? throw new ArgumentNullException(nameof(blueprint));
            _site = site ?? throw new ArgumentNullException(nameof(site));
            _cellSize = cellSize;
        }

        public StartHouseBlueprint Blueprint { get; }

        /// <summary>The open plot the house is built on.</summary>
        public Plot Replaced => _site.Replaced;

        public GridPosition Middle => _site.Middle;

        /// <summary>The house's south-west corner.</summary>
        public Vector3 Origin
        {
            get
            {
                float spareWidth = (_site.House.Width * _cellSize) - Blueprint.Settings.WidthMetres;
                float spareDepth = (_site.House.Height * _cellSize) - Blueprint.Settings.DepthMetres;
                return new Vector3((_site.House.Min.X * _cellSize) + (spareWidth * Half), 0f, (_site.House.Min.Y * _cellSize) + (spareDepth * Half));
            }
        }

        public GroundRect Ground
        {
            get
            {
                Vector3 origin = Origin;
                return new GroundRect(origin.x, origin.z, origin.x + Blueprint.Settings.WidthMetres, origin.z + Blueprint.Settings.DepthMetres);
            }
        }

        /// <summary>Street trees keep their distance from the house, or their crowns hide it.</summary>
        public bool Allows(StreetProp prop)
        {
            return new TreeClearing(Ground, Blueprint.Look.TreeClearanceMetres).Allows(prop, _cellSize);
        }
    }
}
