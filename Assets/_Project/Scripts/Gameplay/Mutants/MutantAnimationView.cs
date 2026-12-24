using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Mutants;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>
    /// Plays a mutant's pose on its model's Animator and turns a standing mutant towards what it attacks. Sits on
    /// the mutant avatar; the pose rules live in <see cref="MutantPosePicker"/>. Animator states are named after
    /// <see cref="MutantPose"/>.
    /// </summary>
    public sealed class MutantAnimationView : MonoBehaviour
    {
        /// <summary>Animator floats that set how fast the walk and attack states play.</summary>
        public const string WalkSpeedParameter = "WalkSpeed";
        public const string AttackSpeedParameter = "AttackSpeed";

        private const float CrossFadeSeconds = 0.2f;
        private const float HitFadeSeconds = 0.075f;
        // Outside this range a sped-up or slowed-down clip looks wrong, so the feet slip a little instead.
        private const float MinPlaybackRate = 0.5f;
        private const float MaxPlaybackRate = 2f;

        [SerializeField] private Animator _animator;
        [SerializeField] private float _walkClipMetresPerSecond;
        [SerializeField] private float _attackClipSeconds;
        [SerializeField] private float _hitClipSeconds;

        private CombatUnit _unit;
        private NavMeshAgent _agent;
        private MutantSettings _settings;
        private MutantPosePicker _picker;
        private MutantWanderer _wanderer;
        private ICombatTarget _prey;
        private MutantPose _pose = MutantPose.Idle;
        private float _lastSwingTime = float.NegativeInfinity;
        private float _swingSeconds;
        private bool _isSubscribed;

        private bool IsConstructed => _unit != null;

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        /// <summary>Call once the unit is constructed.</summary>
        public void Construct(CombatUnit unit, MutantSettings settings)
        {
            if (IsConstructed)
            {
                throw new InvalidOperationException($"{name} is already constructed.");
            }

            _unit = unit != null ? unit : throw new ArgumentNullException(nameof(unit));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _agent = unit.GetComponent<NavMeshAgent>();
            _wanderer = unit.GetComponent<MutantWanderer>();
            _picker = new MutantPosePicker();
            _swingSeconds = ContactTiming.MutantSwing(settings.SecondsBetweenAttacks);
            _animator.SetFloat(AttackSpeedParameter, _attackClipSeconds / _swingSeconds);
            Subscribe();
        }

        private void Update()
        {
            if (!IsConstructed)
            {
                return;
            }

            HitReaction reaction = _unit.Combat.Reaction;
            bool reacting = !_unit.IsDown && reaction != null && reaction.IsActive;
            if (reacting || _unit.IsDown)
            {
                _prey = null;
            }

            float speed = CurrentSpeed();
            _animator.SetFloat(WalkSpeedParameter, PlaybackRate(speed, _walkClipMetresPerSecond));
            var input = new MutantPoseInput
            {
                SpeedMetresPerSecond = reacting || _unit.Combat.IsWindingUp ? 0f : speed,
                IsDown = _unit.IsDown,
                IsTakenDown = _wanderer != null && _wanderer.IsTakenDown,
                IsReactingToHit = reacting,
                IsAttacking = IsAttacking(),
            };
            if (input.IsAttacking)
            {
                TurnTowardsPrey();
            }

            _animator.speed = reacting ? _hitClipSeconds / HitReaction.StaggerSeconds : 1f;
            Show(_picker.Pick(input));
        }

        // On a window sill the crossing moves the body, so the agent itself has no speed.
        private float CurrentSpeed()
        {
            if (_agent.TryGetClimbProgress(out _))
            {
                return _walkClipMetresPerSecond;
            }

            return _agent.enabled ? _agent.velocity.magnitude : 0f;
        }

        private static float PlaybackRate(float speed, float clipSpeed)
        {
            return Mathf.Clamp(speed / clipSpeed, MinPlaybackRate, MaxPlaybackRate);
        }

        private bool IsAttacking()
        {
            return _prey != null && _prey.IsAlive
                && Time.time - _lastSwingTime < _swingSeconds;
        }

        // Only a standing mutant: a walking one is turned by its NavMeshAgent.
        private void TurnTowardsPrey()
        {
            if (!_unit.IsAlive || !_agent.enabled || _agent.velocity.sqrMagnitude > 0.01f)
            {
                return;
            }

            Transform body = _unit.transform;
            Vector3 toPrey = _prey.Position.ToUnity() - body.position;
            toPrey.y = 0f;
            if (toPrey.sqrMagnitude < Mathf.Epsilon)
            {
                return;
            }

            Quaternion facing = Quaternion.LookRotation(toPrey);
            body.rotation = Quaternion.RotateTowards(body.rotation, facing, _settings.TurnDegreesPerSecond * Time.deltaTime);
        }

        private void Show(MutantPose pose)
        {
            if (pose == _pose)
            {
                return;
            }

            _pose = pose;
            if (pose == MutantPose.Takedown || pose == MutantPose.Death)
            {
                Debug.Log($"[TakedownTrace] {_unit.name} plays {pose}; state exists: {_animator.HasState(0, Animator.StringToHash(pose.ToString()))}");
            }

            float fade = pose == MutantPose.Hit ? HitFadeSeconds : CrossFadeSeconds;
            _animator.CrossFadeInFixedTime(pose.ToString(), fade, 0, 0f);
        }

        private void OnSwing(ICombatTarget target)
        {
            _prey = target;
            _lastSwingTime = Time.time;
            _pose = MutantPose.Attack;
            _animator.CrossFadeInFixedTime(_pose.ToString(), CrossFadeSeconds, 0, 0f);
        }

        // The body stays behind, already lying in the last frame of its death clip, and sinks away later.
        private void OnDied()
        {
            enabled = false;
            FallenBody.Lay(transform, _settings.CorpseSeconds);
        }

        private void Subscribe()
        {
            if (!IsConstructed || _isSubscribed)
            {
                return;
            }

            _unit.Combat.SwingStarted += OnSwing;
            _unit.Died += OnDied;
            _isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_isSubscribed)
            {
                return;
            }

            _unit.Combat.SwingStarted -= OnSwing;
            _unit.Died -= OnDied;
            _isSubscribed = false;
        }
    }
}
