using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;
using Stilargo.Core.Fog;
using Stilargo.Core.Rendering;
using Stilargo.Core.Water;
using Stilargo.Gameplay.City;
using Stilargo.Gameplay.Rendering;
using Stilargo.Gameplay.Water;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Composition
{
    /// <summary>Turns the water surfaces the town was built with into <see cref="OpenWater"/>: canal, ponds and boats.</summary>
    internal sealed class WaterSetup
    {
        private const float Half = 0.5f;

        // A pond is too small for the canal's five metres of shallows along each bank.
        private const float ShallowsShareOfWidth = 0.25f;

        private readonly CitySpawner _city;
        private readonly Camera _viewer;
        private readonly AtmosphereAssets _assets;
        private readonly IFogView _fog;

        /// <param name="town">The town and the fog of war over it.</param>
        public WaterSetup((CitySpawner City, IFogView Fog) town, Camera viewer, AtmosphereAssets assets)
        {
            _city = town.City != null ? town.City : throw new ArgumentNullException(nameof(town));
            _fog = town.Fog ?? throw new ArgumentNullException(nameof(town));
            _viewer = viewer != null ? viewer : throw new ArgumentNullException(nameof(viewer));
            _assets = assets != null ? assets : throw new ArgumentNullException(nameof(assets));
        }

        /// <param name="inCanal">What may stand in the canal.</param>
        public OpenWater Build(GameContext context, IEnumerable<MeshRenderer> inCanal)
        {
            GameConfig config = context.Config;
            CanalMirrorSettings look = config.Water.CanalMirror;
            WaterWavesSettings waves = config.WaterWaves;
            var spray = new GameObject("Water Spray").AddComponent<WaterSpray>();
            spray.Construct(_assets.Smoke);
            var water = new GameObject("Open Water").AddComponent<OpenWater>();
            water.Construct(context.Graphics, waves, (_viewer, spray));

            WaterBody canal = BodyOf(_city.CanalWater, look, waves, look.IsOn);
            int standing = canal.StandIn(inCanal);
            List<Transform> boats = _city.Boats();
            foreach (Transform boat in boats)
            {
                canal.Launch(Afloat(boat, waves));
            }

            water.Add(canal);
            foreach (WaterSurface pond in _city.Ponds)
            {
                WaterBody body = BodyOf(pond, look, waves, false);
                body.StandIn(pond.transform.parent.GetComponentsInChildren<MeshRenderer>().Where(IsNotBed));
                water.Add(body);
            }

            if (config.PhotoTour.WaterShowcase == WaterShowcaseKind.Splashes)
            {
                water.gameObject.AddComponent<WaterShowcase>().Construct(water, _viewer, boats);
            }

            string ponds = string.Join(", ", _city.Ponds.Select(pond => $"{pond.transform.position.x:0} east {pond.transform.position.z:0} north"));
            Debug.Log($"Open water: the canal ({canal.Area.MinZ:0.#} to {canal.Area.MaxZ:0.#} north) with {boats.Count} boats and {standing} things standing in it, and {_city.Ponds.Count} ponds ({ponds}).");
            return water;
        }

        // The sheet takes the place of the HDRP water surface at the same spot: always, or only for simulated waves.
        private WaterBody BodyOf(WaterSurface surface, CanalMirrorSettings look, WaterWavesSettings waves, bool isAlwaysMirrored)
        {
            Transform still = surface.transform;
            Vector3 size = still.localScale;
            var area = new Rect(still.position.x - (size.x * Half), still.position.z - (size.z * Half), size.x, size.z);
            var sheet = new GameObject($"{surface.name} Mirror").AddComponent<WaterMirror>();
            sheet.transform.position = still.position;
            float shallows = Mathf.Min(look.ShallowsMetres, area.height * ShallowsShareOfWidth);
            sheet.Construct(look, _viewer, _assets.CanalMirror, (area, shallows));
            if (isAlwaysMirrored)
            {
                surface.gameObject.SetActive(false);
            }

            return new WaterBody(new GroundRect(area.xMin, area.yMin, area.xMax, area.yMax), (sheet, isAlwaysMirrored ? null : surface.gameObject), waves, _fog);
        }

        private static FloatingBody Afloat(Transform boat, WaterWavesSettings waves)
        {
            var body = boat.gameObject.AddComponent<FloatingBody>();
            body.Construct(OutlineOf(boat), waves.Boats);
            return body;
        }

        // The model's size in its own space, whichever way it is moored.
        private static Bounds OutlineOf(Transform model)
        {
            Bounds outline = default;
            bool isFirst = true;
            foreach (MeshFilter part in model.GetComponentsInChildren<MeshFilter>())
            {
                Matrix4x4 toModel = model.worldToLocalMatrix * part.transform.localToWorldMatrix;
                Bounds mesh = part.sharedMesh.bounds;
                var bounds = GeometryUtility.CalculateBounds(new[] { mesh.min, mesh.max }, toModel);
                if (isFirst)
                {
                    outline = bounds;
                    isFirst = false;
                    continue;
                }

                outline.Encapsulate(bounds);
            }

            return isFirst ? throw new InvalidOperationException($"'{model.name}' has no mesh to float on.") : outline;
        }

        // Only the bed has a collider; it lies so close under the surface that it would fill the whole pond.
        private static bool IsNotBed(MeshRenderer renderer)
        {
            return renderer.GetComponent<Collider>() == null;
        }
    }
}
