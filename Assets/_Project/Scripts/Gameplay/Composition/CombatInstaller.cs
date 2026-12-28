using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Capture;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Stances;
using Stilargo.Core.Fog;
using Stilargo.Core.Fortification;
using Stilargo.Core.Injuries;
using Stilargo.Core.Hud;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.BreakIns;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Mutants;
using Stilargo.Core.Orders;
using Stilargo.Core.Animation;
using Stilargo.Core.Rendering;
using Stilargo.Core.Scenarios;
using Stilargo.Core.City;
using Stilargo.Core.Selection;
using Stilargo.Core.Soldiers;
using Stilargo.Core.Sound;
using Stilargo.Gameplay.Animation;
using Stilargo.Gameplay.CameraControl;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Flashlights;
using Stilargo.Gameplay.Fog;
using Stilargo.Gameplay.Garrison;
using Stilargo.Gameplay.Interiors;
using Stilargo.Gameplay.Mutants;
using Stilargo.Gameplay.Orders;
using Stilargo.Gameplay.Rendering;
using Stilargo.Gameplay.Selection;
using Stilargo.Gameplay.Sound;
using Stilargo.Gameplay.Stances;
using Stilargo.Gameplay.Units;
using Stilargo.Gameplay.Water;
using Stilargo.Gameplay.World;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Composition
{
    /// <summary>
    /// Wires Ci's side of the game: the RTS camera, the player's units, selection, move orders,
    /// stances and combat against the enemy units. It also recruits new soldiers for either side at runtime:
    /// each is a copy of that side's first scene unit, taken before anything was constructed.
    /// Runs after the installer that bakes the NavMesh, because units need it to be placed.
    /// </summary>
    public sealed class CombatInstaller : Installer
    {
        private const float RivalReactionCooldown = 2f;
        private const float DefaultLeashRadiusMetres = 10f;
        private const string TemplateHolderName = "Recruit Templates";
        private const string RecruitNameFormat = "{0} (recruit {1})";
        private const string MutantTemplateName = "Mutant";

        [SerializeField] private WorldInstaller _world;
        [SerializeField] private RtsCameraRig _cameraRig;
        [SerializeField] private CameraSettings _cameraSettings;
        [SerializeField] private UnityEngine.Camera _camera;
        [SerializeField] private AtmosphereInstaller _atmosphere;
        [SerializeField] private SelectableUnit[] _units;
        [SerializeField] private CombatUnit[] _enemies;
        [SerializeField, Min(0.1f)] private float _defensiveLeashRadius = DefaultLeashRadiusMetres;
        [SerializeField] private SelectionController _selectionController;
        [SerializeField] private SelectionBoxView _selectionBoxView;
        [SerializeField] private MoveOrderController _moveOrderController;
        [SerializeField] private FormationLabelView _formationLabelView;
        [SerializeField] private StanceController _stanceController;

        // The mutant model (Units/Mutant_01.prefab); left empty, mutants fall back to tinted soldier clones.
        [SerializeField] private GameObject _mutantAvatar;

        private readonly List<CombatUnit> _playerUnits = new List<CombatUnit>();
        private StartHouseCutaway _startHouseCutaway;
        private readonly List<StartHouseCutaway> _cutaways = new List<StartHouseCutaway>();
        private HouseRooms _houseRooms;
        private CombatRoster _roster;
        private GearSettings _gear;
        private PharmacySettings _pharmacy;
        private HouseLights _houseLights;
        private LineOfFireFilter _lineOfFire;
        private float _corpseSeconds;
        private float _playerMoveSpeed;
        private float _playerJogSpeed;
        private float _soldierTurnSpeed;
        private float _soldierAcceleration;
        private VisionSettings _vision;
        private StealthSettings _stealth;
        private SelectableUnit _playerTemplate;
        private CombatUnit _enemyTemplate;
        private CombatUnit _mutantTemplate;
        private int _recruitCount;
        private RecruitedUnits _recruits;
        private SoldierExperienceFeed _experience;
        private InjurySettings _injuries;
        private TeamShelters _playerShelters;
        private TeamShelters _enemyShelters;
        private GunfireHearing _hearing;
        private SoundField _sounds;
        private WorldSoundSpace _soundSpace;
        private SoundWaveView _soundWaves;
        private SoundTravelSettings _soundTravel;
        private MutantSettings _mutantHearing;
        private DoorsOnTheWay _doorsOnTheWay;
        private DoorMenu _doorMenu;
        private DoorSlamming _doorSlamming;
        private readonly List<MutantAlertSource> _mutantAlerts = new List<MutantAlertSource>();
        private (int floor, int room)? _guardedRoom;
        private WindowDefence _windowDefence;
        private WindowClimbing _windowClimbing;
        private MutantBodies _bodies;
        private readonly BodyCupboards _bodyCupboards = new BodyCupboards();
        private readonly Dictionary<ISelectable, ICasualtyCarrier> _carrierByUnit = new Dictionary<ISelectable, ICasualtyCarrier>();

        public SelectionController SelectionController => _selectionController;

        public HouseSearch HouseSearch { get; private set; }

        /// <summary>The popup for a found knife, which stops the game until it is dismissed; null without the opening.</summary>
        public IReadOnlyList<ImportantFindNotice> ImportantFinds { get; private set; } = Array.Empty<ImportantFindNotice>();

        /// <summary>The doors of every walkable house; null when the match has none (AI vs AI).</summary>
        public HouseDoors Doors => _world.Doors;

        /// <summary>The windows mutants can climb in through; null outside the scenario.</summary>
        public HouseWindows Windows => _windowDefence?.Windows;

        /// <summary>A mutant's blow on a shut door or a window, once per bash interval.</summary>
        public event Action<System.Numerics.Vector3> DoorBashed;

        /// <summary>Opening, closing and barricading the walkable houses' doors; null without the opening (AI vs AI).</summary>
        public DoorActions DoorActions { get; private set; }

        /// <summary>What soldiers can peek past; null without the opening.</summary>
        public PeekMenu PeekMenu { get; private set; }

        /// <summary>Whether a mutant that was felled in silence lies somewhere. Only the scenario keeps such bodies.</summary>
        public bool IsMutantFelled => _bodies != null && _bodies.All.Count > 0;

        public WalkableInterior OpeningInterior { get; private set; }

        /// <summary>What the player can do in the walkable houses' rooms; null without the opening.</summary>
        public RoomSearchMenu RoomSearchMenu { get; private set; }

        /// <summary>The pharmacy's rooms and doors by room number; null in a match without the pharmacy.</summary>
        public PharmacyRooms PharmacyRooms { get; private set; }

        /// <summary>The walkable houses' doors and containers as things to point at and click; null without the opening.</summary>
        public HouseInteractions HouseInteractions { get; private set; }

        public UnityEngine.Camera Camera => _camera;

        /// <summary>Whether a point lies in a building that can be walked into.</summary>
        public bool IsIndoors(Vector3 point) => _world.Houses.At(point) != null;

        /// <summary>Whether a point lies in the house the match opens in.</summary>
        public bool IsInStartHouse(Vector3 point) => _world.StartHouse != null && _world.StartHouse.Frame.Contains(point);

        public RtsCameraRig CameraRig => _cameraRig;

        /// <summary>Every noise that matters to the game; null until <see cref="Install"/> has run.</summary>
        public SoundField Sounds => _sounds;

        /// <summary>The waves on the floor, which last as long as the recordings they are told about.</summary>
        public SoundWaveView SoundWaves => _soundWaves;

        /// <summary>The mutants' sight on the floor; null in matches without it.</summary>
        public SightConeView SightCones { get; private set; }

        /// <summary>Where the player listens from: the middle of the view, on the storey being looked at.</summary>
        public Vector3 EarPoint()
        {
            Vector3 focus = _cameraRig.FocusPoint;
            if (IsIndoors(focus))
            {
                focus.y = _soundSpace.HeightOf(_world.Houses.ViewedFloorAt(focus));
            }

            return focus;
        }

        /// <summary>How the player hears sounds up to <paramref name="rangeMetres"/> away. Call after <see cref="Install"/>.</summary>
        public PlayerEars CreateEars(float rangeMetres)
        {
            RequireInstalled();
            return new PlayerEars(() => new SoundPropagation(_soundSpace, _soundTravel), () => WorldVectorConversion.ToNumerics(EarPoint()), () => Time.time, rangeMetres);
        }

        /// <summary>The player's soldiers as placed at the start, including ones that have since died and the people a scenario adds.</summary>
        public IReadOnlyList<CombatUnit> PlayerUnits => _playerUnits;

        /// <summary>The rival's soldiers as placed at the start, including ones that have since died.</summary>
        public IReadOnlyList<CombatUnit> EnemyUnits => _enemies;

        /// <summary>Live list of the player's living soldiers, recruits included; null until <see cref="Install"/>.</summary>
        public IReadOnlyList<ICombatTarget> LivePlayerUnits => _roster == null ? null : _roster.PlayerUnits;

        /// <summary>Live list of the rival's living soldiers, recruits included; null until <see cref="Install"/>.</summary>
        /// <summary>Mutants that joined the match; readers skip dead ones. Empty until <see cref="Install"/> has run.</summary>
        public IReadOnlyList<ICombatTarget> LiveMutants { get; private set; } = Array.Empty<ICombatTarget>();

        public MutantDirector Mutants { get; private set; }

        /// <summary>The alert icon source of every living mutant.</summary>
        public IReadOnlyList<MutantAlertSource> MutantAlerts => _mutantAlerts;

        public IReadOnlyList<ICombatTarget> LiveEnemyUnits => _roster == null ? null : _roster.EnemyUnits;

        /// <summary>Live list of what the player may shoot (rival units and houses); null until <see cref="Install"/>.</summary>
        public IReadOnlyList<ICombatTarget> EnemyTargets => _roster == null ? null : _roster.EnemyTargets;

        /// <summary>Live list of what the rival may shoot (player units and houses); null until <see cref="Install"/>.</summary>
        public IReadOnlyList<ICombatTarget> PlayerTargets => _roster == null ? null : _roster.PlayerTargets;

        /// <summary>Live list of every unit's health bar; null until <see cref="Install"/> has run.</summary>
        public IReadOnlyList<HealthBarSource> HealthBars => _roster == null ? null : _roster.HealthBars;

        /// <summary>The soldier behind each living player unit; null until <see cref="Install"/> has run.</summary>
        public IReadOnlyDictionary<ISelectable, Soldier> SoldierByUnit => _roster == null ? null : _roster.SoldierByUnit;

        /// <summary>Every soldier the player has had; null until <see cref="Install"/> has run.</summary>
        public Roster PlayerSoldiers => _roster == null ? null : _roster.PlayerSoldiers;

        /// <summary>Every soldier the rival has had; null until <see cref="Install"/> has run.</summary>
        public Roster EnemySoldiers => _roster == null ? null : _roster.EnemySoldiers;

        /// <summary>Raises every level-up, both teams; null until <see cref="Install"/> has run.</summary>
        public SkillProgression SkillProgression => _experience == null ? null : _experience.Progression;

        /// <summary>The combat of each living player unit; null until <see cref="Install"/> has run.</summary>
        public IReadOnlyDictionary<ISelectable, UnitCombat> CombatByUnit => _roster == null ? null : _roster.CombatByUnit;

        /// <summary>The health and injuries of each living player unit; null until <see cref="Install"/> has run.</summary>
        public IReadOnlyDictionary<ISelectable, SoldierVitals> VitalsByUnit => _roster == null ? null : _roster.VitalsByUnit;

        /// <summary>Each living player unit's carrier, for picking up downed teammates.</summary>
        public IReadOnlyDictionary<ISelectable, ICasualtyCarrier> CarrierByUnit => _carrierByUnit;

        /// <summary>
        /// Connects the claimed houses: garrisoned soldiers earn Engineering when a house is repaired or fortified,
        /// and each team's houses become places where its carried soldiers are saved. Call after <see cref="Install"/>.
        /// </summary>
        public void ConnectHouses(HouseLedger ledger)
        {
            RequireInstalled();
            _experience.WatchHouses(ledger);
            _playerShelters.Use(ledger);
            _enemyShelters.Use(ledger);
        }

        /// <summary>Sets and reads the selected units' stance; null until <see cref="Install"/> has run.</summary>
        public StealthOrders StealthOrders { get; private set; }

        /// <summary>The canal and the ponds, which throws and stray shots land in.</summary>
        public OpenWater Water => _atmosphere.Water;
        public GearMenu GearMenu { get; private set; }

        public SelectionStance SelectionStance { get; private set; }

        /// <summary>Lets enemies shoot something that is not a unit, such as the claimed house. Call after <see cref="Install"/>.</summary>
        public void AddPlayerTarget(ICombatTarget target)
        {
            RequireInstalled();
            _roster.AddPlayerTarget(target);
        }

        /// <summary>Lets the player's units shoot something that is not a unit, such as a rival house. Call after <see cref="Install"/>.</summary>
        public void AddEnemyTarget(ICombatTarget target)
        {
            RequireInstalled();
            _roster.AddEnemyTarget(target);
        }

        /// <summary>Adds a new player soldier at <paramref name="position"/>, which must be on the NavMesh, and announces it in <see cref="GameContext.Recruits"/>.</summary>
        public SelectableUnit RecruitPlayerUnit(Vector3 position)
        {
            RequireInstalled();
            SelectableUnit unit = Spawn(_playerTemplate, position);
            CombatUnit recruit = AddPlayerUnit(_roster, unit);
            if (recruit.Combat.Gear != null)
            {
                recruit.Combat.Arm();
                recruit.Combat.Gear.StoreRounds(_gear.Magazine);
            }
            _recruits.AnnouncePlayerUnit(unit);
            return unit;
        }

        /// <summary>Adds a player soldier who lies ill, sees nothing and can't be ordered until <see cref="WakeCasualty"/>. A soft light shows them until then.</summary>
        public CombatUnit AddCasualty(Vector3 feet, Vector3 head)
        {
            RequireInstalled();
            SelectableUnit unit = Spawn(_playerTemplate, feet);

            // A downed soldier falls backwards, so the head ends up behind the feet.
            unit.transform.rotation = Quaternion.LookRotation(feet - head);
            CombatUnit casualty = AddPlayerUnit(_roster, unit);
            casualty.Combat.Disarm();
            _recruits.AnnouncePlayerUnit(unit);
            ComponentOf<VisionSourceComponent>(unit).enabled = false;
            casualty.LieIll();

            // Lying ill switches the agent off before it has lifted the soldier to standing height, which leaves them under the floor.
            unit.transform.position = feet + (Vector3.up * ComponentOf<NavMeshAgent>(unit).baseOffset);
            _houseLights?.GlowOver(Vector3.Lerp(feet, head, 0.5f), () => casualty.IsDown);
            _playerUnits.Add(casualty);
            return casualty;
        }

        public void WakeCasualty(CombatUnit casualty)
        {
            ComponentOf<VisionSourceComponent>(casualty).enabled = true;
            casualty.Rescue();
        }

        /// <summary>Adds a soldier at <paramref name="position"/> whom nobody controls and mutants ignore until <see cref="WelcomeBystander"/>.</summary>
        public CombatUnit AddBystander(Vector3 position)
        {
            RequireInstalled();
            SelectableUnit unit = Spawn(_playerTemplate, position);
            CombatUnit bystander = AddPlayerUnit(_roster, unit);
            bystander.Combat.Disarm();
            _recruits.AnnouncePlayerUnit(unit);
            ComponentOf<VisionSourceComponent>(unit).enabled = false;
            _roster.SetAside(unit, bystander);
            _playerUnits.Add(bystander);
            return bystander;
        }

        /// <summary>The bystander joins the player's soldiers.</summary>
        public void WelcomeBystander(CombatUnit bystander)
        {
            ComponentOf<VisionSourceComponent>(bystander).enabled = true;
            _roster.BringIn(ComponentOf<SelectableUnit>(bystander), bystander);
        }

        /// <summary>Takes the rival's soldiers out of the match, for a scenario without a rival.</summary>
        public void RetireRivals()
        {
            RequireInstalled();
            foreach (CombatUnit enemy in _enemies)
            {
                _roster.RetireEnemyUnit(enemy);
                enemy.gameObject.SetActive(false);
            }
        }

        /// <summary>Adds a new rival soldier at <paramref name="position"/>, which must be on the NavMesh, and announces it in <see cref="GameContext.Recruits"/>.</summary>
        public CombatUnit RecruitEnemyUnit(Vector3 position)
        {
            RequireInstalled();
            CombatUnit enemy = Spawn(_enemyTemplate, position);
            AddEnemy(_roster, enemy);
            _recruits.AnnounceEnemyUnit(enemy);
            return enemy;
        }

        /// <summary>The words for the formation a group moves in.</summary>
        public FormationLabelView FormationLabel => _formationLabelView;

        public override void Install(GameContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            ValidateReferences();
            _recruits = context.Recruits;
            CreateRecruitTemplates();

            _cameraRig.Construct(context.PlayerInput, _cameraSettings, context.Config.CameraLimits);
            OpenInStartHouse(context.Config);
            InstallViewFittedShadows(context.Config.Shadows, context.Graphics);
            InstallPhotoTour(context.Config.PhotoTour);

            var stances = new StanceSet(new AggressiveStance(), new DefensiveStance(_defensiveLeashRadius), new HoldStance());
            CombatSettings combat = context.Config.Combat;
            var playerVisibility = new VisibilityGridQuery(_world.VisibilityGrid);
            var rivalVisibility = new VisibilityGridQuery(_world.RivalVisibilityGrid);
            _experience = new SoldierExperienceFeed(context.Config.Soldiers, context.Config.Experience);
            _injuries = context.Config.Injuries;
            _playerShelters = new TeamShelters(Team.Blue, _injuries.RescueRadiusMetres);
            _enemyShelters = new TeamShelters(Team.Red, _injuries.RescueRadiusMetres);
            CombatRosterSettings rosterSettings = new CombatRosterSettings(stances, combat.Player, combat.Enemy)
                .WithEnlistment(new SoldierEnlistment(context.Config.Soldiers, new SystemRandomSource()))
                .WithExperience(_experience)
                .WithInjuries(_injuries)
                .WithSuppression(context.Config.Suppression);
            var roster = new CombatRoster(rosterSettings, playerVisibility, rivalVisibility);
            _corpseSeconds = combat.CorpseSeconds;
            _playerMoveSpeed = combat.PlayerMoveSpeedMetresPerSecond;
            _playerJogSpeed = combat.PlayerJogSpeedMetresPerSecond;
            _soldierTurnSpeed = combat.SoldierTurnSpeedDegreesPerSecond;
            _soldierAcceleration = combat.SoldierAccelerationMetresPerSecondSquared;
            _vision = context.Config.Vision;
            _stealth = combat.Stealth;
            _gear = context.Config.AiVsAi.IsEnabled ? null : combat.Gear;
            _pharmacy = context.Config.Pharmacy;
            _lineOfFire = new LineOfFireFilter(new FogSightLine(_world.VisibilityGrid, VisionSettings.DefaultEyeHeightMetres));
            LeaveBodies(context.Config.Mutants);
            CreateSoundField(context.Config);
            OpenDoorsOnTheWay();
            foreach (SelectableUnit unit in _units)
            {
                CombatUnit startingUnit = AddPlayerUnit(roster, unit);
                if (!combat.StartingSoldiersAreArmed)
                {
                    startingUnit.Combat.Disarm();
                }
                else if (_gear != null)
                {
                    startingUnit.Combat.Arm();
                    startingUnit.Combat.Gear.StoreRounds(_gear.Magazine);
                }

                if (_pharmacy.IsEnabled)
                {
                    startingUnit.Vitals.StartHurt(_pharmacy.StartHealthFraction, InjurySite.Leg);
                }

                _playerUnits.Add(startingUnit);
            }

            HearRivalGunfire(context.Config, roster, playerVisibility);
            ShowSoundWaves(new SoundAudience(playerVisibility, roster.PlayerUnits));
            if (context.Config.Vision.IsViewEndedAtFog)
            {
                EndViewAtTheFog();
            }


            foreach (CombatUnit enemy in _enemies)
            {
                GroundRing.Hide(enemy.gameObject);
                AddEnemy(roster, enemy);
            }

            _roster = roster;
            WatchStartHouse(roster, context);

            _selectionController.Construct(context.PlayerInput, _camera, roster.SelectableUnits);
            roster.AttachSelection(_selectionController.Selection);
            _selectionBoxView.Construct(_selectionController.Drag);
            _moveOrderController.Construct(context.PlayerInput, _camera, _selectionController.Selection);
            gameObject.AddComponent<OrderMarkerView>().Construct(_moveOrderController);
            _formationLabelView.Construct(_moveOrderController);

            SelectionStance = new SelectionStance(stances, roster.CombatByUnit);
            _stanceController.Construct(context.PlayerInput, _selectionController.Selection, SelectionStance);
            ReleaseMutants(context);
            ShowSightCones(context.Config);
            InstallRoomSearch(context.Config);
            StealthOrders = new StealthOrders(_selectionController.Selection, roster.CombatByUnit, _stealth);
            StealthOrders.Watch(LiveMutants, _world.VisibilityGrid);
            StealthOrders.NoiseMade += _sounds.Make;
            StealthOrders.UseWater(Water);
            if (_pharmacy.IsEnabled)
            {
                StealthOrders.RequireKnifeToKnockOut();
            }

            _stanceController.UsePostures(StealthOrders);
            GearMenu = new GearMenu(_selectionController.Selection, roster.CombatByUnit, roster.VitalsByUnit)
                .WithTeam(roster.SoldierByUnit, (from, to) => _world.VisibilityGrid.HasLineOfSight(from, to, VisionSettings.DefaultEyeHeightMetres))
                .WithShelters(_playerShelters, _world.Wallet);
            _moveOrderController.AddHandler(StealthOrders);
            _selectionController.AddClickHandler(StealthOrders);
            _moveOrderController.JogOrdered += () => StealthOrders.Choose(Posture.Standing);
            if (HouseInteractions != null)
            {
                _moveOrderController.AddHandler(HouseInteractions);
                _selectionController.AddClickHandler(HouseInteractions);
                PeekController peeking = gameObject.AddComponent<PeekController>();
                peeking.Construct(context.PlayerInput, _cameraRig, PeekMenu);
                peeking.UsePointer(HouseInteractions);
                gameObject.AddComponent<FlashlightSwitch>().Construct(context.PlayerInput, StealthOrders);
            }

            PoseForTour(context.Config.PhotoTour.Soldier);
            ThrowLuresForTour(context.Config.PhotoTour);
        }

        private void ThrowLuresForTour(PhotoTourSettings tour)
        {
            if (tour.WaterShowcase != WaterShowcaseKind.Throws)
            {
                return;
            }

            SelectableUnit unit = _units[0];
            _selectionController.Selection.Replace(new[] { unit });
            LureShowcase showcase = gameObject.AddComponent<LureShowcase>();
            showcase.Construct(StealthOrders, Water, (_playerUnits[0], unit));
            showcase.LookThrough(_camera);
        }

        private void PoseForTour(TourSoldier pose)
        {
            if (pose == null || _world.StartHouse == null)
            {
                return;
            }

            SelectableUnit unit = _units[0];
            var spot = new Vector3(pose.EastMetres, _world.StartHouse.Frame.LevelHeight(pose.Floor), pose.NorthMetres);
            if (!ComponentOf<NavMeshAgent>(unit).Warp(spot))
            {
                throw new InvalidOperationException($"The tour's soldier can't stand at {spot}.");
            }

            unit.transform.rotation = Quaternion.Euler(0f, pose.HeadingDegrees, 0f);
            if (pose.HasFlashlight)
            {
                _playerUnits[0].Combat.Gear.TakeFlashlight();
            }

            if (pose.Gear != TourGear.AsPlayed)
            {
                SoldierActions actions = ComponentOf<UnitAnimationView>(_playerUnits[0]).Actions;
                unit.gameObject.AddComponent<GearShowcase>().Construct(pose.Gear, _playerUnits[0].Combat, actions);
            }
        }

        /// <summary>A fresh, unconstructed mutant body (a rival soldier copy wearing the mutant look) at <paramref name="position"/>.</summary>
        public CombatUnit CreateMutantBody(Vector3 position)
        {
            RequireInstalled();
            CombatUnit body = Instantiate(_mutantTemplate, position, Quaternion.identity);
            ComponentOf<FogHideable>(body).Construct(_world.UnitFog);
            return body;
        }

        // Mutants roam the streets and attack both sides; added here so the scene needs no regenerating.
        private void ReleaseMutants(GameContext context)
        {
            var humans = new CombinedTargets(_roster.PlayerUnits, _roster.EnemyUnits);
            MutantSettings mutants = context.Config.Mutants;
            CityLayout city = _world.CityLayout;
            var mapSize = new Vector3(city.Width * city.CellSize, 0f, city.Height * city.CellSize);
            var mapBounds = new Bounds(mapSize * 0.5f, mapSize);
            var area = new NavMeshSpawnArea(mapBounds, humans, mutants.MinSpawnDistanceFromSoldiersMetres);
            var registry = new LiveMutantList(new BothTeamsTargetRegistry(AddPlayerTarget, AddEnemyTarget));
            LiveMutants = registry.Mutants;
            var world = new MutantWorld(new MutantBodySource(CreateMutantBody), area, registry)
                .WithSight(new FogSightLine(_world.VisibilityGrid, mutants.EyeHeightMetres), new GarrisonShelters());
            Mutants = gameObject.AddComponent<MutantDirector>();
            Mutants.Construct(new MutantSpawnSetup(mutants, _injuries, humans), world);
            _sounds.SoundMade += Mutants.Hear;
            Mutants.Spawned += ShowAlertOver;
            if (_bodies != null)
            {
                BodyDiscovery discovery = gameObject.AddComponent<BodyDiscovery>();
                discovery.Construct(_bodies, mutants.Bodies);
                Mutants.Spawned += discovery.Watch;
            }

            if (_world.Doors != null)
            {
                Mutants.Spawned += LetBashDoors;
            }

            if (_world.Doors != null && _pharmacy.IsEnabled)
            {
                _windowDefence = new WindowDefence(_world, context.Config);
                Mutants.Spawned += _windowDefence.LetBreakIn;
            }

            if (_startHouseCutaway != null)
            {
                _guardedRoom = _pharmacy.IsEnabled ? GuardScenarioRooms() : Mutants.GuardHouse(_world.StartHouse);
            }
        }

        // One sentry walks where the bandages are, the other upstairs with the companion.
        private (int floor, int room) GuardScenarioRooms()
        {
            const int FirstFloor = 1;
            int bandageRoom = _pharmacy.Finds.BandageRoomNumber - 1;
            Mutants.GuardRoom(_world.StartHouse, 0, bandageRoom);
            Mutants.GuardRoom(_world.StartHouse, FirstFloor, _pharmacy.CompanionRoomNumber - 1);
            return (0, bandageRoom);
        }

        // In the scenario a mutant felled in silence leaves a body that others find, unless it is carried off and hidden.
        private void LeaveBodies(MutantSettings mutants)
        {
            if (_pharmacy.IsEnabled)
            {
                _bodies = new MutantBodies(mutants.Bodies, new FogSightLine(_world.VisibilityGrid, mutants.EyeHeightMetres));
            }
        }

        private IReadOnlyList<SearchContainer> ContainersAround(ISelectable unit)
        {
            return HouseSearch?.CurrentRoom(unit)?.Containers ?? Array.Empty<SearchContainer>();
        }

        // Everything that makes a noise reports it here; the mutants and the wave view listen.
        private void CreateSoundField(GameConfig config)
        {
            _soundTravel = config.SoundTravel;
            _mutantHearing = config.Mutants;
            _soundSpace = new WorldSoundSpace(_world.VisibilityGrid, config.Mutants.EyeHeightMetres);
            _sounds = new SoundField(new SoundPropagation(_soundSpace, _soundTravel));
        }

        private void ShowSoundWaves(SoundAudience audience)
        {
            _soundWaves = gameObject.AddComponent<SoundWaveView>();
            var echoes = new SoundEchoes(_soundSpace, _soundTravel.EchoKeptFraction);
            _soundWaves.Construct(_sounds, audience, echoes, _soundTravel);
            _world.FogOverlay.DrawOver(_soundWaves.Pass);
            _soundWaves.UseViewedStorey(_world.Houses.HighestViewedFloor);
        }

        private void MakeGunshot(System.Numerics.Vector3 point)
        {
            float radius = _mutantHearing.GunshotRadiusMetres;
            _sounds.MakeLoud(point, radius, radius * _mutantHearing.ObstructedNoiseFraction);
        }

        // Player soldiers, recruits included, walk through shut doors by opening them.
        private void OpenDoorsOnTheWay()
        {
            if (_world.Doors == null)
            {
                return;
            }

            _doorsOnTheWay = new DoorsOnTheWay(
                _world.Doors,
                point => _world.Houses.FloorOf(WorldVectorConversion.ToUnity(point)),
                new NavMeshWalkDistance(NavMesh.AllAreas & ~WindowCrossing.MutantAreaMask & ~WindowCrossing.SoldierAreaMask).Between);
            _doorsOnTheWay.NoiseMade += _sounds.Make;
        }

        private void ShowAlertOver(CombatUnit mutant)
        {
            var alert = new MutantAlertSource(mutant, mutant.GetComponent<MutantWanderer>(), _world.UnitFog);
            _mutantAlerts.Add(alert);
            mutant.Died += () => _mutantAlerts.Remove(alert);
        }

        // A normal match looks as before: there only the pointer shows a mutant's sight.
        private void ShowSightCones(GameConfig config)
        {
            if (!_pharmacy.IsEnabled || !config.SightCones.IsEnabled)
            {
                return;
            }

            SightCones = gameObject.AddComponent<SightConeView>();
            SightCones.Construct(MutantAlerts, _roster.PlayerUnits, config.SightCones);
            SightCones.UseColors(new SightConeColors(config.Hud.Palette));
            SightCones.LeaveOut(IsBelowViewedStorey);
        }

        private bool IsBelowViewedStorey(Vector3 point)
        {
            return IsBelowViewIn(_world.StartHouse, point) || IsBelowViewIn(_world.Pharmacy, point);
        }

        private static bool IsBelowViewIn(StartHouse house, Vector3 point)
        {
            return house != null && house.IsBelowViewAt(point);
        }

        private void LetBashDoors(CombatUnit mutant)
        {
            mutant.gameObject.AddComponent<DoorBreaker>().Construct(_world.Doors, _world.Houses, OnDoorBashed);
        }

        private void OnDoorBashed(System.Numerics.Vector3 point, float noiseMetres)
        {
            _sounds.Make(point, noiseMetres);
            DoorBashed?.Invoke(point);
        }

        // Rival shots the player can't see show as a pulse on the map. Added here so the scene needs no regenerating.
        private void HearRivalGunfire(GameConfig config, CombatRoster roster, IVisibilityQuery playerVisibility)
        {
            _hearing = gameObject.AddComponent<GunfireHearing>();
            _hearing.Construct(config.Sound, roster.PlayerUnits, playerVisibility, new SystemRandomSource());
            gameObject.AddComponent<NoisePulseView>().Construct(_hearing.Map);
        }

        // Copies the first unit of each side under an inactive holder, so the copies never wake up and stay as
        // unconstructed as the scene units were.
        private void CreateRecruitTemplates()
        {
            var holder = new GameObject(TemplateHolderName);
            holder.SetActive(false);
            holder.transform.SetParent(transform, false);
            _playerTemplate = Instantiate(_units[0], holder.transform);
            _playerTemplate.name = _units[0].name;
            _enemyTemplate = Instantiate(_enemies[0], holder.transform);
            _enemyTemplate.name = _enemies[0].name;
            _mutantTemplate = CreateMutantTemplate(holder.transform);
        }

        // A rival soldier copy dressed as a mutant once, while still inactive, so each mutant body is a plain copy.
        private CombatUnit CreateMutantTemplate(Transform holder)
        {
            CombatUnit template = Instantiate(_enemies[0], holder);
            template.name = MutantTemplateName;
            if (_mutantAvatar == null)
            {
                MutantLook.Apply(template.gameObject);
                return template;
            }

            MutantAvatar.Wear(template.gameObject, _mutantAvatar);
            GroundRing.Hide(template.gameObject);
            return template;
        }

        private T Spawn<T>(T template, Vector3 position) where T : Component
        {
            _recruitCount++;
            T unit = Instantiate(template, position, Quaternion.identity);
            unit.name = string.Format(RecruitNameFormat, template.name, _recruitCount);
            return unit;
        }

        private IWayOpener WaysFor(SelectableUnit unit)
        {
            return _windowClimbing == null ? _doorsOnTheWay : _windowDefence.WaysFor(unit, _doorsOnTheWay, _windowClimbing);
        }

        private CombatUnit AddPlayerUnit(CombatRoster roster, SelectableUnit unit)
        {
            ComponentOf<NavMeshAgent>(unit).speed = _playerMoveSpeed;
            unit.Construct();
            CombatUnit combatUnit = ComponentOf<CombatUnit>(unit);
            combatUnit.SetJogSpeedMultiplier(_playerJogSpeed / _playerMoveSpeed);
            roster.AddPlayerUnit(unit, combatUnit, ChildComponentOf<HitEffectView>(unit));
            combatUnit.Combat.UseTargetFilter(_lineOfFire);
            if (_doorsOnTheWay != null)
            {
                unit.UseWayOpener(WaysFor(unit));
            }

            if (_gear != null)
            {
                combatUnit.Combat.Carry(new SurvivorGear(_gear));
                combatUnit.Combat.StrikeNoiseMade += _sounds.Make;
                unit.gameObject.AddComponent<StrikeView>().UseWater(Water);
            }
            else
            {
                combatUnit.EnableHitReactions(RivalReactionCooldown);
            }

            Animate(combatUnit);
            CasualtyCarrier carrier = combatUnit.gameObject.AddComponent<CasualtyCarrier>();
            carrier.Construct(_injuries, roster.PlayerDowned, _playerShelters);
            if (_bodies != null)
            {
                carrier.AlsoHaul(new BodyHaul(_bodies, _bodyCupboards, () => ContainersAround(unit)));
            }

            _carrierByUnit.Add(unit, carrier);
            combatUnit.Died += () => _carrierByUnit.Remove(unit);
            return combatUnit;
        }

        private void Update()
        {
            if (_roster != null)
            {
                _roster.TickFirstAid();
                StealthOrders.Tick(Time.deltaTime);
                DoorActions?.Tick(Time.deltaTime);
                _windowClimbing?.Tick();
                _doorSlamming?.Tick();
                _world.Doors?.Tick(Time.deltaTime);
                HouseSearch?.Tick(Time.deltaTime);
            }
        }

        // Each rival soldier fills the rival's fog of war, so its side only sees what its soldiers see.
        private void AddEnemy(CombatRoster roster, CombatUnit enemy)
        {
            AutonomousUnit autonomous = ComponentOf<AutonomousUnit>(enemy);
            autonomous.Construct();
            roster.AddEnemyUnit(enemy, ChildComponentOf<HitEffectView>(enemy), autonomous.Orders);
            enemy.EnableHitReactions(RivalReactionCooldown);
            enemy.Combat.UseTargetFilter(_lineOfFire);
            enemy.Combat.Fired += _ => _hearing.HearShot(enemy.Position);
            enemy.Combat.Missed += _ => _hearing.HearShot(enemy.Position);
            Animate(enemy);
            VisionSourceComponent vision = enemy.GetComponent<VisionSourceComponent>();
            if (vision == null)
            {
                vision = enemy.gameObject.AddComponent<VisionSourceComponent>();
            }

            vision.Construct(_world.RivalVisibilityGrid, _vision);

            // The rival carries its downed soldiers home by the same rules as the player.
            enemy.gameObject.AddComponent<CasualtyCarrier>().Construct(_injuries, roster.EnemyDowned, _enemyShelters);
        }

        // The avatar outlives the unit for a few seconds as a fallen body.
        private void Animate(CombatUnit unit)
        {
            unit.gameObject.AddComponent<GunshotNoise>().Construct(unit, MakeGunshot);
            UnitAnimationView view = ComponentOf<UnitAnimationView>(unit);
            unit.Combat.Movement.Configure(_stealth);
            view.Construct(unit.Combat);
            view.LimpWhile(() => unit.Vitals.IsAlive && unit.Vitals.Site == InjurySite.Leg);
            unit.gameObject.AddComponent<FootstepNoise>().Construct(unit, _sounds, _soundTravel);
            TuneMovement(ComponentOf<NavMeshAgent>(unit));
            unit.gameObject.AddComponent<TurnBeforeWalking>();
            ArmWithRifle(unit, view);
            DownedPose.Attach(unit, view);
            unit.Downed += () => LeaveGarrison(unit);
            unit.Died += () => FallenBody.Lay(view.Body, _corpseSeconds);
        }

        // A slow-turning agent slides sideways through corners; a snappy start leaves the legs no time to get going.
        // The ways that mutants bash open through windows are not theirs; a soldier only climbs when told to.
        private void TuneMovement(NavMeshAgent agent)
        {
            agent.areaMask &= ~WindowCrossing.MutantAreaMask;
            agent.angularSpeed = _soldierTurnSpeed;
            agent.acceleration = _soldierAcceleration;
        }

        // The rifle sits in the hands and kicks on each shot; the body turns and twists to aim it at the target.
        private void ArmWithRifle(CombatUnit unit, UnitAnimationView view)
        {
            WeaponHold hold = ChildComponentOf<WeaponHold>(unit);
            AimFacing aim = unit.gameObject.AddComponent<AimFacing>();
            aim.Construct(unit.Combat);
            hold.Construct(unit.Combat, aim, view.Actions);
            if (view.Actions != null)
            {
                unit.gameObject.AddComponent<BandageHold>().Construct(view.Actions);
            }

            HitEffectView hitEffect = ChildComponentOf<HitEffectView>(unit);
            hitEffect.UseMuzzle(hold.Muzzle);
            hitEffect.UseImpactDust(_atmosphere.ImpactDust);
            hitEffect.UseWater(Water);
        }

        // A soldier that goes down in a building drops out of its slot onto the street by the door.
        private static void LeaveGarrison(CombatUnit unit)
        {
            GarrisonOccupant occupant = unit.GetComponent<GarrisonOccupant>();
            if (occupant != null)
            {
                occupant.Leave();
            }
        }

        private T ComponentOf<T>(Component owner) where T : Component
        {
            T component = owner.GetComponent<T>();
            if (component == null)
            {
                throw new InvalidOperationException($"{owner.name} has no {typeof(T).Name}.");
            }

            return component;
        }

        private T ChildComponentOf<T>(Component owner) where T : Component
        {
            T component = owner.GetComponentInChildren<T>();
            if (component == null)
            {
                throw new InvalidOperationException($"{owner.name} has no {typeof(T).Name} in its children.");
            }

            return component;
        }

        private void RequireInstalled()
        {
            if (_roster == null)
            {
                throw new InvalidOperationException($"Run {nameof(CombatInstaller)}.{nameof(Install)} first.");
            }
        }

        // The match opens with the starting characters inside the start house. AI vs AI skips the opening, so its
        // soldiers start at the entry as before. Runs before the units are constructed, so they snap onto the
        // house's floor when they join the NavMesh.
        private void OpenInStartHouse(GameConfig config)
        {
            StartHouse house = _world.StartHouse;
            if (house == null || config.AiVsAi.IsEnabled)
            {
                return;
            }

            var characters = new List<Transform>();
            foreach (SelectableUnit unit in _units)
            {
                characters.Add(unit.transform);
            }

            var opening = new StartHouseOpening(house);
            _cameraRig.FocusOn(opening.PlaceCharacters(characters), config.CameraLimits.StartHeightMetres);
            foreach (StartHouse walkable in _world.Houses.All)
            {
                StartHouseCutaway cutaway = new StartHouseOpening(walkable).OpenUp(config.StartHouseLook, _camera.transform);
                cutaway.Pin(config.PhotoTour.StartHouseView);
                _cutaways.Add(cutaway);
            }

            _startHouseCutaway = _cutaways[0];
        }

        // Every player soldier, recruits included, opens the start house up when inside it.
        private void WatchStartHouse(CombatRoster roster, GameContext context)
        {
            if (_startHouseCutaway != null)
            {
                foreach (StartHouseCutaway cutaway in _cutaways)
                {
                    cutaway.Watch(roster.PlayerUnits);
                }

                System.Numerics.Vector3 start = roster.PlayerUnits[0].Position;
                _world.VisibilityGrid.Interior.StartInRoom(new WorldPoint(start.X, start.Y, start.Z));
                LightStartHouse(roster, context);
                gameObject.AddComponent<StartFogLog>().Construct(_world.FogOverlay, _units[0].transform, _cameraRig);
            }
        }

        // The scenario's dark houses have flashlights; any other match has the lantern over the soldier.
        private void LightStartHouse(CombatRoster roster, GameContext context)
        {
            if (!_pharmacy.IsEnabled)
            {
                gameObject.AddComponent<RoomLantern>().Construct(context.Lighting, _world.StartHouse, roster.PlayerUnits, _camera.transform);
                return;
            }

            _houseLights = new HouseLights(transform, context.Lighting, _world.Houses, roster.PlayerUnits)
                .WithShade(context.Config.StartHouseLook, _world.Doors);
        }

        private void InstallRoomSearch(GameConfig config)
        {
            if (_startHouseCutaway == null)
            {
                return;
            }

            _houseRooms = new HouseRooms(_world.Houses, config.Interiors.FloorNames);
            OpeningInterior = _houseRooms.InteriorOf(_world.StartHouse);
            HouseSearch = new HouseSearch(config.Capture, new SystemRandomSource())
                .Stock(OpeningInterior, config.StartHouse, HouseRooms.PointsIn(_world.StartHouse))
                .RevealingAfter(new OpeningTiming(config.StartHouse));
            HideSupplies();
            HouseSearch.WithPlanks(config.Doors);
            PlaceWoodPile(config);
            StockPharmacy();
            HouseSearch.Watch(_roster.CombatByUnit, OccupiedRoom, _world.Wallet);
            HouseSearch.NoiseMade += _sounds.Make;
            ImportantFinds = new[] { ImportantFindNotice.OfKnife(HouseSearch), ImportantFindNotice.OfMedicine(HouseSearch) };
            var doorways = new DoorwayOccupancy(new[] { _roster.PlayerUnits, _roster.EnemyUnits, LiveMutants });
            DoorActions = new DoorActions(_world.Doors, _roster.CombatByUnit).WithDoorwayCheck(doorways.IsOccupied).WithForcingBy(IsStrongEnoughToForce);
            DoorActions.NoiseMade += _sounds.Make;
            _doorSlamming = new DoorSlamming(DoorActions, config.Doors);
            InstallHouseInteractions(config);
            _selectionController.Selection.Replace(new[] { _units[0] });
        }

        private void StockPharmacy()
        {
            StartHouse pharmacy = _world.Pharmacy;
            if (pharmacy == null)
            {
                return;
            }

            WalkableInterior interior = _houseRooms.InteriorOf(pharmacy);
            HouseSearch.AlsoStock(interior, _pharmacy.Building.Stock, HouseRooms.ContainersIn(pharmacy));
            PharmacyRooms = new PharmacyRooms(pharmacy.Layout, HouseSearch.GroundRoomsOf(interior), _world.Doors);
            PharmacyRooms.LockAway(HouseSearch, _pharmacy.Storeroom);
            foreach (HiddenFind find in _pharmacy.HiddenFinds)
            {
                HouseSearch.WithHidden(find.IsInPharmacy ? interior : OpeningInterior, find);
            }
        }

        private void HideSupplies()
        {
            if (!_pharmacy.IsEnabled)
            {
                HouseSearch.WithSupplies();
                return;
            }

            HouseSearch.WithFixedFinds(_pharmacy.Finds)
                .WithForcingBy(IsStrongEnoughToForce);
        }

        // In the scenario a wounded soldier can't force locks.
        private bool IsStrongEnoughToForce(ISelectable unit)
        {
            return !_pharmacy.IsEnabled || _roster.VitalsByUnit.TryGetValue(unit, out SoldierVitals vitals) && !vitals.IsWounded;
        }

        // The guarded room holds a pile of planks, so fortifying the front door is possible early.
        private void PlaceWoodPile(GameConfig config)
        {
            if (_guardedRoom.HasValue)
            {
                HouseSearch.WithWoodPile(_guardedRoom.Value.floor, _guardedRoom.Value.room, config.Doors.WoodPilePlanks);
                return;
            }

            var rooms = new HousePatrols(_world.StartHouse, config.Mutants.HousePatrolMetres, new SystemRandomSource());
            if (rooms.TryChooseRoute(out var route))
            {
                HouseSearch.WithWoodPile(route.floor, route.room, config.Doors.WoodPilePlanks);
            }
        }

        private void InstallHouseInteractions(GameConfig config)
        {
            WalkableHouses houses = _world.Houses;
            UnitSelection selection = _selectionController.Selection;
            RoomSearchMenu = new RoomSearchMenu(selection, HouseSearch)
                .WithSight(point => houses.IsOnViewedFloor(WorldVectorConversion.ToUnity(point)) && IsInSight(point));
            var peeking = new Peeking(DoorActions, config.Doors, _world.VisibilityGrid);
            foreach (StartHouseCutaway cutaway in _cutaways)
            {
                cutaway.WatchPeeking(peeking);
            }

            var peekPlaces = new HousePeekPlaces(houses, _world.Doors, Windows);
            PeekMenu = new PeekMenu(selection, peeking, peekPlaces.Places)
                .WithSight(place => peekPlaces.IsOnViewedFloor(place) && place.IsSeen(IsInSight));
            _doorMenu = new DoorMenu(selection, _world.Doors, DoorActions)
                .WithSight(door => houses.IsOnViewedFloor(door) && door.Spot.IsSeen(IsInSight))
                .WithPeeking(PeekMenu)
                .WithSlamming(_doorSlamming, () => Mutants.IsAnyHunting);
            if (config.PhotoTour.IsRequested)
            {
                LogContainers();
            }

            var spots = new List<InteractionSpot>();
            foreach (StartHouse house in houses.All)
            {
                RoomSearchMenu.WithDirections(_houseRooms.InteriorOf(house), HouseRooms.PointsIn(house));
                spots.AddRange(new InteractionSpots(house, config.StartHouseLook)
                    .AddDoors(_doorMenu)
                    .AddContainers(RoomSearchMenu, HouseSearch, ShowSearching(house, config))
                    .All);
            }

            spots.AddRange(peekPlaces.CornerSpots(PeekMenu));
            HouseInteractions = new HouseInteractions(spots, config.Highlight.PointerPaddingMetres);
            if (_windowDefence != null)
            {
                UseWindows(config.Doors, peekPlaces);
            }

            if (_houseLights != null)
            {
                _houseLights.WatchPeeking(peeking);
                LetLightBeNoticed(peeking, config);
                LayFlashlight();
                foreach (SearchContainer find in HouseSearch.Rooms.SelectMany(room => room.Containers).Where(item => item.IsInPlainSight))
                {
                    _houseLights.GlowOver(find);
                }
            }

            // The cutaway hides every floor above the viewed one; ground the player can't see is not a destination.
            _moveOrderController.UseDestinationFilter(point => houses.FloorOf(point) <= houses.ViewedFloorAt(point));
        }

        // Climbing takes as much strength as forcing a lock.
        private void UseWindows(DoorSettings doors, HousePeekPlaces peekPlaces)
        {
            UnitSelection selection = _selectionController.Selection;
            _windowClimbing = _windowDefence.LetClimb(DoorActions).WithFitnessCheck(IsStrongEnoughToForce);
            _windowClimbing.NoiseMade += _sounds.Make;
            var menu = new WindowMenu(selection, new BarricadeMenu(selection, doors, DoorActions), _windowClimbing, PeekMenu);
            _windowDefence.ShowOn(HouseInteractions, menu, peekPlaces, (selection, IsInSight));

            // The first soldiers were there before the windows.
            foreach (SelectableUnit unit in _roster.CombatByUnit.Keys.OfType<SelectableUnit>())
            {
                unit.UseWayOpener(WaysFor(unit));
            }
        }

        private void LetLightBeNoticed(Peeking peeking, GameConfig config)
        {
            FlashlightGlare glare = gameObject.AddComponent<FlashlightGlare>();
            glare.Construct(_pharmacy.Flashlight, new FogSightLine(_world.VisibilityGrid, config.Mutants.EyeHeightMetres), _world.Houses, peeking);
            glare.Between(_roster.PlayerUnits, LiveMutants, FlashlightLight.Default.Beam.ConeDegrees);
        }

        private void LayFlashlight()
        {
            FloorFlashlightView lying = _houseLights.LayFlashlight(_world.StartHouse, _units[0].transform.position);
            lying.Flashlight.Taken += () => HouseSearch.Announce(new FoundItem(FoundKind.Flashlight, 1));
            var interaction = new FlashlightInteraction(lying.Flashlight, _selectionController.Selection, _roster.CombatByUnit, IsInSight);
            HouseInteractions.Add(InteractionSpot.OnModel(interaction, lying.Look));
        }

        /// <summary>Whether the player sees this point now.</summary>
        public bool IsInSight(System.Numerics.Vector3 point)
        {
            return _world.VisibilityGrid.IsVisible(new WorldPoint(point.X, point.Y, point.Z));
        }

        private SearchViews ShowSearching(StartHouse house, GameConfig config)
        {
            SearchViews views = new SearchViews(house, _world.City.Furniture, house.Settings, config.StartHouseLook)
                .WithFinds(_world.City.RoomProps)
                .Watch(HouseSearch);
            if (config.PhotoTour.IsStartHouseOpened)
            {
                views.ShowAllOpen();
            }

            return views;
        }

        // So a tour file can aim its shots at the furniture.
        private void LogContainers()
        {
            foreach (RoomSearch room in HouseSearch.Rooms)
            {
                foreach (SearchContainer item in room.Containers)
                {
                    string kind = item.IsPack ? "Pack" : item.IsCupboard ? "Cupboard" : "Chest";
                    string house = IsInStartHouse(WorldVectorConversion.ToUnity(item.Centre)) ? "Start house" : "Pharmacy";
                    Debug.Log($"[PhotoTour] {house} {room.Floor.Name}, room {room.Number} {kind} at x {item.Centre.X:0.00}, z {item.Centre.Z:0.00}");
                }
            }
        }

        private InteriorRoom OccupiedRoom(ISelectable unit)
        {
            if (!_roster.VitalsByUnit.TryGetValue(unit, out SoldierVitals vitals) || !vitals.IsAlive)
            {
                return null;
            }

            return _houseRooms.RoomAt(WorldVectorConversion.ToUnity(unit.Position));
        }

        // Added at runtime on the rig's camera, so no scene change is needed.
        private void EndViewAtTheFog()
        {
            _cameraRig.gameObject.AddComponent<FogHorizonView>().Construct(_world.ShownFog, _soundWaves);
        }

        private void InstallViewFittedShadows(ShadowFitSettings settings, GraphicsOptions graphics)
        {
            if (_cameraRig.GetComponent<UnityEngine.Camera>() == null)
            {
                throw new InvalidOperationException($"{nameof(RtsCameraRig)} needs a Camera on the same object for view-fitted shadows.");
            }

            _cameraRig.gameObject.AddComponent<ViewFittedShadows>().Construct(settings, graphics);
        }

        // Only when the exe was started for a look review (-photoTour); it quits the game when done.
        private void InstallPhotoTour(PhotoTourSettings settings)
        {
            if (!settings.IsRequested)
            {
                return;
            }

            if (settings.IsFogLifted)
            {
                _world.VisibilityGrid.DisableFog();
            }

            foreach (TourVisionPoint point in settings.VisionPoints)
            {
                _world.VisibilityGrid.Register(new StaticVisionSource(new WorldPoint(point.EastMetres, point.NorthMetres), point.RadiusMetres));
            }

            _cameraRig.gameObject.AddComponent<PhotoTour>().Construct(settings, _cameraRig, _world.CityLayout);
        }

        private void ValidateReferences()
        {
            RequireAssigned(_world, nameof(WorldInstaller));
            RequireAssigned(_cameraRig, nameof(RtsCameraRig));
            RequireAssigned(_cameraSettings, nameof(CameraSettings));
            RequireAssigned(_camera, nameof(UnityEngine.Camera));
            RequireAssigned(_atmosphere, nameof(AtmosphereInstaller));
            RequireAssigned(_selectionController, nameof(SelectionController));
            RequireAssigned(_selectionBoxView, nameof(SelectionBoxView));
            RequireAssigned(_moveOrderController, nameof(MoveOrderController));
            RequireAssigned(_formationLabelView, nameof(FormationLabelView));
            RequireAssigned(_stanceController, nameof(StanceController));
            RequireNoEmptySlots(_units, "unit");
            RequireNoEmptySlots(_enemies, "enemy");
            if (_units.Length == 0 || _enemies.Length == 0)
            {
                throw new InvalidOperationException($"{nameof(CombatInstaller)} on '{name}' needs at least one unit per side to recruit from.");
            }

            if (_world.RivalVisibilityGrid == null)
            {
                throw new InvalidOperationException($"List {nameof(WorldInstaller)} before {nameof(CombatInstaller)}.");
            }
        }

        private void RequireNoEmptySlots(UnityEngine.Object[] slots, string slotName)
        {
            if (slots == null)
            {
                throw new InvalidOperationException($"{nameof(CombatInstaller)} on '{name}' has no {slotName} list.");
            }

            for (int index = 0; index < slots.Length; index++)
            {
                if (slots[index] == null)
                {
                    throw new InvalidOperationException($"{nameof(CombatInstaller)} on '{name}' has an empty {slotName} slot at index {index}.");
                }
            }
        }

        private void RequireAssigned(UnityEngine.Object reference, string typeName)
        {
            if (reference == null)
            {
                throw new InvalidOperationException($"{nameof(CombatInstaller)} on '{name}' has no {typeName} assigned.");
            }
        }
    }
}
