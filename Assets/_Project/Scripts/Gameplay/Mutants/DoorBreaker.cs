using System;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Mutants;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Interiors;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>
    /// Lets a mutant bash the start house's shut doors (rules in <see cref="DoorBasher"/>). A shut door cuts its path
    /// short, so the mutant stops in front of it; while bashing it faces the door and keeps its search on the far
    /// side, and once the door gives it walks on.
    /// </summary>
    public sealed class DoorBreaker : MonoBehaviour
    {
        // Slower than this counts as stopped: a path cut short at a shut door ends right in front of it.
        private const float StuckSpeedMetresPerSecond = 0.2f;

        private CombatUnit _unit;
        private MutantWanderer _wanderer;
        private NavMeshAgent _agent;
        private StartHouseFrame _frame;
        private DoorBasher _basher;
        private Action<System.Numerics.Vector3, float> _makeNoise;
        private float _noiseMetres;

        private bool IsConstructed => _basher != null;

        public void Construct(HouseDoors doors, StartHouseFrame frame, Action<System.Numerics.Vector3, float> makeNoise)
        {
            if (IsConstructed)
            {
                throw new InvalidOperationException($"{name} is already constructed.");
            }

            _frame = frame ?? throw new ArgumentNullException(nameof(frame));
            _makeNoise = makeNoise ?? throw new ArgumentNullException(nameof(makeNoise));
            _noiseMetres = (doors ?? throw new ArgumentNullException(nameof(doors))).Settings.BashNoiseMetres;
            _basher = new DoorBasher(doors);
            _basher.NoiseMade += OnNoise;
            _basher.Gave += OnGave;
        }

        private void Awake()
        {
            _unit = GetComponent<CombatUnit>();
            _wanderer = GetComponent<MutantWanderer>();
            _agent = GetComponent<NavMeshAgent>();
        }

        private void OnDestroy()
        {
            if (IsConstructed)
            {
                _basher.NoiseMade -= OnNoise;
                _basher.Gave -= OnGave;
            }
        }

        // After the wanderer's Update, so facing the door wins over its look-around turn.
        private void LateUpdate()
        {
            if (!IsConstructed || _unit == null || _wanderer == null || !_unit.IsAlive)
            {
                return;
            }

            _basher.Tick(StateNow(), Time.deltaTime);
            if (!_basher.IsBashing)
            {
                return;
            }

            _wanderer.Mind.KeepSearching(_basher.Goal);
            Vector3 toDoor = _basher.Target.Spot.Centre.ToUnity() - transform.position;
            toDoor.y = 0f;
            if (toDoor.sqrMagnitude > 0f)
            {
                transform.rotation = Quaternion.LookRotation(toDoor);
            }
        }

        private BasherState StateNow()
        {
            Vector3 position = transform.position;
            int floor = _frame.FloorOf(position);
            MutantMind mind = _wanderer.Mind;
            bool isKnockedOut = _unit.Vitals.IsDown;
            if (isKnockedOut || !(mind.IsChasing || mind.IsSearching))
            {
                return BasherState.Idle(position.ToNumerics(), floor);
            }

            bool isStuck = _agent.velocity.magnitude < StuckSpeedMetresPerSecond;
            return BasherState.Hunting(position.ToNumerics(), floor, mind.SearchPoint, isStuck);
        }

        private void OnNoise(Door door)
        {
            _makeNoise(door.Spot.Centre, _noiseMetres);
        }

        private void OnGave(Door door)
        {
            _wanderer.Repath();
        }
    }
}
