using System;
using System.Collections.Generic;
using Stilargo.Core.Capture;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Stances;
using Stilargo.Core.Fog;
using Stilargo.Core.Fortification;
using Stilargo.Core.Injuries;
using Stilargo.Core.Hud;
using Stilargo.Core.Interiors;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Mutants;
using Stilargo.Core.Rendering;
using Stilargo.Core.City;
using Stilargo.Core.Selection;
using Stilargo.Core.Soldiers;
using Stilargo.Core.Sound;
using Stilargo.Gameplay.Animation;
using Stilargo.Gameplay.CameraControl;
using Stilargo.Gameplay.Combat;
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
        private CombatRoster _roster;
        private GearSettings _gear;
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
        private readonly Dictionary<ISelectable, ICasualtyCarrier> _carrierByUnit = new Dictionary<ISelectable, ICasualtyCarrier>();

        public SelectionController SelectionController => _selectionController;

        public HouseSearch HouseSearch { get; private set; }

        /// <summary>The start house's doors; null when the match has none (AI vs AI).</summary>
        public HouseDoors Doors => _world.Doors;

        /// <summary>A mutant's blow on a shut door, once per bash interval.</summary>
        public event Action<System.Numerics.Vector3> DoorBashed;

        /// <summary>Opening, closing and barricading the start house's doors; null without the opening (AI vs AI).</summary>
        public DoorActions DoorActions { get; private set; }

        public WalkableInterior OpeningInterior { get; private set; }

        /// <summary>What the player can do in the start house's rooms; null without the opening.</summary>
        public RoomSearchMenu RoomSearchMenu { get; private set; }

        /// <summary>The start house's doors and containers as things to point at and click; null without the opening.</summary>
        public HouseInteractions HouseInteractions { get; private set; }

        public UnityEngine.Camera Camera => _camera;

        /// <summary>Whether a point lies in a building that can be walked into.</summary>
        public bool IsIndoors(Vector3 point) => _world.StartHouse != null && _world.StartHouse.Frame.Contains(point);

        public RtsCameraRig CameraRig => _cameraRig;

        /// <summary>Every noise that matters to the game; null until <see cref="Install"/> has run.</summary>
        public SoundField Sounds => _sounds;

        /// <summary>The waves on the floor, which last as long as the recordings they are told about.</summary>
        public SoundWaveView SoundWaves => _soundWaves;

        /// <summary>Where the player listens from: the middle of the view, on the storey being looked at.</summary>
        public Vector3 EarPoint()
        {
            Vector3 focus = _cameraRig.FocusPoint;
            if (IsIndoors(focus))
            {
                focus.y = _soundSpace.HeightOf(Math.Max(0, _world.StartHouse.ViewedFloor));
            }

            return focus;
        }

        /// <summary>How the player hears sounds up to <paramref name="rangeMetres"/> away. Call after <see cref="Install"/>.</summary>
        public PlayerEars CreateEars(float rangeMetres)
        {
            RequireInstalled();
            return new PlayerEars(new SoundPropagation(_soundSpace, _soundTravel), () => WorldVectorConversion.ToNumerics(EarPoint()), () => Time.time, rangeMetres);
        }

        /// <summary>The player's soldiers as placed at the start, including ones that have since died.</summary>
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
            InstallViewFittedShadows(context.Config.Shadows);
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
            _lineOfFire = new LineOfFireFilter(new FogSightLine(_world.VisibilityGrid, VisionSettings.DefaultEyeHeightMetres));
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

                _playerUnits.Add(startingUnit);
            }

            HearRivalGunfire(context.Config, roster, playerVisibility);
            ShowSoundWaves(new SoundAudience(playerVisibility, roster.PlayerUnits));

            foreach (CombatUnit enemy in _enemies)
            {
                GroundRing.Hide(enemy.gameObject);
                AddEnemy(roster, enemy);
            }

            _roster = roster;
            WatchStartHouse(roster, context.Lighting);

            _selectionController.Construct(context.PlayerInput, _camera, roster.SelectableUnits);
            roster.AttachSelection(_selectionController.Selection);
            _selectionBoxView.Construct(_selectionController.Drag);
            _moveOrderController.Construct(context.PlayerInput, _camera, _selectionController.Selection);
            gameObject.AddComponent<OrderMarkerView>().Construct(_moveOrderController);
            _formationLabelView.Construct(_moveOrderController);

            SelectionStance = new SelectionStance(stances, roster.CombatByUnit);
            _stanceController.Construct(context.PlayerInput, _selectionController.Selection, SelectionStance);
            ReleaseMutants(context);
            InstallRoomSearch(context.Config);
            StealthOrders = new StealthOrders(_selectionController.Selection, roster.CombatByUnit, _stealth);
            StealthOrders.Watch(LiveMutants, _world.VisibilityGrid);
            StealthOrders.NoiseMade += _sounds.Make;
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
                peeking.Construct(context.PlayerInput, _cameraRig, _doorMenu);
                peeking.UsePointer(HouseInteractions);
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
            if (_world.Doors != null)
            {
                Mutants.Spawned += LetBashDoors;
            }

            if (_startHouseCutaway != null)
            {
                _guardedRoom = Mutants.GuardHouse(_world.StartHouse);
            }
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
            if (_world.StartHouse != null)
            {
                _soundWaves.UseViewedStorey(() => _world.StartHouse.ViewedFloor);
            }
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

            StartHouseFrame frame = _world.StartHouse.Frame;
            _doorsOnTheWay = new DoorsOnTheWay(
                _world.Doors,
                point => frame.FloorOf(WorldVectorConversion.ToUnity(point)),
                new NavMeshWalkDistance().Between);
            _doorsOnTheWay.NoiseMade += _sounds.Make;
        }

        private void ShowAlertOver(CombatUnit mutant)
        {
            var alert = new MutantAlertSource(mutant, mutant.GetComponent<MutantWanderer>(), _world.UnitFog);
            _mutantAlerts.Add(alert);
            mutant.Died += () => _mutantAlerts.Remove(alert);
        }

        private void LetBashDoors(CombatUnit mutant)
        {
            mutant.gameObject.AddComponent<DoorBreaker>().Construct(_world.Doors, _world.StartHouse.Frame, OnDoorBashed);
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
                unit.UseWayOpener(_doorsOnTheWay);
            }

            if (_gear != null)
            {
                combatUnit.Combat.Carry(new SurvivorGear(_gear));
                combatUnit.Combat.StrikeNoiseMade += _sounds.Make;
                unit.gameObject.AddComponent<StrikeView>();
            }
            else
            {
                combatUnit.EnableHitReactions(RivalReactionCooldown);
            }

            Animate(combatUnit);
            CasualtyCarrier carrier = combatUnit.gameObject.AddComponent<CasualtyCarrier>();
            carrier.Construct(_injuries, roster.PlayerDowned, _playerShelters);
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
            unit.gameObject.AddComponent<FootstepNoise>().Construct(unit, _sounds, _soundTravel);
            TuneMovement(ComponentOf<NavMeshAgent>(unit));
            unit.gameObject.AddComponent<TurnBeforeWalking>();
            ArmWithRifle(unit, view);
            DownedPose.Attach(unit, view);
            unit.Downed += () => LeaveGarrison(unit);
            unit.Died += () => FallenBody.Lay(view.Body, _corpseSeconds);
        }

        // A slow-turning agent slides sideways through corners; a snappy start leaves the legs no time to get going.
        private void TuneMovement(NavMeshAgent agent)
        {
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
            HitEffectView hitEffect = ChildComponentOf<HitEffectView>(unit);
            hitEffect.UseMuzzle(hold.Muzzle);
            hitEffect.UseImpactDust(_atmosphere.ImpactDust);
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
            _startHouseCutaway = opening.OpenUp(config.StartHouseLook, _camera.transform);
            _startHouseCutaway.Pin(config.PhotoTour.StartHouseView);
        }

        // Every player soldier, recruits included, opens the start house up when inside it.
        private void WatchStartHouse(CombatRoster roster, LightingOptions lighting)
        {
            if (_startHouseCutaway != null)
            {
                _startHouseCutaway.Watch(roster.PlayerUnits);
                System.Numerics.Vector3 start = roster.PlayerUnits[0].Position;
                _world.VisibilityGrid.Interior.StartInRoom(new WorldPoint(start.X, start.Y, start.Z));
                gameObject.AddComponent<RoomLantern>().Construct(lighting, _world.StartHouse, roster.PlayerUnits, _camera.transform);
                gameObject.AddComponent<StartFogLog>().Construct(_world.FogOverlay, _units[0].transform, _cameraRig);
            }
        }

        private void InstallRoomSearch(GameConfig config)
        {
            if (_startHouseCutaway == null)
            {
                return;
            }

            OpeningInterior = new WalkableInterior(_world.StartHouse.Layout, config.Interiors.FloorNames);
            HouseSearch = new HouseSearch(config.Capture, new SystemRandomSource())
                .Stock(OpeningInterior, config.StartHouse, (cell, level) => WorldVectorConversion.ToNumerics(_world.StartHouse.Frame.CellCentre(cell, level)))
                .WithSupplies()
                .WithPlanks(config.Doors)
                .RevealingAfter(new OpeningTiming(config.StartHouse));
            PlaceWoodPile(config);
            HouseSearch.Watch(_roster.CombatByUnit, OccupiedRoom, _world.Wallet);
            HouseSearch.NoiseMade += _sounds.Make;
            var doorways = new DoorwayOccupancy(new[] { _roster.PlayerUnits, _roster.EnemyUnits, LiveMutants });
            DoorActions = new DoorActions(_world.Doors, _roster.CombatByUnit).WithDoorwayCheck(doorways.IsOccupied);
            DoorActions.NoiseMade += _sounds.Make;
            _doorSlamming = new DoorSlamming(DoorActions, config.Doors);
            InstallHouseInteractions(config, ShowSearching(config));
            _selectionController.Selection.Replace(new[] { _units[0] });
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

        private void InstallHouseInteractions(GameConfig config, SearchViews views)
        {
            StartHouse house = _world.StartHouse;
            UnitSelection selection = _selectionController.Selection;
            RoomSearchMenu = new RoomSearchMenu(selection, HouseSearch)
                .WithDirections(OpeningInterior, (cell, level) => WorldVectorConversion.ToNumerics(house.Frame.CellCentre(cell, level)))
                .WithSight(point => house.ViewedFloor == house.Frame.FloorOf(WorldVectorConversion.ToUnity(point)) && IsInSight(point));
            var peeking = new DoorPeeking(DoorActions, config.Doors, _world.VisibilityGrid);
            _startHouseCutaway.WatchPeeking(peeking);
            _doorMenu = new DoorMenu(selection, _world.Doors, DoorActions)
                .WithSight(door => door.Floor == Math.Max(0, house.ViewedFloor) && door.Spot.IsSeen(IsInSight))
                .WithPeeking(peeking)
                .WithSlamming(_doorSlamming, () => Mutants.IsAnyHunting);
            IReadOnlyList<InteractionSpot> spots = new InteractionSpots(house, config.StartHouseLook)
                .AddDoors(_doorMenu)
                .AddContainers(RoomSearchMenu, HouseSearch, views)
                .All;
            HouseInteractions = new HouseInteractions(spots, config.Highlight.PointerPaddingMetres);
            _moveOrderController.UseDestinationFilter(point => IsOnShownFloor(house, point));
        }

        // The cutaway hides every floor above the viewed one; ground the player can't see is not a destination.
        private static bool IsOnShownFloor(StartHouse house, Vector3 point)
        {
            return !house.Frame.Contains(point) || house.Frame.FloorOf(point) <= Math.Max(0, house.ViewedFloor);
        }

        private bool IsInSight(System.Numerics.Vector3 point)
        {
            return _world.VisibilityGrid.IsVisible(new WorldPoint(point.X, point.Y, point.Z));
        }

        private SearchViews ShowSearching(GameConfig config)
        {
            SearchViews views = new SearchViews(_world.StartHouse, _world.City.Furniture, config.StartHouse, config.StartHouseLook)
                .WithFinds(_world.City.RoomProps)
                .Watch(HouseSearch);
            if (config.PhotoTour.IsRequested)
            {
                LogContainers();
            }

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
                    Debug.Log($"[PhotoTour] Start house {room.Floor.Name}, room {room.Number} {kind} at x {item.Centre.X:0.00}, z {item.Centre.Z:0.00}");
                }
            }
        }

        private InteriorRoom OccupiedRoom(ISelectable unit)
        {
            if (!_roster.VitalsByUnit.TryGetValue(unit, out SoldierVitals vitals) || !vitals.IsAlive)
            {
                return null;
            }

            Vector3 point = WorldVectorConversion.ToUnity(unit.Position);
            StartHouseFrame frame = _world.StartHouse.Frame;
            return OpeningInterior.RoomAt(frame.FloorOf(point), frame.CellOf(point));
        }

        // Added at runtime on the rig's camera, so no scene change is needed.
        private void InstallViewFittedShadows(ShadowFitSettings settings)
        {
            if (_cameraRig.GetComponent<UnityEngine.Camera>() == null)
            {
                throw new InvalidOperationException($"{nameof(RtsCameraRig)} needs a Camera on the same object for view-fitted shadows.");
            }

            _cameraRig.gameObject.AddComponent<ViewFittedShadows>().Construct(settings);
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
