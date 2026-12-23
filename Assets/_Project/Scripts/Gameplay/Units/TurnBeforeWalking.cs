using Stilargo.Core.Animation;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Units
{
    /// <summary>
    /// Keeps a soldier from gliding backwards when it sets off or turns round. A NavMeshAgent keeps its old momentum
    /// while its body already faces the new way; during such a turn this steers the body and lets it move only
    /// where it faces. The rules live in <see cref="TurningStride"/>.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class TurnBeforeWalking : MonoBehaviour
    {
        private const float MinWantedMetresPerSecond = 0.1f;

        private NavMeshAgent _agent;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
        }

        private void OnDisable()
        {
            _agent.updateRotation = true;
        }

        private void Update()
        {
            Vector3 wanted = WantedVelocity();
            Vector3 facing = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            bool isTurning = wanted.magnitude > MinWantedMetresPerSecond
                && TurningStride.MustTurnFirst(facing.ToNumerics(), wanted.ToNumerics());
            _agent.updateRotation = !isTurning;
            if (!isTurning)
            {
                return;
            }

            Quaternion goal = Quaternion.LookRotation(wanted, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, goal, _agent.angularSpeed * Time.deltaTime);
            Vector3 turned = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            _agent.velocity = TurningStride.CarriedVelocity(turned.ToNumerics(), _agent.velocity.ToNumerics()).ToUnity();
        }

        // On a ferry crossing the boat moves the soldier; without a path it is only being nudged aside.
        private Vector3 WantedVelocity()
        {
            bool isWalking = _agent.enabled && _agent.isOnNavMesh && !_agent.isOnOffMeshLink && _agent.hasPath && !_agent.isStopped;
            return isWalking ? Vector3.ProjectOnPlane(_agent.desiredVelocity, Vector3.up) : Vector3.zero;
        }
    }
}
