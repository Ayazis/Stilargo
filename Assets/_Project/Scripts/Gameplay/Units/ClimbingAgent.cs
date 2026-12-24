using UnityEngine.AI;

namespace Stilargo.Gameplay.Units
{
    /// <summary>Asks an agent how far it is with climbing over something, for the views that animate it.</summary>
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
    }
}
