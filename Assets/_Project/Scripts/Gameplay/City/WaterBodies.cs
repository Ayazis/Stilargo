using System;
using System.Collections.Generic;
using Stilargo.Core.Rendering;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// Builds open water: an HDRP water surface over a dark bed that shows through it. Each surface is a flat quad
    /// sized exactly to its basin, so no water shows past the quay walls or the pond kerb. The canal is a slow river
    /// (broad waves plus ripples drifting along it), the pond still water with ripples only; the look comes from
    /// <c>Water.json</c>. Caustics, foam, underwater and script interactions stay off: the RTS camera never sees
    /// them, and each costs GPU time or a CPU readback. This is the basic water; from the graphics setting High on,
    /// <see cref="Stilargo.Gameplay.Water.OpenWater"/> puts simulated water in its place.
    /// </summary>
    internal sealed class WaterBodies
    {
        private const string CanalWaterName = "Canal Water";
        private const string PondWaterName = "Pond Water";
        private const int NotWalkableArea = 1;

        // HDRP's wave orientation 0 points along +X, the way the canal runs.
        private const float AlongCanalDegrees = 0f;

        // A quad surface takes its size from the X and Z scale; the Y scale is not used.
        private const float QuadHeightScale = 1f;

        private readonly WaterSettings _settings;
        private readonly Material _bedMaterial;
        private readonly List<WaterSurface> _ponds = new List<WaterSurface>();

        public WaterBodies(WaterSettings settings, Material bedMaterial)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            if (bedMaterial == null)
            {
                throw new ArgumentNullException(nameof(bedMaterial));
            }

            _bedMaterial = bedMaterial;
        }

        /// <summary>Every pond laid so far.</summary>
        public IReadOnlyList<WaterSurface> Ponds => _ponds;

        /// <summary>The dark floor of a basin, seen through the water above it. Units walk round it.</summary>
        public GameObject Bed(PropFactory props, Vector3 centre, Vector3 size)
        {
            GameObject bed = props.Box(centre, size, _bedMaterial);
            var modifier = bed.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = NotWalkableArea;
            return bed;
        }

        /// <summary>The canal's water over <paramref name="area"/> (x and z in metres) at <paramref name="levelMetres"/>.</summary>
        public WaterSurface Canal(Transform parent, Rect area, float levelMetres)
        {
            WaterSurface surface = Surface(CanalWaterName, parent);
            Fit(surface, area, levelMetres);
            surface.surfaceType = WaterSurfaceType.River;
            surface.repetitionSize = _settings.CanalAgitationRepetitionSizeMetres;
            surface.largeWindSpeed = _settings.CanalAgitationWindSpeedKilometresPerHour;
            surface.largeOrientationValue = AlongCanalDegrees;
            surface.largeCurrentSpeedValue = _settings.CanalCurrentSpeedKilometresPerHour;
            surface.ripplesWindSpeed = _settings.CanalRippleWindSpeedKilometresPerHour;
            return surface;
        }

        /// <summary>A pond's still water over <paramref name="area"/> (x and z in metres) at <paramref name="levelMetres"/>.</summary>
        public WaterSurface Pond(Transform parent, Rect area, float levelMetres)
        {
            WaterSurface surface = Surface(PondWaterName, parent);
            Fit(surface, area, levelMetres);
            surface.surfaceType = WaterSurfaceType.Pool;
            surface.ripplesWindSpeed = _settings.PondRippleWindSpeedKilometresPerHour;
            _ponds.Add(surface);
            return surface;
        }

        private WaterSurface Surface(string name, Transform parent)
        {
            var water = new GameObject(name);
            water.transform.SetParent(parent, false);
            WaterSurface surface = water.AddComponent<WaterSurface>();
            surface.geometryType = WaterGeometryType.Quad;
            ApplyLook(surface);
            ApplyRippleFade(surface);
            TurnOffUnseenFeatures(surface);
            return surface;
        }

        private static void Fit(WaterSurface surface, Rect area, float levelMetres)
        {
            surface.transform.position = new Vector3(area.center.x, levelMetres, area.center.y);
            surface.transform.localScale = new Vector3(area.width, QuadHeightScale, area.height);
        }

        private void ApplyLook(WaterSurface surface)
        {
            surface.scatteringColor = ToColor(_settings.ScatteringColor);
            surface.refractionColor = ToColor(_settings.RefractionColor);
            surface.absorptionDistance = _settings.AbsorptionDistanceMetres;
            surface.maxRefractionDistance = _settings.MaxRefractionDistanceMetres;
            surface.ambientScattering = _settings.AmbientScattering;
            surface.startSmoothness = _settings.Smoothness;
            surface.endSmoothness = _settings.FarSmoothness;
            surface.tessellation = _settings.IsTessellated;
            surface.maxTessellationFactor = _settings.MaxTessellationFactor;
        }

        // HDRP's automatic fade ends the ripples about 50 m from the camera, closer than the RTS camera ever gets.
        private void ApplyRippleFade(WaterSurface surface)
        {
            surface.ripples = true;
            surface.ripplesFadeMode = WaterSurface.FadeMode.Custom;
            surface.ripplesFadeStart = _settings.RippleFadeStartMetres;
            surface.ripplesFadeDistance = _settings.RippleFadeDistanceMetres;
        }

        private static void TurnOffUnseenFeatures(WaterSurface surface)
        {
            surface.caustics = false;
            surface.foam = false;
            surface.underWater = false;
            surface.scriptInteractions = false;
        }

        private static Color ToColor(LinearColor color)
        {
            return new Color(color.R, color.G, color.B);
        }
    }
}
