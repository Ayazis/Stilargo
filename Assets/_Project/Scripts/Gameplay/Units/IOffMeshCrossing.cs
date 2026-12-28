using System;
using Stilargo.Core.Boats;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Units
{
    /// <summary>
    /// Something that carries agents over a gap in the NavMesh, e.g. a boat. It owns the off-mesh link and moves an agent
    /// on it until the agent is across.
    /// </summary>
    public interface IOffMeshCrossing
    {
        /// <summary>Takes charge of an agent on the link; calling it again while the agent is there changes nothing.</summary>
        /// <param name="arrive">Called once on the other side; it has to complete the agent's link.</param>
        void Carry(NavMeshAgent agent, Action arrive);

        /// <summary>Whether an agent on the link may leave it for another destination, or to stop where it is (null).</summary>
        bool CanTurnBack(NavMeshAgent agent, System.Numerics.Vector3? destination);

        /// <summary>How far an agent has come that climbs over by itself, 0 to 1; null for one who rides or waits.</summary>
        float? ClimbProgress(NavMeshAgent agent);

        /// <summary>What an agent does that is taken along, for the views that animate it; null for one who climbs or waits.</summary>
        RiderMotion? RideOf(NavMeshAgent agent);

        /// <summary>Puts an agent that stops halfway, e.g. because it was felled, back on solid ground.</summary>
        void PutDown(NavMeshAgent agent);
    }
}
