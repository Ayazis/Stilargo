using System;
using System.Collections.Generic;
using Stilargo.Core.Interiors.BreakIns;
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
    /// Lets a mutant bash what is shut (rules in <see cref="Basher{TWayIn}"/>). A shut door cuts its path short, so the
    /// mutant stops in front of it; while bashing it faces the door and keeps its search on the far side, and once the
    /// door gives it walks on. With a <see cref="BreakIn"/> it also picks a door or window to go to by itself.
    /// </summary>
    public sealed class DoorBreaker : MonoBehaviour
    {
        // Slower than this counts as stopped: a path cut short at a shut door ends right in front of it.
        private const float StuckSpeedMetresPerSecond = 0.2f;

        private readonly List<IBasher> _bashers = new List<IBasher>();
        private CombatUnit _unit;
        private MutantWanderer _wanderer;
        private NavMeshAgent _agent;
        private WalkableHouses _houses;
        private BreakIn _breakIn;
        private Action<System.Numerics.Vector3, float> _makeNoise;
        private float _noiseMetres;

        private bool IsConstructed => _houses != null;

        public void Construct(HouseDoors doors, WalkableHouses houses, Action<System.Numerics.Vector3, float> makeNoise)
        {
            if (IsConstructed)
            {
                throw new InvalidOperationException($"{name} is already constructed.");
            }

            _houses = houses ?? throw new ArgumentNullException(nameof(houses));
            _makeNoise = makeNoise ?? throw new ArgumentNullException(nameof(makeNoise));
            _noiseMetres = (doors ?? throw new ArgumentNullException(nameof(doors))).Settings.BashNoiseMetres;
            Use(new DoorBasher(doors));
        }

        /// <summary>From now on it looks for a way into the house its prey is in, and also bashes with <paramref name="windows"/>.</summary>
        public void BreakInWith(BreakIn breakIn, WindowBasher windows)
        {
            _breakIn = breakIn ?? throw new ArgumentNullException(nameof(breakIn));
            Use(windows ?? throw new ArgumentNullException(nameof(windows)));
        }

        // The bashers live as long as this component, so these subscriptions never need removing.
        private void Use<TWayIn>(Basher<TWayIn> basher)
            where TWayIn : class, IWayIn
        {
            basher.NoiseMade += target => _makeNoise(target.Spot.Centre, _noiseMetres);
            basher.Gave += _ => OnGave();
            _bashers.Add(basher);
        }

        private void Awake()
        {
            _unit = GetComponent<CombatUnit>();
            _wanderer = GetComponent<MutantWanderer>();
            _agent = GetComponent<NavMeshAgent>();
        }

        private void OnDestroy()
        {
            _breakIn?.GiveUp();
        }

        // After the wanderer's Update, so facing the door wins over its look-around turn.
        private void LateUpdate()
        {
            if (!IsConstructed || _unit == null || _wanderer == null)
            {
                return;
            }

            BasherState state = StateNow();
            if (_breakIn != null && _breakIn.Tick(state, Time.deltaTime))
            {
                HeadForWayIn();
            }

            if (!_unit.IsAlive)
            {
                return;
            }

            foreach (IBasher basher in _bashers)
            {
                basher.Tick(state, Time.deltaTime);
                if (basher.IsBashing)
                {
                    KeepAt(basher);
                    return;
                }
            }
        }

        private void HeadForWayIn()
        {
            bool isShutOut = _breakIn.Target != null;
            _wanderer.Mind.IsKeptOut = isShutOut;
            if (isShutOut)
            {
                _wanderer.TakeDetour(_breakIn.Destination.ToUnity());
                return;
            }

            _wanderer.EndDetour();
        }

        private void KeepAt(IBasher basher)
        {
            _wanderer.Mind.KeepSearching(basher.Goal);
            Vector3 toTarget = basher.TargetSpot.Centre.ToUnity() - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0f)
            {
                transform.rotation = Quaternion.LookRotation(toTarget);
            }
        }

        private BasherState StateNow()
        {
            System.Numerics.Vector3 position = transform.position.ToNumerics();
            int floor = _houses.FloorOf(transform.position);
            MutantMind mind = _wanderer.Mind;
            if (!_unit.IsAlive || !mind.IsHuntingPrey)
            {
                return BasherState.Idle(position, floor);
            }

            bool isStuck = _agent.velocity.magnitude < StuckSpeedMetresPerSecond;
            return mind.IsBesieging
                ? BasherState.Besieging(position, floor, mind.Quarry, isStuck)
                : BasherState.Hunting(position, floor, mind.Quarry, isStuck);
        }

        private void OnGave()
        {
            _breakIn?.Reconsider();
            _wanderer.Repath();
        }
    }
}
