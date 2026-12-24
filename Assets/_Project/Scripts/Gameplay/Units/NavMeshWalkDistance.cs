using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Units
{
    /// <summary>How long the walk between two points is on the NavMesh as it is now, shut doors and all.</summary>
    public sealed class NavMeshWalkDistance
    {
        // Covers a pivot at a body's centre, about a metre above the NavMesh, plus some slack.
        private const float SampleRadiusMetres = 2f;

        private readonly NavMeshPath _path = new NavMeshPath();
        private readonly int _areaMask;

        /// <param name="areaMask">The NavMesh areas the walker uses, as on its agent.</param>
        public NavMeshWalkDistance(int areaMask)
        {
            _areaMask = areaMask;
        }

        /// <summary>Metres along the path; infinity when there is no whole path.</summary>
        public float Between(System.Numerics.Vector3 from, System.Numerics.Vector3 to)
        {
            bool isOnNavMesh = NavMesh.SamplePosition(from.ToUnity(), out NavMeshHit start, SampleRadiusMetres, NavMesh.AllAreas)
                & NavMesh.SamplePosition(to.ToUnity(), out NavMeshHit end, SampleRadiusMetres, NavMesh.AllAreas);
            if (!isOnNavMesh || !NavMesh.CalculatePath(start.position, end.position, _areaMask, _path)
                || _path.status != NavMeshPathStatus.PathComplete)
            {
                return float.PositiveInfinity;
            }

            Vector3[] corners = _path.corners;
            float metres = 0f;
            for (int corner = 1; corner < corners.Length; corner++)
            {
                metres += Vector3.Distance(corners[corner - 1], corners[corner]);
            }

            return metres;
        }
    }
}
