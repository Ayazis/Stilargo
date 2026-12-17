using System.Linq;
using Stilargo.Core.City;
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
            new StartHouseBuilder(config.StartHouseLook, new StartHouseMaterials(config.StartHouseLook)).Build(layout, frame, surface.transform);
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            Vector3 start = frame.CellCentre(layout.StartCells()[0], 0);
            int failures = 0;
            foreach (FloorLayout floor in layout.Floors)
            {
                foreach (LayoutRoom room in floor.Rooms)
                {
                    failures += CanWalk(start, Target(floor, room, frame)) ? 0 : 1;
                }

                if (floor.StairsUp != null)
                {
                    failures += CheckLandings(start, floor, frame);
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
