using Stilargo.Core.Boats;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Units
{
    /// <summary>Asks an agent what it does while something carries it over a gap, for the views that animate it.</summary>
    public static class ClimbingAgent
    {
        public static bool TryGetClimbProgress(this NavMeshAgent agent, out float progress)
        {
            float? climbed = agent.enabled && agent.isOnOffMeshLink && agent.currentOffMeshLinkData.owner is IOffMeshCrossing crossing
                ? crossing.ClimbProgress(agent)
                : null;
            progress = climbed ?? 0f;
            return climbed.HasValue;
        }

        public static bool TryGetRide(this NavMeshAgent agent, out RiderMotion ride)
        {
            RiderMotion? riding = agent.enabled && agent.isOnOffMeshLink && agent.currentOffMeshLinkData.owner is IOffMeshCrossing crossing
                ? crossing.RideOf(agent)
                : null;
            ride = riding ?? default;
            return riding.HasValue;
        }
    }
}
