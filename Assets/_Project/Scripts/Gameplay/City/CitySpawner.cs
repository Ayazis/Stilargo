using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Scenarios;
using Stilargo.Core.City;
using Stilargo.Core.City.CanalTown;
using Stilargo.Core.City.Ground;
using Stilargo.Core.City.Growth;
using Stilargo.Core.City.Remains;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Rendering;
using Stilargo.Gameplay.City.Remains;
using Stilargo.Gameplay.Interiors;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// Turns a <see cref="CityLayout"/> into buildings (the Blender-built model for each house style and landmark,
    /// over an invisible box that units garrison and the camera picks), the sunken canal with its quays and bridges,
    /// parks, plazas, gardens, yards and street life (lamps, trees, clutter), then bakes the NavMesh over it. The canal
    /// and pond are HDRP water surfaces, so the pipeline asset must support water (Stilargo → Apply Photoreal
    /// Rendering Settings) and the volume must enable Water Rendering.
    /// </summary>
    [RequireComponent(typeof(NavMeshSurface))]
    public sealed class CitySpawner : MonoBehaviour
    {
        private const float Half = 0.5f;
        private const string MapEdgeName = "Map Edge";
        private const string QuayStepsName = "Quay steps";
        private const string CloneSuffix = "(Clone)";

        // Wide enough to cover anything poking past the edge, and from below the canal bed to above every roof.
        private const float MapEdgeBandMetres = 50f;
        private const float MapEdgeBandDepthMetres = 10f;
        private const float MapEdgeBandHeightMetres = 80f;

        [SerializeField] private GameObject _groundPrefab;
        [SerializeField] private GameObject _buildingPrefab;
        [SerializeField] private float _storeyHeight = 3f;
        [SerializeField] private float _groundThickness = 0.2f;
        [SerializeField] private GameObject _showcaseHousePrefab;
        [SerializeField] private float _showcaseFacingDegrees = 180f;
        [SerializeField] private LandmarkMaterials _landmarkMaterials = new LandmarkMaterials();
        [SerializeField] private BuildingModels _buildingModels = new BuildingModels();
        [SerializeField] private RuinedHouseModels _ruinedHouseModels = new RuinedHouseModels();
        [SerializeField] private CanalModels _canalModels = new CanalModels();
        [SerializeField] private PropModels _propModels = new PropModels();
        [SerializeField] private FurnitureModels _furnitureModels = new FurnitureModels();
        [SerializeField] private DoorModels _doorModels = new DoorModels();
        [SerializeField] private StartHouseShell _startHouseShell = new StartHouseShell();
        [SerializeField] private RoomPropModels _roomProps = new RoomPropModels();
        [SerializeField] private float _entryMarkerOffsetCells = 3f;

        private NavMeshSurface _navMeshSurface;
        private Dictionary<PlotUse, IPlotDressing> _dressings;
        private PropFactory _props;
        private TreePlanter _trees;
        private CanalBuilder _canal;
        private WaterBodies _water;
        private RoofHeights _roofs;
        private IReadOnlyDictionary<Plot, GameObject> _ruins = new Dictionary<Plot, GameObject>();
        private readonly List<Renderer> _flatGround = new List<Renderer>();
        private BuildingTinter _tinter;
        private HouseIvy _ivy;
        private static readonly PropKind[] Kerbs = { PropKind.KerbWorn, PropKind.KerbSunken, PropKind.KerbBroken, PropKind.KerbBuried };
        private ShowcaseCopies _showcaseCopies = ShowcaseCopies.None;
        private HashSet<Plot> _showcaseCopyPlots = new HashSet<Plot>();

        /// <summary>Height of one storey in metres; garrison slots and the fog's skyline use the same value.</summary>
        public float StoreyHeightMetres => _storeyHeight;

        /// <summary>The building models' roofs, for turret decks; null until <see cref="Construct"/> has run.</summary>
        public RoofHeights Roofs => _roofs;

        /// <summary>The roofs without those of the ruins, for what belongs on tiles: moss, nests, climbers.</summary>
        public RoofHeights WholeRoofs { get; private set; }

        /// <summary>What is left of the ruins' roofs, down to the floors under their holes.</summary>
        public RoofHeights BrokenRoofs { get; private set; }

        /// <summary>The placed buildings' chimney pots; empty until <see cref="Construct"/> has run.</summary>
        public ChimneyIndex Chimneys { get; } = new ChimneyIndex();

        private readonly Dictionary<GridPosition, GameObject> _buildingModelsByPlot = new Dictionary<GridPosition, GameObject>();

        /// <summary>Each placed building's visible model, by its plot's minimum corner; empty until <see cref="Construct"/> has run.</summary>
        public IReadOnlyDictionary<GridPosition, GameObject> BuildingModelsByPlot => _buildingModelsByPlot;

        // Plants that lean in the wind (Wind.json).
        private static readonly PropKind[] SwayingKinds =
        {
            PropKind.PlaneTree, PropKind.UmbrellaPine, PropKind.Willow, PropKind.FruitTreeA, PropKind.FruitTreeB,
            PropKind.FruitTreeC, PropKind.Shrub, PropKind.Reeds, PropKind.WildflowerClump, PropKind.AshTreeA, PropKind.AshTreeB,
            PropKind.BirchTreeA, PropKind.BirchTreeB
        };

        // How far the crowns of the trees reach that were planted with the town; the self-sown ones follow CrownSizes.
        private static readonly Dictionary<PropKind, float> PlantedCrownRadiusMetres = new Dictionary<PropKind, float>
        {
            { PropKind.PlaneTree, CrownSizes.RadiusMetres(WildTree.Plane) },
            { PropKind.AshTreeA, CrownSizes.RadiusMetres(WildTree.AshTall) },
            { PropKind.Willow, 4f },
            { PropKind.FruitTreeA, 1.8f },
            { PropKind.FruitTreeB, 1.8f },
            { PropKind.FruitTreeC, 1.8f },
        };

        private static readonly Dictionary<WildTree, PropKind> WildTreeModels = new Dictionary<WildTree, PropKind>
        {
            { WildTree.AshTall, PropKind.AshTreeA },
            { WildTree.AshForked, PropKind.AshTreeB },
            { WildTree.Birch, PropKind.BirchTreeA },
            { WildTree.BirchGroup, PropKind.BirchTreeB },
            { WildTree.Plane, PropKind.PlaneTree },
        };

        /// <summary>The Blender-built props, for street clutter placed after the town is built.</summary>
        public PropModels Props => _propModels;

        /// <summary>Rows of growth nobody can see over; empty in a normal match.</summary>
        public IReadOnlyList<GroundRect> Thickets { get; private set; } = Array.Empty<GroundRect>();

        /// <summary>The searchable furniture and loot of the start house.</summary>
        public FurnitureModels Furniture => _furnitureModels;

        /// <summary>The door models, whose boards also go over windows.</summary>
        public DoorModels Doors => _doorModels;

        /// <summary>The kind of agent the NavMesh is baked for.</summary>
        public int WalkerType => _navMeshSurface.agentTypeID;

        public StartHouseShell StartHouseShell => _startHouseShell;

        /// <summary>The models that dress the start house's rooms.</summary>
        public RoomPropModels RoomProps => _roomProps;

        /// <summary>The spawned showcase house, the assets plan's test house; null before the city is built.</summary>
        public GameObject ShowcaseBuilding { get; private set; }

        /// <summary>The walkable start house; null when the plan has none or before the city is built.</summary>
        public StartHouse StartHouse { get; private set; }

        /// <summary>The walkable pharmacy; null when the plan has none or before the city is built.</summary>
        public StartHouse Pharmacy { get; private set; }

        /// <summary>
        /// Every tree, shrub and reed bed in the built town. Props are found by their instance name, which Unity
        /// makes from the prefab's ("PlaneTree(Clone)").
        /// </summary>
        public List<Transform> SwayingPlants()
        {
            return CopiesOf(SwayingKinds.Select(kind => _propModels[kind]));
        }

        /// <summary>The crowns of the trees in the built town.</summary>
        public IReadOnlyList<Crown> StandingTrees()
        {
            return PlantedCrownRadiusMetres.SelectMany(kind => CopiesOf(new[] { _propModels[kind.Key] })
                .Select(tree => new Crown(new GroundPose(tree.position.x, tree.position.z, 0f), kind.Value))).ToList();
        }

        /// <summary>Plants the trees that came up by themselves; only after <see cref="Construct"/> has run.</summary>
        public void PlantWoodland(IEnumerable<TreeSpot> trees)
        {
            foreach (TreeSpot spot in trees ?? throw new ArgumentNullException(nameof(trees)))
            {
                _trees.Plant(_props, WildTreeModels[spot.Tree], new Vector3(spot.Crown.Foot.X, 0f, spot.Crown.Foot.Z));
            }
        }

        /// <summary>Every street lamp in the built town.</summary>
        public List<Transform> StreetLamps()
        {
            return CopiesOf(new[] { _propModels[PropKind.StreetLamp] });
        }

        /// <summary>The canal's bridges.</summary>
        public List<Transform> Bridges()
        {
            return CopiesOf(new[] { _canalModels.Bridge });
        }

        /// <summary>The rowing boats on the canal, moored and ferries alike.</summary>
        public List<Transform> Boats()
        {
            return CopiesOf(new[] { _propModels[PropKind.RowingBoat] });
        }

        /// <summary>The boat people can cross the canal with; null for a town without a ferry.</summary>
        public CanalFerry Ferry => _canal?.Ferry;

        /// <summary>
        /// From the start house to the boat, and from the boat to the pharmacy; empty without somewhere to sneak to.
        /// </summary>
        public IReadOnlyList<WayPlan> Ways { get; private set; } = Array.Empty<WayPlan>();

        /// <summary>The parks' ponds; empty before the city is built.</summary>
        public IReadOnlyList<WaterSurface> Ponds => _water == null ? Array.Empty<WaterSurface>() : _water.Ponds;

        /// <summary>The canal's HDRP water surface; null before the city is built.</summary>
        public WaterSurface CanalWater => _canal?.Water;

        /// <summary>Each placed building's walls on the map, by its plot's minimum corner; without those that measured none.</summary>
        public IReadOnlyDictionary<GridPosition, Footprint> WallsByPlot()
        {
            var walls = new Dictionary<GridPosition, Footprint>();
            foreach (KeyValuePair<GridPosition, GameObject> building in _buildingModelsByPlot)
            {
                if (building.Value.TryGetComponent(out BuildingFootprint footprint))
                {
                    walls[building.Key] = footprint.InWorld();
                }
            }

            return walls;
        }

        /// <summary>What covers the ground everywhere; null before the city is built.</summary>
        public GroundWearPlan GroundWear { get; private set; }

        /// <summary>Per building the sides that look out on a street or open ground, for climbers; not those against a neighbour.</summary>
        public IReadOnlyList<IReadOnlyList<WallFace>> OpenWalls()
        {
            List<Footprint> buildings = WallsByPlot().Values.ToList();
            return _buildingModelsByPlot.OrderBy(building => building.Key.X).ThenBy(building => building.Key.Y)
                .Select(building => building.Value.GetComponent<WallProfile>()).Where(profile => profile != null)
                .Select(profile => (IReadOnlyList<WallFace>)profile.InWorld().Where(face => IsOpen(face, buildings)).ToList()).ToList();
        }

        private static bool IsOpen(WallFace face, IEnumerable<Footprint> buildings)
        {
            const float LookAheadMetres = 1.2f;
            float middle = face.Columns * Half;
            GroundPose ahead = face.PointAt(middle, face.ReachBetween(0, face.Columns, face.Rows) + LookAheadMetres);
            return !buildings.Any(walls => ahead.X > walls.MinX && ahead.X < walls.MaxX && ahead.Z > walls.MinZ && ahead.Z < walls.MaxZ);
        }

        /// <summary>Where the steps down to the ferries are cut into the street; only after <see cref="Construct"/> has run.</summary>
        public IReadOnlyCollection<GroundRect> QuaySteps => _canal.Steps().ToList();

        /// <summary>The canal from bank to bank, in metres; only after <see cref="Construct"/> has run.</summary>
        public GroundRect CanalArea => new GroundRect(0f, _canal.SouthBank, _canal.LengthMetres, _canal.NorthBank);

        public float CanalWaterLevelMetres => -_canalModels.WaterDepthMetres;

        private List<Transform> CopiesOf(IEnumerable<GameObject> prefabs)
        {
            var names = new HashSet<string>(prefabs.Select(prefab => prefab.name + CloneSuffix));
            return GetComponentsInChildren<Transform>().Where(child => names.Contains(child.name)).ToList();
        }

        private void Awake()
        {
            CacheComponents();
        }

        /// <summary>
        /// For a photo tour that measures a district of ruins: these buildings show the showcase house's model instead
        /// of their own. Call before <see cref="Construct"/>.
        /// </summary>
        public void UseShowcaseCopies(ShowcaseCopies copies)
        {
            _showcaseCopies = copies ?? throw new ArgumentNullException(nameof(copies));
        }

        /// <summary>
        /// Builds the <paramref name="plan"/>, with its canal and pond water looking as <paramref name="water"/> says
        /// and each building model tinted per copy as <paramref name="variation"/> says.
        /// </summary>
        public void Construct(CityPlan plan, WaterSettings water, BuildingVariationSettings variation)
        {
            if (plan == null || water == null)
            {
                throw new ArgumentNullException(plan == null ? nameof(plan) : nameof(water));
            }

            _tinter = new BuildingTinter(variation ?? throw new ArgumentNullException(nameof(variation)));

            _ivy = new HouseIvy(plan.Ivy);
            RequireAssets();
            CacheComponents();
            CityLayout layout = plan.Layout;
            _ruins = _ruinedHouseModels.DealTo(layout, plan.RuinedHouses);
            _water = new WaterBodies(water, _landmarkMaterials.Water);
            _trees = new TreePlanter(_propModels, plan.Vegetation);
            _dressings = CreateDressings(_water, plan);
            _props = new PropFactory(transform);
            _roofs = new RoofHeights();
            WholeRoofs = new RoofHeights();
            BrokenRoofs = new RoofHeights();
            _canal = new CanalBuilder(plan.Town.Canal, _canalModels, _water, layout.CellSize);

            SpawnGround(layout);
            _canal.Build(transform, layout.Width * layout.CellSize, _propModels[PropKind.RowingBoat]);
            ShowcaseSite showcase = ShowcaseHouse.Place(layout);
            _showcaseCopyPlots = new HashSet<Plot>(_showcaseCopies.PlotsIn(layout));
            WalkableHouseSite startSite = StartHouseSiteOf(plan, showcase);
            WalkableHouseSite pharmacySite = PharmacySiteOf(plan, showcase, startSite);
            List<WalkableHouseSite> houses = new[] { startSite, pharmacySite }.Where(site => site != null).ToList();
            var built = new HashSet<Plot>(houses.Select(house => house.Replaced)) { showcase.Replaced };
            foreach (Plot plot in layout.Plots.Where(plot => !_canal.IsCanal(plot) && !built.Contains(plot)))
            {
                SpawnPlot(plot, layout.CellSize);
            }

            SpawnStreetProps(plan.StreetProps.Where(prop => houses.All(house => house.Allows(prop))), layout.CellSize);
            SpawnKerbs(plan);
            SpawnEntryMarkers(plan.Town, layout.CellSize);
            SpawnShowcaseHouse(showcase, layout.CellSize);
            _roomProps.ExtendWith(RemainsCatalogue.Load());
            StartHouse = SpawnHouse("StartHouse", startSite);
            Pharmacy = SpawnHouse("Pharmacy", pharmacySite);
            Thickets = PlantThickets(plan);
            FenceInMapEdges(layout);
            FenceOffQuaySteps();
            _navMeshSurface.BuildNavMesh();
            ShowWornGround(plan, FlatGrounds(houses, showcase, layout.CellSize));

            // BuildNavMesh only registers the data once the surface is enabled. The bootstrapper runs before
            // that, and installers after it place units right away, so register now. AddData is idempotent.
            _navMeshSurface.AddData();
            _canal.LaunchFerries(_navMeshSurface.agentTypeID);
        }

        private Dictionary<PlotUse, IPlotDressing> CreateDressings(WaterBodies water, CityPlan plan)
        {
            VegetationSettings vegetation = plan.Vegetation;
            OpenGroundSettings ground = plan.OpenGround;
            var kinds = new OpenGroundProps(ground);
            var meadow = new MeadowDressing(_propModels, kinds.Meadow);
            return new Dictionary<PlotUse, IPlotDressing>
            {
                { PlotUse.Park, new ParkDressing(_propModels, _trees, vegetation) },
                { PlotUse.Water, new WaterDressing(water, _propModels) },
                { PlotUse.Market, new MarketDressing(_propModels, _trees) { HasStalls = ground.AreMarketStallsUp } },
                { PlotUse.Plaza, new PlazaDressing(_propModels, _trees, kinds.Plaza) { HasCafeTerrace = ground.AreCafeTerracesOpen } },
                { PlotUse.Garden, new GardenDressing(_propModels, kinds.Garden, vegetation) },
                { PlotUse.Yard, new YardDressing(_propModels, kinds.Yard) },
                { PlotUse.Fountain, new FountainDressing(_propModels) },
                { PlotUse.Meadow, meadow },
                { PlotUse.Field, ground.AreFieldsFarmed ? new FieldDressing(_landmarkMaterials, _propModels, vegetation) : (IPlotDressing)meadow },
                { PlotUse.Orchard, new OrchardDressing(_propModels) },
            };
        }

        private void RequireAssets()
        {
            if (_groundPrefab == null || _buildingPrefab == null)
            {
                throw new InvalidOperationException($"{nameof(CitySpawner)} needs a ground and a building prefab.");
            }

            if (_showcaseHousePrefab == null)
            {
                throw new InvalidOperationException($"{nameof(CitySpawner)} needs the showcase house prefab. Run Stilargo → Build World Prefab.");
            }

            if (_buildingModels == null || !_buildingModels.IsComplete || _canalModels == null || !_canalModels.IsComplete
                || _propModels == null || !_propModels.IsComplete)
            {
                throw new InvalidOperationException($"{nameof(CitySpawner)} is missing building, canal or prop models. Run Stilargo → Build Canal Town Prefabs, then Stilargo → Build World Prefab.");
            }

            if (_ruinedHouseModels == null || !_ruinedHouseModels.IsComplete)
            {
                throw new InvalidOperationException($"{nameof(CitySpawner)} is missing ruined houses. Run Stilargo → Rebuild Street Ruins.");
            }

            if (_landmarkMaterials == null || !_landmarkMaterials.IsComplete)
            {
                throw new InvalidOperationException($"{nameof(CitySpawner)} is missing landmark materials. Run Stilargo → Build World Prefab.");
            }
        }

        // Construct can run before Awake when the bootstrapper wires scene objects, so both paths cache.
        private void CacheComponents()
        {
            if (_navMeshSurface == null)
            {
                _navMeshSurface = GetComponent<NavMeshSurface>();
            }
        }

        // Soldiers never leave the map: the NavMesh stops at its edges even where a prop or pad sticks out past them.
        private void FenceInMapEdges(CityLayout layout)
        {
            var map = new GroundRect(0f, 0f, layout.Width * layout.CellSize, layout.Height * layout.CellSize);
            foreach (GroundRect band in MapEdgeBands.Around(map, MapEdgeBandMetres))
            {
                var foot = new Vector3(band.CentreX, -MapEdgeBandDepthMetres, band.CentreZ);
                _props.Obstacle(foot, new Vector3(band.Width, MapEdgeBandHeightMetres, band.Depth)).name = MapEdgeName;
            }
        }

        // The flat ground runs on over the steps, but only the boat takes people down them.
        private void FenceOffQuaySteps()
        {
            foreach (GroundRect steps in QuaySteps)
            {
                var foot = new Vector3(steps.CentreX, -MapEdgeBandDepthMetres, steps.CentreZ);
                _props.Obstacle(foot, new Vector3(steps.Width, MapEdgeBandHeightMetres, steps.Depth)).name = QuayStepsName;
            }
        }

        // Ground south and north of the canal; the canal's band is left open down to its bed.
        private void SpawnGround(CityLayout layout)
        {
            float width = layout.Width * layout.CellSize;
            float depth = layout.Height * layout.CellSize;
            SpawnGroundStrip(width, 0f, _canal.SouthBank);
            SpawnGroundStrip(width, _canal.NorthBank, depth);
        }

        private void SpawnGroundStrip(float width, float southZ, float northZ)
        {
            var position = new Vector3(width * Half, -_groundThickness * Half, (southZ + northZ) * Half);
            GameObject ground = Instantiate(_groundPrefab, position, Quaternion.identity, transform);
            ground.transform.localScale = new Vector3(width, _groundThickness, northZ - southZ);
            _flatGround.Add(ground.GetComponent<Renderer>());
        }

        // The worn ground lies on the flat one, which stays for walking and clicking. The bake reads visible meshes only,
        // so the flat ground is hidden after it.
        private void ShowWornGround(CityPlan plan, IReadOnlyList<GroundRect> flatGrounds)
        {
            GroundWear = new GroundWearPlanner(plan.GroundWear).Plan(plan.Layout, flatGrounds, plan.GroundSeed);
            IReadOnlyCollection<GroundRect> steps = QuaySteps;
            new WornGround(GroundWear, (east, north) => (north > _canal.SouthBank && north < _canal.NorthBank) || steps.Any(cut => IsWithin(cut, east, north)))
                .Build(_landmarkMaterials.WornGround, transform);
            foreach (Renderer ground in _flatGround)
            {
                ground.enabled = false;
            }
        }

        private static bool IsWithin(GroundRect area, float east, float north)
        {
            return east > area.MinX && east < area.MaxX && north > area.MinZ && north < area.MaxZ;
        }

        // Only a scenario with somewhere to sneak to has them.
        private IReadOnlyList<GroundRect> PlantThickets(CityPlan plan)
        {
            if (plan.Way == null || StartHouse == null || Pharmacy == null)
            {
                return Array.Empty<GroundRect>();
            }

            float boat = _canal.Ferry.transform.position.x;
            float homeBank = OnGround(StartHouse).Y > _canal.NorthBank ? _canal.NorthBank : _canal.SouthBank;
            float farBank = homeBank == _canal.NorthBank ? _canal.SouthBank : _canal.NorthBank;
            Ways = new[]
            {
                new WayPlan(plan.Way, OnGround(StartHouse), new System.Numerics.Vector2(boat, homeBank)),
                new WayPlan(plan.Way, new System.Numerics.Vector2(boat, farBank), OnGround(Pharmacy)),
            };
            return new ThicketPlanter(plan.Layout, _canal.IsCanal).Plant(Ways.SelectMany(way => way.Thickets()), plan.Way.ThicketHeightMetres, (_propModels[PropKind.Shrub], _props));
        }

        private static System.Numerics.Vector2 OnGround(StartHouse house)
        {
            Vector3 centre = house.Frame.Centre;
            return new System.Numerics.Vector2(centre.x, centre.z);
        }

        // Floors that show from above, and the showcase house's own soil, lie just over the flat ground.
        private static List<GroundRect> FlatGrounds(IEnumerable<WalkableHouseSite> houses, ShowcaseSite showcase, float cellSize)
        {
            GridRect house = showcase.House.Area;
            var grounds = new List<GroundRect> { new GroundRect(house.Min.X * cellSize, house.Min.Y * cellSize, house.XMax * cellSize, house.YMax * cellSize) };
            grounds.AddRange(houses.Select(house => house.Ground));
            return grounds;
        }

        private void SpawnStreetProps(IEnumerable<StreetProp> streetProps, float cellSize)
        {
            var builder = new StreetPropBuilder(_propModels, _trees);
            foreach (StreetProp prop in streetProps)
            {
                builder.Build(prop, cellSize, _props);
            }
        }

        private void SpawnKerbs(CityPlan plan)
        {
            foreach (KerbSpot spot in new KerbPlanner(plan.GroundWear.KerbKeptShare, Kerbs.Length).Plan(plan.Layout, plan.GroundSeed))
            {
                _props.Model(_propModels[Kerbs[spot.Variant]], new Vector3(spot.EastMetres, 0f, spot.NorthMetres), FacingRotation.Of(spot.TowardStreet));
            }
        }

        // A town sign and a milestone flank each high road where the soldiers come in, with a wayside shrine on the
        // player's side. Each faces the road.
        private void SpawnEntryMarkers(CanalTown town, float cellSize)
        {
            SpawnEntryMarker(town.PlayerEntry, cellSize, PropKind.WaysideShrine);
            SpawnEntryMarker(town.RivalEntry, cellSize, PropKind.Milestone);
        }

        private void SpawnEntryMarker(GridPosition entry, float cellSize, PropKind second)
        {
            bool fromWest = entry.X == 0;
            float x = (entry.X + Half + (fromWest ? _entryMarkerOffsetCells : -_entryMarkerOffsetCells)) * cellSize;
            float roadZ = (entry.Y + Half) * cellSize;
            float offset = _entryMarkerOffsetCells * cellSize;
            _props.Model(_propModels[PropKind.TownSign], new Vector3(x, 0f, roadZ + offset), FacingRotation.Of(Facing.South));
            _props.Model(_propModels[second], new Vector3(x, 0f, roadZ - offset), FacingRotation.Of(Facing.North));
        }

        // The concept-art showcase house (built in Blender by a script under Tools/Art), a ruin a century abandoned, stands
        // straight on the ground of the site it took over, its own soil and rubble round its walls.
        private void SpawnShowcaseHouse(ShowcaseSite showcase, float cellSize)
        {
            var frame = new PlotFrame(showcase.House, cellSize, _storeyHeight);
            ShowcaseBuilding = Instantiate(_showcaseHousePrefab, frame.GroundCentre, Quaternion.Euler(0f, _showcaseFacingDegrees, 0f), transform);
            PropFactory.IgnoredByNavigation(ShowcaseBuilding);
            _ivy.Dress(ShowcaseBuilding, BuildingVariationSettings.SeedFor(frame.Plot.Area.Min));
        }

        private static WalkableHouseSite StartHouseSiteOf(CityPlan plan, ShowcaseSite showcase)
        {
            if (plan.StartHouse == null)
            {
                return null;
            }

            float cellSize = plan.Layout.CellSize;
            StartHouseSite site = plan.StartHouse.Placement(cellSize).Place(plan.Layout, plan.Town.PlayerEntry, new[] { showcase.Replaced });
            return new WalkableHouseSite(plan.StartHouse, site, cellSize);
        }

        // Getting there takes the boat.
        private static WalkableHouseSite PharmacySiteOf(CityPlan plan, ShowcaseSite showcase, WalkableHouseSite startHouse)
        {
            if (plan.Pharmacy == null || startHouse == null)
            {
                return null;
            }

            float cellSize = plan.Layout.CellSize;
            StartHouseSite site = plan.Pharmacy.Placement(cellSize)
                .AtLeastAway(plan.PharmacyDistanceMetres / cellSize)
                .OnlyWhere(area => plan.Town.Canal.LiesBetween(area, startHouse.Replaced.Area))
                .Place(plan.Layout, startHouse.Middle, new[] { showcase.Replaced, startHouse.Replaced });
            return new WalkableHouseSite(plan.Pharmacy, site, cellSize);
        }

        // A walkable house stands alone on its own patch of ground; it is part of the NavMesh bake.
        private StartHouse SpawnHouse(string houseName, WalkableHouseSite site)
        {
            if (site == null)
            {
                return null;
            }

            StartHouseBlueprint blueprint = site.Blueprint;
            var frame = new StartHouseFrame(site.Origin, blueprint.Settings);
            var root = new GameObject(houseName).transform;
            root.SetParent(transform, false);
            var builder = new StartHouseBuilder(blueprint.Look, new StartHouseMaterials(blueprint.Look))
                .WithFurniture(_furnitureModels)
                .WithDoors(_doorModels)
                .WithShell(_startHouseShell)
                .WithFinish(new WallFinish(new RoomPaints(blueprint.Dressing), blueprint.Wear))
                .WithProps(blueprint.Props);
            var house = new StartHouse(blueprint.Layout, frame, builder.Build(blueprint.Layout, frame, root)).WithProps(blueprint.Props);
            var dresser = new RoomDresser(_roomProps, frame, house.Parts);
            dresser.Stand(blueprint.Props);
            dresser.LightWindows(blueprint.Layout, blueprint.Look, blueprint.Dressing.WindowGlow);
            return house;
        }

        // A building's model carries everything its old dressing added (doors, towers, flags), so only open ground is dressed.
        private void SpawnPlot(Plot plot, float cellSize)
        {
            var frame = new PlotFrame(plot, cellSize, _storeyHeight);
            if (plot.HasBuilding)
            {
                SpawnBuilding(frame);
                return;
            }

            DressingFor(plot).Dress(frame, _props);
        }

        private IPlotDressing DressingFor(Plot plot)
        {
            if (!_dressings.TryGetValue(plot.Use, out IPlotDressing dressing))
            {
                throw new InvalidOperationException($"{nameof(CitySpawner)} has no look for {plot.Use} plots.");
            }

            return dressing;
        }

        // The box stays as the building's collider and selection volume; the model is only seen. The NavMesh bake
        // skips disabled renderers, so the hidden box no longer blocks it: a not-walkable volume over the plot does.
        private void SpawnBuilding(PlotFrame frame)
        {
            float height = frame.BuildingHeight;
            Vector3 position = frame.GroundCentre + (Vector3.up * (height * Half));
            GameObject building = Instantiate(_buildingPrefab, position, Quaternion.identity, transform);
            building.transform.localScale = new Vector3(frame.Width, height, frame.Depth);
            building.GetComponent<Renderer>().enabled = false;
            _props.Obstacle(frame.GroundCentre, new Vector3(frame.Width, height, frame.Depth));
            int seed = BuildingVariationSettings.SeedFor(frame.Plot.Area.Min);
            bool isRuin = _ruins.TryGetValue(frame.Plot, out GameObject ruin);
            GameObject model = Instantiate(isRuin ? ruin : _buildingModels.For(frame, seed), frame.GroundCentre, FacingRotation.Of(frame.Plot.Front), transform);
            PropFactory.IgnoredByNavigation(model);
            _buildingModelsByPlot[frame.Plot.Area.Min] = model;
            _tinter.Tint(model, seed);
            IRoofSurface roof = RoofOf(model).PlacedAt(frame.GroundCentre, frame.Plot.Front);
            _roofs.Add(roof);
            (isRuin ? BrokenRoofs : WholeRoofs).Add(roof);
            ChimneyTops chimneys = model.GetComponent<ChimneyTops>();
            if (chimneys != null)
            {
                Chimneys.Add(ToNumerics(frame.GroundCentre), chimneys.WorldTops().Select(ToNumerics));
            }

            if (_showcaseCopyPlots.Contains(frame.Plot))
            {
                StandInShowcaseCopy(model, frame);
            }
        }

        // The building keeps its own model (its roof and chimneys stay registered for the game) but hides it under a
        // copy of the showcase house. Plots differ in size, so copies may overlap their neighbours a little.
        private void StandInShowcaseCopy(GameObject model, PlotFrame frame)
        {
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
            {
                renderer.enabled = false;
            }

            GameObject copy = Instantiate(_showcaseHousePrefab, frame.GroundCentre, FacingRotation.Of(frame.Plot.Front), transform);
            PropFactory.IgnoredByNavigation(copy);
            _ivy.Dress(copy, BuildingVariationSettings.SeedFor(frame.Plot.Area.Min));
        }

        private static System.Numerics.Vector3 ToNumerics(Vector3 point)
        {
            return new System.Numerics.Vector3(point.x, point.y, point.z);
        }

        private static RoofProfile RoofOf(GameObject model)
        {
            RoofProfile profile = model.GetComponent<RoofProfile>();
            if (profile == null)
            {
                throw new InvalidOperationException($"Building model '{model.name}' has no {nameof(RoofProfile)}. Run Stilargo → Build World Prefab.");
            }

            return profile;
        }

    }
}
