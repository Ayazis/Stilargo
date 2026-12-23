using System;
using System.Linq;
using Stilargo.Editor.World;
using Stilargo.Gameplay.City;
using Stilargo.Core.Capture;
using Stilargo.Gameplay.Units;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Dressing;
using Stilargo.Core.Interiors.Layout;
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
    /// Builds the start house from the shipped config in an empty, unsaved scene, bakes its NavMesh the way the city
    /// does, and checks that a character in the start room can walk to every room on every floor. The layout's own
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
            int failures = 0;
            for (int seed = 0; seed < SeedCount; seed++)
            {
                Debug.Log($"{LogPrefix} Seed {seed}:");
                failures += Check(seed);
            }

            return failures;
        }

        private static int Check(int seed)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameConfig config = GameConfigLoader.Load();
            InteriorLayout layout = new InteriorLayoutPlanner(config.StartHouse, config.Interiors).Plan(seed);
            var frame = new StartHouseFrame(Vector3.zero, config.StartHouse);
            var surface = new GameObject("NavMeshCheck").AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            CitySpawner spawner = ShippedCitySpawner();
            StartHouseParts parts = new StartHouseBuilder(config.StartHouseLook, new StartHouseMaterials(config.StartHouseLook))
                .WithFurniture(spawner.Furniture)
                .WithShell(spawner.StartHouseShell)
                .Build(layout, frame, surface.transform);
            new RoomDresser(spawner.RoomProps, frame, parts)
                .Stand(new RoomDressingPlanner(config.RoomDressing, config.StartHouse, config.StartHouseLook).Plan(layout, seed));
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            Vector3 start = frame.CellCentre(layout.StartCells()[0], 0);
            var placement = new ContainerPlacement(config.StartHouse, (cell, level) => frame.CellCentre(cell, level).ToNumerics());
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

            return world.GetComponentInChildren<CitySpawner>();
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
