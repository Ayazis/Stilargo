using Stilargo.Core.Interiors.Doors;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>Finds where a mutant can stand on either side of a window to climb through it.</summary>
    internal static class WindowLandings
    {
        private const float FromWallMetres = 1f;
        private const float SearchMetres = 0.6f;

        // More than this is a stair or a piece of furniture, not the floor.
        private const float LevelMetres = 0.3f;

        public static bool TryFind(DoorSpot window, out (Vector3 Outside, Vector3 Inside) landings)
        {
            landings = default;
            Vector3 across = window.Across.ToUnity() * FromWallMetres;
            Vector3 middle = window.Centre.ToUnity();
            return TryStand(window, middle + across, out landings.Outside) && TryStand(window, middle - across, out landings.Inside);
        }

        private static bool TryStand(DoorSpot window, Vector3 wanted, out Vector3 ground)
        {
            bool isFound = NavMesh.SamplePosition(wanted, out NavMeshHit hit, SearchMetres, NavMesh.AllAreas);
            ground = hit.position;
            return isFound && Mathf.Abs(ground.y - wanted.y) <= LevelMetres
                && Mathf.Approximately(window.SideOf(ground.ToNumerics()), window.SideOf(wanted.ToNumerics()));
        }
    }
}
