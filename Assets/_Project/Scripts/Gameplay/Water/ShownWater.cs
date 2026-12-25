using System;
using System.Collections.Generic;
using Stilargo.Core.City;
using Stilargo.Core.Fog;
using UnityEngine;

namespace Stilargo.Gameplay.Water
{
    /// <summary>
    /// Which stretches of a water the fog of war shows. Under unexplored fog the water is black, so its reflections and
    /// waves needn't be worked out there.
    /// </summary>
    internal sealed class ShownWater
    {
        private const float StretchMetres = 8f;
        private const float SampleMetres = 4f;
        private const float WaveRoomMetres = 1f;
        private const int NeverLooked = -1;

        private readonly IFogView _fog;
        private readonly List<(GroundRect Area, Bounds Bounds)> _stretches = new List<(GroundRect, Bounds)>();
        private readonly bool[] _isShown;
        private readonly Plane[] _viewEdges = new Plane[6];
        private int _lookedAtVersion = NeverLooked;

        public ShownWater(IFogView fog, GroundRect area, float levelMetres)
        {
            _fog = fog ?? throw new ArgumentNullException(nameof(fog));
            for (float west = area.MinX; west < area.MaxX; west += StretchMetres)
            {
                var stretch = new GroundRect(west, area.MinZ, Mathf.Min(area.MaxX, west + StretchMetres), area.MaxZ);
                var bounds = new Bounds(new Vector3(stretch.CentreX, levelMetres, stretch.CentreZ), new Vector3(stretch.Width, WaveRoomMetres, stretch.Depth));
                _stretches.Add((stretch, bounds));
            }

            _isShown = new bool[_stretches.Count];
        }

        public bool IsInView(Camera viewer)
        {
            LookAtTheFog();
            GeometryUtility.CalculateFrustumPlanes(viewer, _viewEdges);
            for (int index = 0; index < _isShown.Length; index++)
            {
                if (_isShown[index] && GeometryUtility.TestPlanesAABB(_viewEdges, _stretches[index].Bounds))
                {
                    return true;
                }
            }

            return false;
        }

        private void LookAtTheFog()
        {
            if (_lookedAtVersion == _fog.Version)
            {
                return;
            }

            _lookedAtVersion = _fog.Version;
            for (int index = 0; index < _isShown.Length; index++)
            {
                _isShown[index] = IsAnyShownOf(_stretches[index].Area);
            }
        }

        private bool IsAnyShownOf(GroundRect stretch)
        {
            for (float z = stretch.MinZ; z < stretch.MaxZ + SampleMetres; z += SampleMetres)
            {
                for (float x = stretch.MinX; x < stretch.MaxX + SampleMetres; x += SampleMetres)
                {
                    if (_fog.IsExploredAround(new WorldPoint(Mathf.Min(x, stretch.MaxX), Mathf.Min(z, stretch.MaxZ))))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
