using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;
using Stilargo.Core.City.Growth;
using Stilargo.Core.City.Remains;
using Stilargo.Core.Fog;
using Stilargo.Core.Rendering;
using Stilargo.Gameplay.Rendering;
using Stilargo.Gameplay.World;
using UnityEngine;

namespace Stilargo.Gameplay.Composition
{
    /// <summary>Grows climbers up the town's houses and wild grass over its green ground, all drawn in batches.</summary>
    internal sealed class Overgrowth
    {
        private const string FootPlant = "ClimberFoot";
        private const string RoofPlant = "ClimberRoofCurl";
        private const string MeadowPrefix = "Meadow";

        // The roof curl is modelled on a slope this steep.
        private const float ModelledRoofPitchDegrees = 30f;
        private const float RoofSearchMetres = 1.4f;
        private const float RoofStepMetres = 0.1f;
        private const float RoofSlopeSampleMetres = 1f;
        private const float RoofSampleMetres = 0.05f;

        // A climber that ends this close to the eaves has grown on over the roof.
        private const float ReachesRoofWithinMetres = 1.3f;

        // Climbers are few and large, grass is many and small; no ripple lets it show in the canal.
        private static readonly PlantDetail ClimberDetail = new PlantDetail(new[] { 38f }, 45f, 220f);
        private static readonly PlantDetail MeadowDetail = new PlantDetail(new[] { 16f, 34f }, 0f, 170f).Unmirrored();

        private static readonly int DuckweedMap = Shader.PropertyToID("_DuckweedMap");

        private readonly WorldInstaller _world;
        private readonly Camera _camera;
        private readonly GraphicsOptions _graphics;
        private readonly GrowthCatalogue _catalogue = GrowthCatalogue.Load();

        public Overgrowth(WorldInstaller world, Camera view, GraphicsOptions graphics)
        {
            _world = world != null ? world : throw new ArgumentNullException(nameof(world));
            _camera = view != null ? view : throw new ArgumentNullException(nameof(view));
            _graphics = graphics ?? throw new ArgumentNullException(nameof(graphics));
            // Read by the canal's water (Art/Shaders/WeatheredSurface.hlsl).
            Shader.SetGlobalTexture(DuckweedMap, _catalogue.Duckweed);
        }

        public void PlantClimbers(ClimberSettings settings)
        {
            IReadOnlyList<ClimberSpot> spots = new ClimberPlanner(settings).Plan(_world.City.OpenWalls(), _world.Seed);
            PlantBatches batches = CreateBatches("Climbers", ClimberDetail);
            foreach (IGrouping<string, ClimberSpot> plant in spots.GroupBy(spot => spot.Patch.Name))
            {
                batches.Add(_catalogue.Find(plant.Key), plant.Select(spot => PlaceOf(spot.Foot, new Vector3(1f, spot.HeightScale, 1f))));
            }

            ClimberSpot[] rooted = spots.Where(spot => spot.IsRooted).ToArray();
            batches.Add(_catalogue.Find(FootPlant), rooted.Select(spot => PlaceOf(spot.Foot, Vector3.one)));
            List<Matrix4x4> roofs = rooted.Select(RoofPlaceOver).Where(place => place.HasValue).Select(place => place.Value).ToList();
            batches.Add(_catalogue.Find(RoofPlant), roofs);
            Debug.Log($"Climbers: {rooted.Length} up the walls, {spots.Count - rooted.Length} from the eaves, {roofs.Count} on over the roof.");
        }

        /// <param name="things">What lies on the ground and must keep showing.</param>
        public void PlantMeadow(MeadowSettings settings, IEnumerable<GroundPose> things)
        {
            IReadOnlyList<MeadowSpot> spots = new MeadowPlanner(settings)
                .Plan(new MeadowSite(_world.City.GroundWear, new[] { _world.City.CanalArea }, things), _world.Seed);
            PlantBatches batches = CreateBatches("Meadow", MeadowDetail);
            foreach (IGrouping<MeadowTile, MeadowSpot> tile in spots.GroupBy(spot => spot.Tile))
            {
                batches.Add(_catalogue.Find(MeadowPrefix + tile.Key), tile.Select(spot => PlaceOf(spot.Middle, new Vector3(1f, spot.HeightScale, 1f))));
            }

            string perTile = string.Join(", ", spots.GroupBy(spot => spot.Tile).Select(tile => $"{tile.Key} {tile.Count()}"));
            Debug.Log($"Meadow: {spots.Count} patches of grass ({perTile}).");
        }

        private PlantBatches CreateBatches(string holderName, PlantDetail detail)
        {
            var batches = new GameObject(holderName).AddComponent<PlantBatches>();
            batches.Construct(_camera, detail, _graphics);
            return batches;
        }

        private static Matrix4x4 PlaceOf(GroundPose foot, Vector3 scale)
        {
            return Matrix4x4.TRS(new Vector3(foot.X, foot.HeightMetres, foot.Z), Quaternion.Euler(0f, foot.YawDegrees, 0f), scale);
        }

        // Up the wall and on over the tiles: found by looking inwards from in front of the wall for the roof's edge.
        private Matrix4x4? RoofPlaceOver(ClimberSpot spot)
        {
            Quaternion facing = Quaternion.Euler(0f, spot.Foot.YawDegrees, 0f);
            Vector3 outwards = facing * Vector3.forward;
            var wall = new Vector3(spot.Foot.X, 0f, spot.Foot.Z);
            for (float ahead = RoofSearchMetres; ahead >= 0f; ahead -= RoofStepMetres)
            {
                Vector3 edge = wall + (outwards * ahead);
                float eave = RoofAt(edge);
                if (float.IsNaN(eave))
                {
                    continue;
                }

                float inwards = RoofAt(edge - (outwards * RoofSlopeSampleMetres));
                if (float.IsNaN(inwards) || eave - (spot.Patch.HeightMetres * spot.HeightScale) > ReachesRoofWithinMetres)
                {
                    return null;
                }

                float pitch = Mathf.Atan2(inwards - eave, RoofSlopeSampleMetres) * Mathf.Rad2Deg;
                Quaternion lying = facing * Quaternion.Euler(pitch - ModelledRoofPitchDegrees, 0f, 0f);
                return Matrix4x4.TRS(new Vector3(edge.x, eave, edge.z), lying, Vector3.one);
            }

            return null;
        }

        private float RoofAt(Vector3 point)
        {
            return _world.City.WholeRoofs.HighestUnder(new WorldPoint(point.x, point.z), RoofSampleMetres, float.NaN);
        }
    }
}
