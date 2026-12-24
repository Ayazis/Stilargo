using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Editor.World;
using Stilargo.Gameplay.City;
using Stilargo.Gameplay.City.Remains;
using Stilargo.Core.Capture;
using Stilargo.Gameplay.Units;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Dressing;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Core.Scenarios;
using Stilargo.Gameplay.Composition;
using Stilargo.Gameplay.Interiors;
using Stilargo.Infrastructure.Config;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Editor.Interiors
{
    /// <summary>
    /// Builds the start house, and after it the pharmacy, from the shipped config in an empty, unsaved scene, bakes its
    /// NavMesh the way the city does, and checks that a character in the start room can walk to every room on every floor. The layout's own
    /// cell rules ignore how wide a character is; this catches doorways or gaps the NavMesh closes.
    /// Batch: <c>-executeMethod Stilargo.Editor.Interiors.StartHouseNavMeshCheck.RunAndExit</c>.
    /// </summary>
    public static class StartHouseNavMeshCheck
    {
        private const string LogPrefix = "[StartHouseCheck]";
        // The world uses seed 0; more seeds catch layouts that only work by luck.
        private const int SeedCount = 10;
        private const float SampleRadiusMetres = 0.5f;
        private const float ArrivalToleranceMetres = 0.3f;
        private const float BlockedSampleRadiusMetres = 0.1f;
        private const float NarrowestStripMetres = 0.75f;
        private const float WidestStripMetres = 2f;
        private const float StripSampleRadiusMetres = 0.2f;

        [MenuItem("Stilargo/Check Start House NavMesh")]
        public static void Run()
        {
            int failures = CheckAllSeeds();
            Debug.Log($"{LogPrefix} {(failures == 0 ? "All rooms reachable." : $"{failures} rooms not reachable.")}");
        }

        public static void RunAndExit()
        {
            EditorApplication.Exit(CheckAllSeeds() == 0 ? 0 : 1);
        }

        private static int CheckAllSeeds()
        {
            GameConfig config = GameConfigLoader.Load();
            int failures = 0;
            for (int seed = 0; seed < SeedCount; seed++)
            {
                Debug.Log($"{LogPrefix} Seed {seed}:");
                failures += Check(config, config.StartHouse, seed);
            }

            PharmacyBuildingSettings pharmacy = config.Pharmacy.Building;
            Debug.Log($"{LogPrefix} Pharmacy:");
            return failures + Check(config, pharmacy.BasedOn(config.StartHouse), pharmacy.Seed);
        }

        private static int Check(GameConfig config, StartHouseSettings house, int seed)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            InteriorLayout layout = new InteriorLayoutPlanner(house, config.Interiors).Plan(seed);
            var frame = new StartHouseFrame(Vector3.zero, house);
            var surface = new GameObject("NavMeshCheck").AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            CitySpawner spawner = ShippedCitySpawner();
            var props = new RoomDressingPlanner(config.RoomDressing, house, config.StartHouseLook).Plan(layout, seed);
            StartHouseParts parts = new StartHouseBuilder(config.StartHouseLook, new StartHouseMaterials(config.StartHouseLook))
                .WithFurniture(spawner.Furniture)
                .WithShell(spawner.StartHouseShell)
                .WithFinish(new WallFinish(new RoomPaints(config.RoomDressing), config.StartHouseWear))
                .WithProps(props)
                .Build(layout, frame, surface.transform);
            new RoomDresser(spawner.RoomProps, frame, parts)
                .Stand(props);
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            Vector3 start = frame.CellCentre(layout.StartCells()[0], 0);
            var placement = new ContainerPlacement(house, (cell, level) => frame.CellCentre(cell, level).ToNumerics());
            int failures = 0;
            foreach (FloorLayout floor in layout.Floors)
            {
                for (int index = 0; index < floor.Rooms.Count; index++)
                {
                    LayoutRoom room = floor.Rooms[index];
                    failures += CanWalk(start, Target(floor, room, frame)) ? 0 : 1;
                    foreach (SearchContainer item in placement.InRoom(floor, index))
                    {
                        failures += CanWalk(start, ($"floor {floor.Index} container at {item.Centre}", item.Approach.ToUnity())) ? 0 : 1;
                    }
                }

                failures += CountWalkableFurniture(floor, frame);
                failures += CountWalkableHoles(parts.Holes.InFloor(floor.Index), floor, frame);
                failures += CountClosedStrips(parts.Holes.InFloor(floor.Index), floor, frame);
                if (floor.StairsUp != null)
                {
                    failures += CheckLandings(start, floor, frame);
                }
            }

            return failures;
        }

        // The check runs with the models the game ships, so their footprints are what gets baked.
        private static CitySpawner ShippedCitySpawner()
        {
            var world = AssetDatabase.LoadAssetAtPath<GameObject>(WorldPrefabBuilder.PrefabPath);
            if (world == null)
            {
                throw new InvalidOperationException($"No {WorldPrefabBuilder.PrefabPath}. Run Stilargo → Build World Prefab.");
            }

            CitySpawner spawner = world.GetComponentInChildren<CitySpawner>();
            spawner.RoomProps.ExtendWith(RemainsCatalogue.Load());
            return spawner;
        }

        private static int CountWalkableFurniture(FloorLayout floor, StartHouseFrame frame)
        {
            int failures = 0;
            foreach (FurniturePiece piece in floor.Furniture)
            {
                Vector3 centre = frame.AreaCentre(piece.Area, floor.Index);
                if (NavMesh.SamplePosition(centre, out _, BlockedSampleRadiusMetres, NavMesh.AllAreas))
                {
                    Debug.LogError($"{LogPrefix} Furniture at {centre} does not block the NavMesh.");
                    failures++;
                }
            }

            return failures;
        }

        private static int CountWalkableHoles(IReadOnlyList<FloorArea> holes, FloorLayout floor, StartHouseFrame frame)
        {
            int failures = 0;
            foreach (FloorArea hole in holes)
            {
                Vector3 middle = frame.Corner(new GridPosition(0, 0), floor.Index) + (new Vector3(hole.MiddleEast, 0f, hole.MiddleNorth) * frame.CellMetres);
                if (NavMesh.SamplePosition(middle, out _, BlockedSampleRadiusMetres, NavMesh.AllAreas))
                {
                    Debug.LogError($"{LogPrefix} The hole at {middle} can be walked over.");
                    failures++;
                }
            }

            Debug.Log($"{LogPrefix} floor {floor.Index}: {holes.Count} holes to walk round, people keep {string.Join(", ", holes.Select(hole => $"{DistanceKept(hole, floor, frame):0.00}"))} m from their edges. They lie at {string.Join(", ", holes.Select(hole => $"[{hole.West * frame.CellMetres:0.00}..{hole.East * frame.CellMetres:0.00} x {hole.South * frame.CellMetres:0.00}..{hole.North * frame.CellMetres:0.00}]"))}.");
            return failures;
        }

        // Between two holes side by side people can walk, when the strip of boards is wide enough.
        private static int CountClosedStrips(IReadOnlyList<FloorArea> holes, FloorLayout floor, StartHouseFrame frame)
        {
            int failures = 0;
            foreach (FloorArea west in holes)
            {
                foreach (FloorArea east in holes)
                {
                    float south = Mathf.Max(west.South, east.South);
                    float north = Mathf.Min(west.North, east.North);
                    float widthMetres = (east.West - west.East) * frame.CellMetres;
                    if (north <= south || widthMetres < NarrowestStripMetres || widthMetres > WidestStripMetres)
                    {
                        continue;
                    }

                    var local = new Vector3((west.East + east.West) * 0.5f, 0f, (south + north) * 0.5f);
                    Vector3 middle = frame.Corner(new GridPosition(0, 0), floor.Index) + (local * frame.CellMetres);
                    Vector3 halfWay = Vector3.forward * ((north - south) * 0.5f * frame.CellMetres);
                    bool isOpen = LeadsStraightOn(middle - halfWay, middle + halfWay);
                    Debug.Log($"{LogPrefix} Strip of {widthMetres:0.00} m between holes at {middle}: {(isOpen ? "open" : "closed")}.");
                    failures += isOpen ? 0 : 1;
                }
            }

            return failures;
        }

        // Both ends have ground, and the way between them runs along the strip instead of round a hole.
        private static bool LeadsStraightOn(Vector3 from, Vector3 to)
        {
            if (!NavMesh.SamplePosition(from, out NavMeshHit start, StripSampleRadiusMetres, NavMesh.AllAreas)
                || !NavMesh.SamplePosition(to, out NavMeshHit end, StripSampleRadiusMetres, NavMesh.AllAreas))
            {
                return false;
            }

            var path = new NavMeshPath();
            NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path);
            float length = path.corners.Zip(path.corners.Skip(1), Vector3.Distance).Sum();
            return path.status == NavMeshPathStatus.PathComplete && length <= Vector3.Distance(start.position, end.position) + ArrivalToleranceMetres;
        }

        // How close the NavMesh comes to a hole.
        private static float DistanceKept(FloorArea hole, FloorLayout floor, StartHouseFrame frame)
        {
            const float reachMetres = 3f;
            Vector3 corner = frame.Corner(new GridPosition(0, 0), floor.Index);
            Vector3 middle = corner + (new Vector3(hole.MiddleEast, 0f, hole.MiddleNorth) * frame.CellMetres);
            if (!NavMesh.SamplePosition(middle, out NavMeshHit hit, reachMetres, NavMesh.AllAreas))
            {
                return reachMetres;
            }

            Vector3 at = (hit.position - corner) / frame.CellMetres;
            float east = Mathf.Max(hole.West - at.x, at.x - hole.East, 0f);
            float north = Mathf.Max(hole.South - at.z, at.z - hole.North, 0f);
            return new Vector2(east, north).magnitude * frame.CellMetres;
        }

        private static (string Name, Vector3 Point) Target(FloorLayout floor, LayoutRoom room, StartHouseFrame frame)
        {
            GridPosition cell = floor.FreeCells(room).First();
            return ($"floor {floor.Index} {room.Kind.Id} {room.Area}", frame.CellCentre(cell, floor.Index));
        }

        private static int CheckLandings(Vector3 start, FloorLayout floor, StartHouseFrame frame)
        {
            Vector3 bottom = frame.CellCentre(floor.StairsUp.BottomLanding, floor.Index);
            Vector3 top = frame.CellCentre(floor.StairsUp.TopLanding, floor.Index + 1);
            int failures = CanWalk(start, ($"approach stairs on floor {floor.Index}", bottom)) ? 0 : 1;
            failures += CanWalk(bottom, ($"stairs up to floor {floor.Index + 1}", top)) ? 0 : 1;
            failures += CanWalk(top, ($"stairs down to floor {floor.Index}", bottom)) ? 0 : 1;
            return failures;
        }

        private static bool CanWalk(Vector3 start, (string Name, Vector3 Point) target)
        {
            if (!NavMesh.SamplePosition(target.Point, out NavMeshHit hit, SampleRadiusMetres, NavMesh.AllAreas))
            {
                Debug.LogError($"{LogPrefix} No NavMesh at {target.Name} ({target.Point}).");
                return false;
            }

            if (!NavMesh.SamplePosition(start, out NavMeshHit from, SampleRadiusMetres, NavMesh.AllAreas))
            {
                Debug.LogError($"{LogPrefix} No NavMesh at the start of the path to {target.Name} ({start}).");
                return false;
            }

            var path = new NavMeshPath();
            NavMesh.CalculatePath(from.position, hit.position, NavMesh.AllAreas, path);
            Vector3 end = path.corners.Length > 0 ? path.corners[path.corners.Length - 1] : from.position;
            bool isReached = path.status == NavMeshPathStatus.PathComplete && Vector3.Distance(end, hit.position) <= ArrivalToleranceMetres;
            string line = $"{LogPrefix} {target.Name}: {path.status}, ends {Vector3.Distance(end, hit.position):0.00} m off.";
            if (isReached)
            {
                Debug.Log(line);
            }
            else
            {
                Debug.LogError(line);
            }

            return isReached;
        }
    }
}
