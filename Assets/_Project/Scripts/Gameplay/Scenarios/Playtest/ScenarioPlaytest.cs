using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Capture;
using Stilargo.Core.City.CanalTown;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Stances;
using Stilargo.Core.Hud;
using Stilargo.Core.Interiors.BreakIns;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Scenarios;
using Stilargo.Gameplay.City;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Composition;
using Stilargo.Gameplay.Interiors;
using Stilargo.Gameplay.Mutants;
using Stilargo.Gameplay.Units;
using Stilargo.Gameplay.World;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Scenarios.Playtest
{
    /// <summary>
    /// Plays the Pharmacy scenario from start to end with the same clicks and orders as a player, and logs how each step
    /// went. A test tool: it only exists when the exe is started with <c>-playtest</c>, and quits when it is done.
    /// </summary>
    public sealed class ScenarioPlaytest : MonoBehaviour
    {
        private const float WarmupSeconds = 4f;
        private const float LongestRunSeconds = 360f;
        private const float DoorAtHandMetres = 4f;
        private const float RetrySeconds = 0.6f;
        private const float NearMetres = 1.2f;
        private const float SettleSeconds = 1.2f;
        private const float StepSeconds = 0.02f;
        private const float SlowSpeed = 0.6f;
        private const float ClimbPictureSeconds = 0.22f;
        private const float BoatPictureSeconds = 0.7f;
        private const float WatchHeightMetres = 15f;
        private const float StartFromBoatMetres = 12f;
        private const float LongestSquadCrossingSeconds = 50f;
        private const float FindBoatSeconds = 15f;
        private const float LongestDetourSeconds = 40f;
        private const float CloseHeightMetres = 5f;
        private const float HuntersNearMetres = 9f;

        // A unit's own position is a metre above its feet.
        private const float FeetBelowMetres = 1f;
        private const float StoreyToleranceMetres = 2f;
        private const float FlightSeconds = 3f;
        private const float OutdoorFlightMetres = 14f;
        private const float HunterClearanceMetres = 2.5f;
        private const float EvasionGraceSeconds = 0.5f;
        private const float LureSeconds = 0.8f;
        private const int LureAttempts = 5;
        private const float CameraHeightMetres = 14f;
        private const int LimpPictures = 4;
        private const int MeasuredFrames = 3;
        private const float NoticeableSeconds = 0.012f;
        private const int Uncapped = -1;
        private const int ErrorExitCode = 1;

        private PlaytestSettings _settings;
        private WorldInstaller _world;
        private CombatInstaller _combat;
        private PharmacyScenario _scenario;
        private PlaytestLog _log;
        private CombatUnit _soldier;
        private SelectableUnit _unit;

        private SurvivorGear Gear => _soldier.Combat.Gear;

        private bool IsIdle => _unit.Orders.IsIdle;

        private Vector3 Position => _soldier.transform.position;

        public void Construct(PlaytestSettings settings, WorldInstaller world, CombatInstaller combat, PharmacyScenario scenario)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _world = world != null ? world : throw new ArgumentNullException(nameof(world));
            _combat = combat != null ? combat : throw new ArgumentNullException(nameof(combat));
            _scenario = scenario != null ? scenario : throw new ArgumentNullException(nameof(scenario));
            _log = new PlaytestLog(settings.OutputFolder, scenario);

            // It runs unattended; without this the player pauses whenever its window loses focus.
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = Uncapped;
            StartCoroutine(Play());
        }

        private void Update()
        {
            if (_soldier == null)
            {
                return;
            }

            KeepChosen();
            _log.Look();
            _log.Follow(_combat.StealthOrders.IsHintNews ? _combat.StealthOrders.Hint : string.Empty, _combat.Mutants.IsAnyHuntingWithin(HuntersNearMetres, Position));
            StrikeBack();
            ReadNotices();

            // A stall must not keep the exe open for ever.
            if (Time.realtimeSinceStartup > LongestRunSeconds)
            {
                _log.Write($"GAVE UP after {LongestRunSeconds:0} s, stuck at {Position}, goal '{_scenario.Report.GoalText}'");
                Application.Quit(ErrorExitCode);
                enabled = false;
            }
        }

        // A popup stops the game until it is closed; it stays long enough for a picture.
        private void ReadNotices()
        {
            ImportantFindNotice open = _combat.ImportantFinds.FirstOrDefault(notice => notice.IsOpen);
            if (open == null || _isReading)
            {
                return;
            }

            _isReading = true;
            StartCoroutine(Read(open));
        }

        private IEnumerator Read(ImportantFindNotice notice)
        {
            yield return new WaitForSecondsRealtime(SettleSeconds);
            yield return new WaitForEndOfFrame();
            _log.Picture($"popup_{notice.Kind.ToString().ToLowerInvariant()}");
            yield return null;
            yield return null;
            notice.Dismiss();
            _isReading = false;
        }

        // Another script sets the game's own speed every frame, so this comes after it. A stopped game stays stopped.
        private void LateUpdate()
        {
            if (_soldier != null && Time.timeScale > 0f)
            {
                Time.timeScale = _isSlow ? SlowSpeed : _settings.Speed;

                // As many physics steps per real second as in a normal game, or they eat up every frame.
                Time.fixedDeltaTime = StepSeconds * _settings.Speed;
            }
        }

        // A real click in the window deselects the soldier, and then every menu does nothing.
        private void KeepChosen()
        {
            if (_soldier.IsAlive && !_combat.SelectionController.Selection.Contains(_unit))
            {
                _log.Write("lost the selection, chose the soldier again");
                Choose(_unit);
            }
        }

        // What a player does with a mutant that is on to them and within reach.
        private void StrikeBack()
        {
            if (Time.time >= _nextStrike && _combat.GearMenu.CanStrike && _combat.Mutants.IsAnyHunting)
            {
                _combat.GearMenu.Strike();
                _nextStrike = Time.time + RetrySeconds;
            }
        }

        private IEnumerator Play()
        {
            yield return new WaitForSecondsRealtime(WarmupSeconds);
            _soldier = _combat.LivePlayerUnits.OfType<CombatUnit>().First(soldier => soldier.IsAlive);
            _unit = _soldier.GetComponent<SelectableUnit>();
            _log.Watch(_soldier);
            _isStubborn = _settings.DamageShare < 1f;
            Choose(_unit);
            foreach (Func<IEnumerator> act in Acts())
            {
                if (!_scenario.Run.IsDecided)
                {
                    yield return act();
                }
            }

            _log.Write($"DONE ending {_scenario.Run.Ending}, {_log.Failures} steps failed, {_log.Hits} hits taken, health {_soldier.HealthFraction:P0}");
            yield return Shoot("end");
            Application.Quit(_log.Failures == 0 ? 0 : ErrorExitCode);
        }

        private IEnumerable<Func<IEnumerator>> Acts()
        {
            switch (_settings.Part)
            {
                case PlaytestPart.FirstAct:
                    return new Func<IEnumerator>[] { DarkHouse };
                case PlaytestPart.Crossing:
                    return new Func<IEnumerator>[] { ThereAndBack };
                case PlaytestPart.SquadCrossing:
                    return new Func<IEnumerator>[] { SquadThereAndBack };
                default:
                    return new Func<IEnumerator>[] { DarkHouse, SafeHouse, Pharmacy, HomeAndHold };
            }
        }

        private IEnumerator SquadThereAndBack()
        {
            CanalFerry boat = _world.City.Ferry;
            StandInlandOf(boat);
            Vector3 landing = boat.Landing(boat.BankOf(_soldier.Position)).ToUnity();
            BoatInteraction click = _combat.HouseInteractions.Spots.Select(spot => spot.Interaction).OfType<BoatInteraction>().First();
            yield return Do("find the boat", FindBoatSeconds, () => Walk(landing), () => click.IsAvailable);
            var squad = new List<SelectableUnit> { _unit, RecruitBeside() };
            yield return SquadAcross(boat, squad);
            squad.Add(RecruitBeside());
            yield return SquadAcross(boat, squad);
        }

        private SelectableUnit RecruitBeside()
        {
            return _combat.RecruitPlayerUnit(_combat.Mutants.GroundNear(Position + (Vector3.right * NearMetres)));
        }

        // One click for everyone, as a player gives it: whoever gets stuck stays stuck.
        private IEnumerator SquadAcross(CanalFerry boat, IReadOnlyList<SelectableUnit> squad)
        {
            CanalBank from = boat.BankOf(_soldier.Position);
            _combat.SelectionController.Selection.Replace(squad);
            Click<BoatInteraction>(_ => true);
            StartCoroutine(PictureCrossing(boat));
            float start = Time.time;
            bool isAcross = false;
            while (!isAcross && Time.time - start < LongestSquadCrossingSeconds)
            {
                yield return null;
                isAcross = !boat.IsSailing && squad.All(unit => boat.BankOf(unit.Position) != from);
            }

            _log.Step($"row {squad.Count} soldiers across together", isAcross, Time.time - start);
            foreach (SelectableUnit unit in squad)
            {
                _log.Write($"{unit.name} at {unit.transform.position}, idle {unit.Orders.IsIdle}, on the boat's way {unit.GetComponent<NavMeshAgent>().isOnOffMeshLink}");
            }

            yield return Shoot("squad");
        }

        private void StandInlandOf(CanalFerry boat)
        {
            Vector3 landing = boat.Landing(boat.BankOf(_soldier.Position)).ToUnity();
            Vector3 inland = Vector3.ProjectOnPlane(landing - boat.transform.position, Vector3.up).normalized;
            _soldier.GetComponent<NavMeshAgent>().Warp(_combat.Mutants.GroundNear(landing + (inland * StartFromBoatMetres)));
        }

        private IEnumerator ThereAndBack()
        {
            CanalFerry boat = _world.City.Ferry;
            CanalBank home = boat.BankOf(_soldier.Position);
            StandInlandOf(boat);
            yield return Shoot("boat");

            Vector3 across = boat.Landing(home == CanalBank.North ? CanalBank.South : CanalBank.North).ToUnity();
            Walk(across);
            float start = Time.time;
            yield return new WaitForSeconds(RetrySeconds);
            yield return new WaitUntil(() => IsIdle || boat.IsSailing || Time.time - start > LongestDetourSeconds);
            _log.Step("stay on this bank without asking for the boat", !boat.IsSailing && boat.BankOf(_soldier.Position) == home, Time.time - start);

            yield return RowAcross(PharmacyMilestone.CanalCrossed);
            yield return WalkTo(PharmacyWindow());
            yield return VisitStoreroom();
            yield return RowAcross(PharmacyMilestone.CanalCrossedBack);
        }

        // Straight through its locked door, for the pictures of what lies in it.
        private IEnumerator VisitStoreroom()
        {
            Vector3 street = Position;
            SearchContainer medicine = Containers(_world.Pharmacy).First(item => item.Supplies.Medicine);
            NavMeshAgent agent = _soldier.GetComponent<NavMeshAgent>();
            agent.Warp(medicine.Approach.ToUnity());
            yield return Shoot("storeroom");
            yield return Do("take the medicine", 60f, () => Search(medicine), () => Reached(PharmacyMilestone.MedicineTaken));
            yield return Shoot("medicine");
            agent.Warp(_combat.Mutants.GroundNear(street));
        }

        private HouseWindow PharmacyWindow()
        {
            return _combat.Windows.Of(_world.Pharmacy.Layout).Where(window => !window.IsBarricaded).OrderBy(window => Distance(window.Spot.Centre)).First();
        }

        private IEnumerator WalkTo(HouseWindow entry)
        {
            Vector3 before = (entry.Spot.Centre + (entry.Spot.Across * 2f)).ToUnity();
            yield return Do("walk to the pharmacy", 150f, () => Walk(before), () => Vector3.Distance(Position, before) <= NearMetres * 2f);
            yield return Shoot("street");
        }

        private IEnumerator DarkHouse()
        {
            yield return Shoot("start");
            yield return Do("take the flashlight", 30f, () => Click<FlashlightInteraction>(_ => true), () => Gear.HasFlashlight);
            Door shut = NearestDoor(door => door.IsShut && !door.IsOutside && door.Floor == 0);
            if (shut != null)
            {
                Walk(shut.Spot.InFrontOn(_soldier.Position, NearMetres).ToUnity());
                yield return Pause(RetrySeconds);
                yield return PictureLimp();
            }

            yield return PeekPast("shut door", shut == null ? null : _combat.PeekMenu.Places.At(shut));
            Gear.SwitchLight(false);
            yield return new WaitForSecondsRealtime(SettleSeconds);
            yield return Shoot("light_off");
            SearchContainer bandages = Containers(_world.StartHouse).First(item => item.IsInPlainSight);
            _combat.StealthOrders.Choose(Posture.Crouched);
            Vector3 inside = InsideRoomOf(bandages);
            Vector3 outside = _soldier.transform.position;
            for (int attempt = 0; attempt < LureAttempts && Gear.Bandages == 0 && !_scenario.Run.IsDecided; attempt++)
            {
                _hasThrown = false;
                yield return Do("sneak into the guarded room", 40f, () => Walk(inside), () => Vector3.Distance(Position, inside) <= NearMetres * 1.5f);
                yield return Do("throw a pebble", 15f, () => ThrowAwayFrom(bandages), () => _hasThrown);
                yield return Pause(LureSeconds);
                yield return Do("take the bandages", 25f, () => Search(bandages), () => Gear.Bandages > 0);
            }

            yield return Do("sneak out again", 40f, () => Walk(outside), () => Vector3.Distance(Position, outside) <= NearMetres * 1.5f);
            Door way = DoorInto(bandages);
            // Chased off, it bandages where it got away; going back to the door would only lead to the guard.
            if (Distance(way.Spot.Centre) <= DoorAtHandMetres)
            {
                yield return Do("shut the door behind", 15f, () => Shut(way), () => way.IsShut || Distance(way.Spot.Centre) > DoorAtHandMetres);
            }

            yield return Do("use the bandage", 10f, _combat.GearMenu.Heal, () => !_soldier.Vitals.IsWounded);
            yield return Shoot("bandaged");
            yield return Do("find the knife", 90f, () => SearchNext(_world.StartHouse, item => item.IsUnlockedByKey), () => Gear.HasKnife);
        }

        private IEnumerator SafeHouse()
        {
            // Only a mutant that has lost the soldier can be taken down.
            _isStubborn = false;
            yield return Do("take down a mutant", 90f, TakeDownNearest, () => _combat.IsMutantFelled || !MutantsInside().Any());
            _isStubborn = _settings.DamageShare < 1f;
            yield return Shoot("takedown");
            _combat.StealthOrders.Choose(Posture.Crouched);
            Vector3 bed = _scenario.CompanionPoint;
            yield return Do("find the companion", 60f, () => Walk(bed), () => Reached(PharmacyMilestone.CompanionFound) && Distance(bed.ToNumerics()) <= NearMetres);
            yield return Shoot("companion");
            int wanted = _combat.Doors.Settings.PlanksPerBarricade * 2;
            yield return Do("gather planks", 120f, () => SearchNext(_world.StartHouse, item => item.IsWoodPile || !item.IsCupboard), () => Gear.Planks >= wanted);
            HouseWindow window = NearestWindow(_world.StartHouse);
            yield return Do("board up a window", 60f, () => Board(window), () => window.IsBarricaded);
            yield return Shoot("boarded");
            Door door = _combat.Doors.Entrance;
            yield return Do("barricade the front door", 60f, () => Barricade(door), () => door.IsBarricaded);
        }

        private IEnumerator Pharmacy()
        {
            HouseWindow way = NearestWindow(_world.StartHouse);
            yield return PeekPast("window", PeekAt(way));
            StartCoroutine(PictureClimb());
            yield return Do("climb out of a window", 60f, () => ClimbThrough(way), () => !_world.StartHouse.Frame.Contains(Position));
            yield return Shoot("climbed");
            yield return PeekPast("corner", _combat.PeekMenu.Places.All.OfType<CornerPeek>().OrderBy(corner => Distance(corner.Centre)).First());
            yield return RowAcross(PharmacyMilestone.CanalCrossed);
            HouseWindow entry = PharmacyWindow();
            yield return WalkTo(entry);
            yield return FindSlowParts();
            yield return Do("climb into the pharmacy", 60f, () => ClimbThrough(entry), () => _world.Pharmacy.Frame.Contains(Position));
            yield return Do("talk to the scavenger", 60f, () => Walk(_scenario.ScavengerPoint), () => _scenario.ScavengerTalk.IsOpen);
            yield return Shoot("scavenger");
            yield return Do("win their trust", 10f, () => _scenario.ScavengerTalk.Answer(ScavengerChoice.Trust), () => !_scenario.ScavengerTalk.IsOpen);
            Door storeroom = _combat.PharmacyRooms.DoorInto(_scenario.StoreroomNumber);
            yield return Do("find the storeroom key", 150f, () => SearchNext(_world.Pharmacy, item => !item.Supplies.Medicine), () => !storeroom.IsLocked);
            SearchContainer medicine = Containers(_world.Pharmacy).First(item => item.Supplies.Medicine);
            yield return Do("take the medicine", 60f, () => Search(medicine), () => Reached(PharmacyMilestone.MedicineTaken));
            yield return Shoot("medicine");
        }

        private IEnumerator HomeAndHold()
        {
            Vector3 bed = _scenario.CompanionPoint;
            yield return RowAcross(PharmacyMilestone.CanalCrossedBack);
            HouseWindow wayIn = _combat.Windows.Of(_world.StartHouse.Layout).Where(window => !window.IsBarricaded).OrderBy(window => Distance(window.Spot.Centre)).First();
            Vector3 before = (wayIn.Spot.Centre + (wayIn.Spot.Across * 2f)).ToUnity();
            yield return Do("walk home", 180f, () => Walk(before), () => Vector3.Distance(Position, before) <= NearMetres * 2f);
            yield return Do("climb in at home", 60f, () => ClimbThrough(wayIn), () => Reached(PharmacyMilestone.HomeReached));
            yield return Do("treat the companion", 90f, () => Click<CompanionInteraction>(_ => true, bed), () => Reached(PharmacyMilestone.CompanionTreated));
            yield return Shoot("treated");
            float siegeStart = Time.time;
            _log.Write($"PLACES planks {Gear.Planks}, health {_soldier.HealthFraction:P0}");

            yield return Do("hold the house", 180f, () => { }, () => _scenario.Run.IsDecided);
            _log.Write($"SIEGE lasted {Time.time - siegeStart:0} s after treating; broken windows {_combat.Windows.Of(_world.StartHouse.Layout).Count(window => window.IsBroken)}, " +
                $"broken doors {_combat.Doors.Of(_world.StartHouse.Layout).Count(door => door.State == DoorState.Broken)}, attackers standing {_scenario.AttackersStanding}");
        }

        private IEnumerator RowAcross(PharmacyMilestone across)
        {
            CanalFerry boat = _world.City.Ferry;
            Vector3 landing = boat.Landing(boat.BankOf(_soldier.Position)).ToUnity();
            StartCoroutine(across == PharmacyMilestone.CanalCrossedBack ? TimeCrossing(boat) : PictureCrossing(boat));
            yield return Do("row across the canal", 240f, () => Click<BoatInteraction>(_ => true, landing), () => Reached(across));
            yield return Shoot("across");
        }

        // Saving pictures costs far more than the crossing itself, so the frame times are measured on the way without them.
        private IEnumerator TimeCrossing(CanalFerry boat)
        {
            yield return new WaitUntil(() => boat.IsSailing);
            float worst = 0f;
            float total = 0f;
            int frames = 0;
            while (boat.IsSailing)
            {
                _combat.CameraRig.FocusOn(Position, WatchHeightMetres);
                yield return null;
                worst = Mathf.Max(worst, Time.unscaledDeltaTime);
                total += Time.unscaledDeltaTime;
                frames++;
            }

            _log.Write($"SAILED without pictures: {frames} frames, {1000f * total / frames:0.0} ms on average, {1000f * worst:0.0} ms at worst");
        }

        private IEnumerator PictureCrossing(CanalFerry boat)
        {
            yield return new WaitUntil(() => boat.IsSailing);
            float start = Time.time;
            while (boat.IsSailing)
            {
                _combat.CameraRig.FocusOn(Position, CloseHeightMetres);

                // The health bars follow the camera a frame later.
                yield return null;
                yield return new WaitForEndOfFrame();
                _log.Picture($"boat_{Time.time - start:00.0}".Replace(',', '_').Replace('.', '_'));
                yield return new WaitForSeconds(BoatPictureSeconds);
            }
        }

        // The game's clock stops when the run is decided, so waiting for that alone could take for ever.
        private IEnumerator Pause(float seconds)
        {
            float end = Time.time + seconds;
            yield return new WaitUntil(() => Time.time >= end || _scenario.Run.IsDecided);
        }

        // Tries again whenever the soldier stands idle, as a player would, until it worked or took too long.
        private IEnumerator Do(string name, float timeoutSeconds, Action attempt, Func<bool> isDone)
        {
            if (_scenario.Run.IsDecided)
            {
                yield break;
            }

            float start = Time.time;
            float next = 0f;
            while (!isDone() && Time.time - start < timeoutSeconds && !_scenario.Run.IsDecided)
            {
                if (RunFromHunters())
                {
                    // Being chased is no reason to give a step up.
                    start += Mathf.Min(Time.deltaTime, EvasionGraceSeconds);
                    yield return null;
                    continue;
                }

                if (Time.time >= next && IsIdle)
                {
                    attempt();
                    next = Time.time + RetrySeconds;
                }

                yield return null;
            }

            bool wasDone = isDone();
            _log.Step(name, wasDone, Time.time - start);
            if (!wasDone)
            {
                _log.Write($"stuck at {Position}, idle {IsIdle}, running {_isRunning}, wounded {_soldier.Vitals.IsWounded}, bandages {Gear.Bandages}, planks {Gear.Planks}, " +
                    $"goal '{_scenario.Report.GoalText}', orders say '{_combat.StealthOrders.Hint}'");
                yield return Shoot("failed");
            }
        }

        // Away from the hunters to the farthest place, on any floor, then low and quiet until they lose interest.
        private bool RunFromHunters()
        {
            if (!_soldier.IsOnFoot)
            {
                return false;
            }

            List<Vector3> hunters = _combat.LiveMutants.OfType<CombatUnit>()
                .Where(mutant => mutant.IsAlive && mutant.GetComponent<MutantWanderer>().Mind.IsHuntingPrey)
                .Select(mutant => mutant.transform.position)
                .Where(place => Vector3.Distance(place, Position) <= HuntersNearMetres)
                .ToList();
            if (hunters.Count == 0 || _isStubborn)
            {
                if (_isRunning)
                {
                    _isRunning = false;
                    _combat.StealthOrders.Choose(Posture.Crouched);
                }

                return false;
            }

            if (!_isRunning || Time.time >= _nextFlight || IsIdle)
            {
                Vector3 refuge = Refuges()
                    .OrderByDescending(place => IsWayClear(place, hunters))
                    .ThenByDescending(place => hunters.Min(hunter => Vector3.Distance(hunter, place)))
                    .First();
                _isRunning = true;
                _nextFlight = Time.time + FlightSeconds;
                _combat.StealthOrders.Choose(Posture.Standing);
                _unit.Orders.MoveTo(refuge.ToNumerics());
                _unit.Orders.Jog();
            }

            return true;
        }

        // Without this it runs up and down past the same mutant, which then never loses it.
        private bool IsWayClear(Vector3 place, IEnumerable<Vector3> hunters)
        {
            var path = new NavMeshPath();
            if (!_soldier.GetComponent<NavMeshAgent>().CalculatePath(place, path) || path.corners.Length == 0)
            {
                return false;
            }

            var route = new EscapeRoute(path.corners.Select(corner => corner.ToNumerics()).ToList());
            return route.AvoidsAll(hunters.Select(hunter => (hunter + (Vector3.down * FeetBelowMetres)).ToNumerics()), HunterClearanceMetres);
        }

        private IEnumerable<Vector3> Refuges()
        {
            StartHouse house = _world.Houses.At(Position);
            if (house != null)
            {
                return Containers(house).Select(item => item.Approach.ToUnity());
            }

            return Enumerable.Range(0, 8).Select(turn => Position + (Quaternion.Euler(0f, turn * 45f, 0f) * Vector3.forward * OutdoorFlightMetres));
        }

        private IEnumerator PeekPast(string name, IPeekPlace place)
        {
            if (place == null)
            {
                _log.Step($"peek past a {name}: there is none", false, 0f);
                yield break;
            }

            PeekMenu peeks = _combat.PeekMenu;
            yield return Do($"walk to a {name}", 40f, () => Walk(place.KneelingSpot(_soldier.Position, NearMetres).ToUnity()), () => Distance(place.Centre) <= NearMetres * 1.5f && IsIdle);
            yield return Do($"peek past a {name}", 15f, () => peeks.Toggle(place), () => peeks.IsPeeking);
            yield return new WaitForSecondsRealtime(SettleSeconds);
            yield return Shoot($"peek_{name.Replace(' ', '_')}");
            if (peeks.IsPeeking)
            {
                peeks.Toggle(null);
            }
        }

        // Switches one kind of script off at a time, to see which of them the frames are spent on.
        private IEnumerator FindSlowParts()
        {
            List<IGrouping<Type, MonoBehaviour>> kinds = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                .Where(script => script.isActiveAndEnabled && script != this && script.GetType().Namespace != null && script.GetType().Namespace.StartsWith(nameof(Stilargo), StringComparison.Ordinal))
                .GroupBy(script => script.GetType()).ToList();
            float before = 0f;
            yield return MeanFrame(seconds => before = seconds);
            _log.Write($"FRAMES {before * 1000f:0} ms with everything on, {_combat.LiveMutants.Count} mutants");
            foreach (IGrouping<Type, MonoBehaviour> kind in kinds)
            {
                List<MonoBehaviour> scripts = kind.ToList();
                scripts.ForEach(script => script.enabled = false);
                float without = 0f;
                yield return MeanFrame(seconds => without = seconds);
                scripts.Where(script => script != null).ToList().ForEach(script => script.enabled = true);
                if (before - without > NoticeableSeconds)
                {
                    _log.Write($"FRAMES {without * 1000f:0} ms without {kind.Key.Name} ({scripts.Count})");
                }
            }
        }

        private static IEnumerator MeanFrame(Action<float> report)
        {
            yield return null;
            float start = Time.realtimeSinceStartup;
            for (int frame = 0; frame < MeasuredFrames; frame++)
            {
                yield return null;
            }

            report((Time.realtimeSinceStartup - start) / MeasuredFrames);
        }

        // Slowed down and close by, to judge the movement.
        private IEnumerator PictureClimb()
        {
            NavMeshAgent agent = _soldier.GetComponent<NavMeshAgent>();
            yield return new WaitUntil(() => agent.TryGetClimbProgress(out _));
            _isSlow = true;
            while (agent.TryGetClimbProgress(out float progress))
            {
                _combat.CameraRig.FocusOn(Position, CloseHeightMetres);
                yield return new WaitForEndOfFrame();
                _log.Picture($"climb_{progress * 100f:00}");
                yield return new WaitForSeconds(ClimbPictureSeconds);
            }

            _isSlow = false;
        }

        private IEnumerator PictureLimp()
        {
            _isSlow = true;
            for (int picture = 0; picture < LimpPictures && !IsIdle; picture++)
            {
                _combat.CameraRig.FocusOn(Position, CloseHeightMetres);
                yield return new WaitForEndOfFrame();
                _log.Picture("limp");
                yield return new WaitForSeconds(ClimbPictureSeconds);
            }

            _isSlow = false;
        }

        private IEnumerator Shoot(string name)
        {
            if (!_combat.PeekMenu.IsPeeking && Time.timeScale > 0f)
            {
                _combat.CameraRig.FocusOn(Position, CameraHeightMetres);
            }

            yield return new WaitForSecondsRealtime(SettleSeconds);
            yield return new WaitForEndOfFrame();
            _log.Picture(name);
            yield return null;
            yield return null;
        }

        private bool _hasThrown;
        private bool _isSlow;
        private bool _isReading;
        private float _nextStrike;
        private float _nextFlight;
        private bool _isRunning;

        // Doesn't run from anything, because hits hardly count or there is nowhere to go.
        private bool _isStubborn;

        // Just through the door that leads to the room from here.
        private Vector3 InsideRoomOf(SearchContainer item)
        {
            return DoorInto(item).Spot.InFrontOn(item.Centre, NearMetres).ToUnity();
        }

        private Door DoorInto(SearchContainer item)
        {
            int room = _combat.HouseSearch.Rooms.First(candidate => candidate.Containers.Contains(item)).Number;
            return _combat.Doors.InsideDoorsOf(_world.StartHouse.Layout, room).OrderBy(candidate => Distance(candidate.Spot.Centre)).First();
        }

        private void Shut(Door door)
        {
            WithSpot<DoorInteraction>(spot => IsAt(spot, door), door.Spot.InFrontOn(_soldier.Position, NearMetres), spot => spot.Click());
        }

        // To the visible end of the room that is farthest from what the soldier is after, as the tutorial teaches.
        private void ThrowAwayFrom(SearchContainer item)
        {
            Vector3 goal = item.Centre.ToUnity();
            IEnumerable<Vector3> ends = _combat.HouseSearch.Rooms.First(room => room.Containers.Contains(item)).Containers
                .Select(other => other.Approach.ToUnity())
                .Where(place => _combat.IsInSight(place.ToNumerics()))
                .OrderByDescending(place => Vector3.Distance(place, goal));
            foreach (Vector3 end in ends)
            {
                if (!_hasThrown)
                {
                    Throw(end);
                }
            }
        }

        private void Throw(Vector3 target)
        {
            _combat.StealthOrders.Thrown -= OnThrown;
            _combat.StealthOrders.Thrown += OnThrown;
            _combat.CameraRig.FocusOn(Position, CameraHeightMetres);
            _combat.StealthOrders.AimDistraction();
            if (_combat.StealthOrders.IsAiming)
            {
                _combat.StealthOrders.TryHandle(new Ray(target + (Vector3.up * 2f), Vector3.down), _combat.SelectionController.Selection.Selected);
            }
        }

        private void OnThrown(System.Numerics.Vector3 point, bool isBottle)
        {
            _hasThrown = true;
        }

        private void Choose(SelectableUnit unit)
        {
            _combat.SelectionController.Selection.Replace(new[] { unit });
        }

        private void Walk(Vector3 point)
        {
            if (Vector3.Distance(Position, point) > NearMetres)
            {
                _unit.Orders.MoveTo(point.ToNumerics());
            }
        }

        private void Search(SearchContainer item)
        {
            if (_combat.RoomSearchMenu.CanSee(item))
            {
                _combat.RoomSearchMenu.Interact(item);
                return;
            }

            _unit.Orders.MoveTo(item.Approach);
        }

        private void SearchNext(StartHouse house, Func<SearchContainer, bool> isWanted)
        {
            SearchContainer next = Containers(house)
                .Where(item => !item.IsLocked && isWanted(item) && (!item.IsOpen || (!item.IsEmpty && Gear.HasSpace)))
                .OrderBy(item => Mathf.Abs(item.Centre.Y - Position.y) > StoreyToleranceMetres)
                .ThenBy(item => Distance(item.Centre))
                .FirstOrDefault();
            if (next != null)
            {
                Search(next);
            }
        }

        private void TakeDownNearest()
        {
            MutantWanderer mutant = MutantsInside()
                .OrderBy(target => Vector3.Distance(target.transform.position, Position))
                .Select(target => target.GetComponent<MutantWanderer>())
                .FirstOrDefault();
            if (mutant == null)
            {
                return;
            }

            // One seen through a hole in the floor is out of reach from here.
            bool isOnThisFloor = Mathf.Abs(mutant.transform.position.y - Position.y) < StoreyToleranceMetres;
            if (isOnThisFloor && _combat.StealthOrders.IsTakedownCandidate(mutant))
            {
                _combat.StealthOrders.OrderTakedown(mutant);
                return;
            }

            Walk(mutant.transform.position);
        }

        private IEnumerable<CombatUnit> MutantsInside()
        {
            return _combat.LiveMutants.OfType<CombatUnit>().Where(target => target.IsAlive && _world.StartHouse.Frame.Contains(target.transform.position));
        }

        private void Board(HouseWindow window)
        {
            WithSpot<WindowInteraction>(spot => spot.PeekPlace.Centre == window.Spot.Centre, window.Spot.Centre - window.Spot.Across, spot => spot.TryRightClick());
        }

        private void Barricade(Door door)
        {
            if (door.CanClose)
            {
                WithSpot<DoorInteraction>(spot => IsAt(spot, door), door.Spot.Centre - door.Spot.Across, spot => spot.Click());
                return;
            }

            WithSpot<DoorInteraction>(spot => IsAt(spot, door), door.Spot.Centre - door.Spot.Across, spot => spot.TryRightClick());
        }

        private void ClimbThrough(HouseWindow window)
        {
            Vector3 centre = window.Spot.Centre.ToUnity();
            bool isInside = _world.Houses.All.Any(house => house.Frame.Contains(Position));
            Vector3 near = centre + (window.Spot.Across.ToUnity() * (isInside ? -NearMetres : NearMetres));
            WithSpot<WindowInteraction>(spot => spot.PeekPlace.Centre == window.Spot.Centre, near.ToNumerics(), spot => spot.Click());
        }

        private static bool IsAt(DoorInteraction spot, Door door)
        {
            return spot.PeekPlace != null && spot.PeekPlace.Centre == door.Spot.Centre;
        }

        // Clicks the thing when it can be pointed at from here, else walks up to it first.
        private void WithSpot<T>(Func<T, bool> isWanted, System.Numerics.Vector3 near, Action<T> use)
            where T : class, IHouseInteraction
        {
            T spot = _combat.HouseInteractions.Spots.Select(candidate => candidate.Interaction).OfType<T>().First(isWanted);
            if (spot.IsAvailable)
            {
                use(spot);
                return;
            }

            _unit.Orders.MoveTo(near);
        }

        private void Click<T>(Func<T, bool> isWanted, Vector3? near = null)
            where T : class, IHouseInteraction
        {
            WithSpot(isWanted, (near ?? Position).ToNumerics(), spot => spot.Click());
        }

        private IPeekPlace PeekAt(HouseWindow window)
        {
            return _combat.PeekMenu.Places.All.OfType<WindowPeek>().First(place => place.Centre == window.Spot.Centre);
        }

        private Door NearestDoor(Func<Door, bool> isWanted)
        {
            return _combat.Doors.Of(_world.StartHouse.Layout).Where(isWanted).OrderBy(door => Distance(door.Spot.Centre)).FirstOrDefault();
        }

        private HouseWindow NearestWindow(StartHouse house)
        {
            return _combat.Windows.Of(house.Layout).Where(window => !window.IsBarricaded).OrderBy(window => Distance(window.Spot.Centre)).First();
        }

        private IEnumerable<SearchContainer> Containers(StartHouse house)
        {
            return _combat.HouseSearch.Rooms.SelectMany(room => room.Containers).Where(item => house.Frame.Contains(item.Centre.ToUnity()));
        }

        private float Distance(System.Numerics.Vector3 point)
        {
            return Vector3.ProjectOnPlane(point.ToUnity() - Position, Vector3.up).magnitude;
        }

        private bool Reached(PharmacyMilestone milestone)
        {
            return _scenario.Run.HasReached(milestone);
        }
    }
}
