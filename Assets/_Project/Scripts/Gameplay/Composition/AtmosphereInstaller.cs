using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;
using Stilargo.Core.City.Growth;
using Stilargo.Core.City.Remains;
using Stilargo.Core.Fog;
using Stilargo.Core.Rendering;
using Stilargo.Gameplay.City;
using Stilargo.Gameplay.City.Remains;
using Stilargo.Gameplay.Interiors;
using Stilargo.Gameplay.Rendering;
using Stilargo.Gameplay.Water;
using Stilargo.Gameplay.World;
using UnityEngine;

namespace Stilargo.Gameplay.Composition
{
    /// <summary>
    /// Dresses the built town for the look: the match's lighting preset, bounce-light probes, street and facade
    /// decals, roof moss, clutter, the player's graphics choices, chimney smoke, swaying plants, the hills beyond the map and impact dust for combat. Runs
    /// right after the world installer and before combat, which hands its units the impact dust.
    /// </summary>
    public sealed class AtmosphereInstaller : Installer
    {
        private const float EntryRadiusMetres = 4f;

        // The boat is 4.2 m long and may lie askew.
        private const float LandingHalfWidthMetres = 3f;
        private const float LandingDepthMetres = 4f;
        private const float RoofSampleMetres = 0.1f;

        // Weeds may drown in the grass; a wreck or a bench may not.
        private const float LeastShownRadiusMetres = 0.5f;

        [SerializeField] private WorldInstaller _world;
        [SerializeField] private Camera _camera;
        [SerializeField] private Light _sun;
        [SerializeField] private Light _bounceFill;
        [SerializeField] private AtmosphereAssets _assets;

        /// <summary>Dust thrown up where shots land; null until <see cref="Install"/> has run.</summary>
        public ImpactDust ImpactDust { get; private set; }

        /// <summary>The canal and the ponds, which things can fall into; null until <see cref="Install"/> has run.</summary>
        public OpenWater Water { get; private set; }

        public override void Install(GameContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            RequireReferences();
            GameConfig config = context.Config;
            InstallLighting(config.Lighting, context.Lighting);
            SurfaceWearView.Apply(config.SurfaceWear);
            InstallStreetDetail(config.StreetDetail);
            InstallAir(config.Mist, config.CloudShadows);
            InstallWoodland(config.Woodland);
            Transform remainsHolder = new GameObject("Remains").transform;
            IReadOnlyList<RemainsSpot> remains = InstallRemains(remainsHolder, config.Remains, config.PhotoTour.IsRemainsYardShown);
            Water = new WaterSetup((_world.City, _world.ShownFog), _camera, _assets).Build(context, remainsHolder.GetComponentsInChildren<MeshRenderer>());
            var overgrowth = new Overgrowth(_world, _camera, context.Graphics);
            overgrowth.PlantClimbers(config.Climbers);
            overgrowth.PlantMeadow(config.Meadow, remains.Where(spot => spot.Group.IsBlocking || spot.Group.RadiusMetres >= LeastShownRadiusMetres).Select(spot => spot.Pose));
            InstallAirLife(config.AirLife);
            InstallBuildingWear(config.BuildingWear);
            InstallWind(config.Wind);
            InstallSkyline(config.Skyline);
            InstallGraphics(context.Graphics);
            ImpactDust = new GameObject("Impact Dust").AddComponent<ImpactDust>();
            ImpactDust.Construct(_assets.Dust);
        }

        private void RequireReferences()
        {
            if (_world == null || _camera == null || _sun == null || _bounceFill == null)
            {
                throw new InvalidOperationException($"{nameof(AtmosphereInstaller)} needs the world, camera, sun and bounce fill. Run Stilargo → Recreate Main Scene.");
            }

            if (_assets == null || !_assets.IsComplete)
            {
                throw new InvalidOperationException($"{nameof(AtmosphereInstaller)} needs complete atmosphere assets. Run Stilargo → Build Atmosphere Assets, then Recreate Main Scene.");
            }
        }

        private void InstallLighting(MatchLightingSettings settings, LightingOptions lighting)
        {
            if (lighting == null)
            {
                throw new InvalidOperationException($"{nameof(AtmosphereInstaller)} needs the match's lighting; the bootstrapper sets it on the game context.");
            }

            Debug.Log($"Match lighting: {lighting.PresetName}.");
            gameObject.AddComponent<MatchLighting>().Construct(lighting, settings.IsScreenSpaceGlobalIlluminationEnabled, new SceneLights(_sun, _bounceFill, _assets));
            new GameObject("Town Lamps").AddComponent<TownLamps>().Construct(lighting, LampPlaces.In(_world.City));
            if (settings.AreBlockReflectionProbesEnabled)
            {
                var probes = new GameObject("Block Reflection Probes").AddComponent<BlockReflectionProbes>();
                probes.Construct(_world.CityLayout, settings.ProbeHeightMetres, settings.ProbeBlendDistanceMetres);
            }
        }

        private void InstallGraphics(GraphicsOptions graphics)
        {
            if (graphics == null)
            {
                throw new InvalidOperationException($"{nameof(AtmosphereInstaller)} needs the player's graphics choices; the bootstrapper sets them on the game context.");
            }

            gameObject.AddComponent<GraphicsView>().Construct(graphics, _camera, _sun);
        }

        private void InstallStreetDetail(StreetDetailSettings settings)
        {
            var planner = new StreetDetailPlanner(settings);
            StreetDetailPlan plan = planner.Plan(_world.CityLayout, _world.Seed);
            AddShowcaseWallFoot(planner, plan);
            Debug.Log($"Street detail: {plan.WallGrime.Count + plan.GroundDecals.Count} decals planned.");
            Transform holder = new GameObject("Street Detail").transform;
            new StreetDecals(_assets, new DecalPlacer(holder)).Place(plan);
            StreetClutter.Place(plan, settings.ClutterKinds, _world.City.Props, holder);
            new ChimneySmoke(_assets.Smoke, holder).Place(plan, _world.Roofs, _world.City.Chimneys);
        }

        private void InstallAirLife(AirLifeSettings life)
        {
            if (!life.IsEnabled)
            {
                return;
            }

            GrowthCatalogue looks = GrowthCatalogue.Load();
            new GameObject("Falling Leaves").AddComponent<FallingLeaves>().Construct(_camera, life, looks.FallingLeaf);
            new GameObject("Lamp Moths").AddComponent<LampMoths>().Construct(_camera, LampPlaces.In(_world.City), (life.MothsPerLamp, looks.Moth));
            new GameObject("Birds").AddComponent<BirdFlock>().Construct(_camera, life, looks.Feathers);
        }

        private void InstallAir(MistSettings mist, CloudShadowSettings clouds)
        {
            if (clouds.IsEnabled)
            {
                gameObject.AddComponent<CloudShadows>().Construct(_sun, clouds);
            }

            if (!mist.IsEnabled)
            {
                return;
            }

            var volumes = new MistVolumes(mist, new GameObject("Mist").transform);
            volumes.LayOverCanal(_world.City.CanalArea, _world.City.CanalWaterLevelMetres);
            foreach (StartHouse house in _world.Houses.All)
            {
                var size = new Vector3(house.Settings.WidthMetres, house.Frame.LevelHeight(house.Settings.Storeys), house.Settings.DepthMetres);
                volumes.LayInRoom(house.Frame.Centre + (Vector3.up * (size.y * 0.5f)), size);
            }
        }

        // After the NavMesh bake, like everything that grows: units walk under crowns and past trunks.
        private void InstallWoodland(WoodlandSettings settings)
        {
            List<GroundPose> lamps = _world.City.StreetLamps().Select(lamp => new GroundPose(lamp.position.x, lamp.position.z, 0f)).ToList();
            var site = new WoodlandSite(GroundOfTown(), lamps, _world.City.StandingTrees());
            IReadOnlyList<TreeSpot> trees = new WoodlandPlanner(settings).Plan(site, _world.Seed);
            _world.City.PlantWoodland(trees);
            string perKind = string.Join(", ", trees.GroupBy(spot => spot.Tree).Select(kind => $"{kind.Key} {kind.Count()}"));
            Debug.Log($"Woodland: {trees.Count} trees beside {site.StandingTrees.Count} planted ones ({perKind}).");
        }

        private RemainsSite GroundOfTown()
        {
            return new RemainsSite(_world.CityLayout, KeptClear()).WithCanal(_world.City.CanalArea).WithWalls(_world.City.WallsByPlot());
        }

        private IReadOnlyList<RemainsSpot> InstallRemains(Transform holder, RemainsSettings settings, bool isYardShown)
        {
            RemainsCatalogue catalogue = RemainsCatalogue.Load();
            var spawner = new RemainsSpawner(catalogue, holder, _world.City.CanalWaterLevelMetres);
            RemainsSite site = GroundOfTown().WithRoofs(RoofHeightAt, ChimneyTops());
            IReadOnlyList<RemainsSpot> spots = new RemainsPlanner(settings).Plan(site, _world.Seed);
            spawner.Place(spots);
            string perGroup = string.Join(", ", spots.GroupBy(spot => spot.Group.Name).Select(group => $"{group.Key} {group.Count()}"));
            Debug.Log($"Remains: {spots.Count} pieces from {catalogue.Models.Count} models ({perGroup}).");
            if (isYardShown)
            {
                new RemainsYard(catalogue, spawner).LayOut(holder);
                LogSpots(spots);
            }

            return spots;
        }

        // For aiming a photo tour at a piece.
        private static void LogSpots(IEnumerable<RemainsSpot> spots)
        {
            IEnumerable<string> lines = spots.Select(spot => FormattableString.Invariant(
                $"Remains spot {spot.Group.Name} {spot.Model} {spot.Pose.X:F1} {spot.Pose.Z:F1} {spot.Pose.HeightMetres:F1} {spot.Pose.YawDegrees:F0}"));
            Debug.Log(string.Join("\n", lines));
        }

        private float RoofHeightAt(float x, float z)
        {
            return _world.City.WholeRoofs.HighestUnder(new WorldPoint(x, z), RoofSampleMetres, float.NaN);
        }

        private List<GroundPose> ChimneyTops()
        {
            CityLayout layout = _world.CityLayout;
            var tops = new List<GroundPose>();
            foreach (Plot plot in layout.Plots.Where(plot => plot.HasBuilding))
            {
                float centreX = (plot.Area.Min.X + (plot.Area.Width * 0.5f)) * layout.CellSize;
                float centreZ = (plot.Area.Min.Y + (plot.Area.Height * 0.5f)) * layout.CellSize;
                if (_world.City.Chimneys.TryTopAt(centreX, centreZ, out System.Numerics.Vector3 top))
                {
                    tops.Add(new GroundPose(top.X, top.Z, 0f).RaisedTo(top.Y));
                }
            }

            return tops;
        }

        // Where soldiers come in, the houses they walk into and the water the boat crosses, with its landings.
        private List<GroundRect> KeptClear()
        {
            var areas = new List<GroundRect> { Around(_world.PlayerEntry), Around(_world.RivalEntry) };
            foreach (StartHouse house in _world.Houses.All)
            {
                Vector3 origin = house.Frame.Origin;
                Vector3 farCorner = origin + ((house.Frame.Centre - origin) * 2f);
                areas.Add(new GroundRect(origin.x, origin.z, farCorner.x, farCorner.z));
            }

            if (_world.City.Ferry != null)
            {
                float boat = _world.City.Ferry.transform.position.x;
                GroundRect canal = _world.City.CanalArea;
                areas.Add(new GroundRect(
                    boat - LandingHalfWidthMetres, canal.MinZ - LandingDepthMetres, boat + LandingHalfWidthMetres, canal.MaxZ + LandingDepthMetres));
            }

            return areas;
        }

        private static GroundRect Around(Vector3 point)
        {
            return new GroundRect(point.x - EntryRadiusMetres, point.z - EntryRadiusMetres, point.x + EntryRadiusMetres, point.z + EntryRadiusMetres);
        }

        // So far only the showcase house (the assets plan's test house) gets dirt along the foot of its walls.
        private void AddShowcaseWallFoot(StreetDetailPlanner planner, StreetDetailPlan plan)
        {
            GameObject showcase = _world.City.ShowcaseBuilding;
            if (showcase != null && showcase.TryGetComponent(out BuildingFootprint footprint))
            {
                planner.AddWallFoot(plan, footprint.InWorld());
            }
        }

        private void InstallBuildingWear(BuildingWearSettings settings)
        {
            BuildingWearPlan plan = new BuildingWearPlanner(settings).Plan(_world.CityLayout, _world.Seed);
            var decals = new DecalPlacer(new GameObject("Building Wear").transform);
            int placed = new BuildingWearDecals(_assets, decals, _world.City.WholeRoofs).Place(plan);
            Debug.Log($"Building wear: {placed} of {plan.RoofMoss.Count} roof moss decals found a roof.");
        }

        private void InstallWind(WindSettings settings)
        {
            LeafFlutter.Apply(settings);
            gameObject.AddComponent<WindSwayView>().Construct(settings, _camera, _world.City.SwayingPlants());
        }

        private void InstallSkyline(SkylineSettings settings)
        {
            if (!settings.IsEnabled)
            {
                return;
            }

            CityLayout layout = _world.CityLayout;
            var map = new Rect(0f, 0f, layout.Width * layout.CellSize, layout.Height * layout.CellSize);
            DistantHills.Create(transform, map, settings, _assets.Hills, _world.Seed);
        }
    }
}
