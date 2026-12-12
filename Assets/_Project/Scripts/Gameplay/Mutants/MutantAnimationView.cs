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
        /// <summary>Animator floats that set how fast the walk, run and attack states play.</summary>
        public const string WalkSpeedParameter = "WalkSpeed";
        public const string RunSpeedParameter = "RunSpeed";
        public const string AttackSpeedParameter = "AttackSpeed";

        private const float CrossFadeSeconds = 0.2f;
        private const float FacingSlackDegrees = 20f;
        // Outside this range a sped-up or slowed-down clip looks wrong, so the feet slip a little instead.
        private const float MinPlaybackRate = 0.5f;
        private const float MaxPlaybackRate = 2f;

        [SerializeField] private Animator _animator;
        [SerializeField] private float _walkClipMetresPerSecond;
        [SerializeField] private float _runClipMetresPerSecond;
        [SerializeField] private float _attackClipSeconds;
        [SerializeField] private float _hitClipSeconds;

        private CombatUnit _unit;
        private NavMeshAgent _agent;
        private MutantSettings _settings;
        private MutantPosePicker _picker;
        private ICombatTarget _prey;
        private MutantPose _pose = MutantPose.Idle;
        private float _lastSwingTime = float.NegativeInfinity;
        private float _lastHitTime = float.NegativeInfinity;
        private float _lastHealthFraction;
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
            float runThreshold = (settings.WanderSpeedMetresPerSecond + settings.MoveSpeedMetresPerSecond) / 2f;
            _picker = new MutantPosePicker(runThreshold);
            _lastHealthFraction = unit.HealthFraction;
            float swing = Mathf.Max(settings.SecondsBetweenAttacks, Mathf.Epsilon);
            _animator.SetFloat(AttackSpeedParameter, Mathf.Clamp(_attackClipSeconds / swing, 1f, MaxPlaybackRate));
            Subscribe();
        }

        private void Update()
        {
            if (!IsConstructed)
            {
                return;
            }

            NoticeHits();
            float speed = _agent.enabled ? _agent.velocity.magnitude : 0f;
            _animator.SetFloat(WalkSpeedParameter, PlaybackRate(speed, _walkClipMetresPerSecond));
            _animator.SetFloat(RunSpeedParameter, PlaybackRate(speed, _runClipMetresPerSecond));
            var input = new MutantPoseInput
            {
                SpeedMetresPerSecond = speed,
                IsDown = _unit.IsDown,
                IsReactingToHit = Time.time - _lastHitTime < _hitClipSeconds,
                IsAttacking = IsAttacking(),
            };
            input.IsTurning = input.IsAttacking && TurnTowardsPrey();
            Show(_picker.Pick(input));
        }

        private static float PlaybackRate(float speed, float clipSpeed)
        {
            return Mathf.Clamp(speed / clipSpeed, MinPlaybackRate, MaxPlaybackRate);
        }

        private void NoticeHits()
        {
            float health = _unit.HealthFraction;
            if (health < _lastHealthFraction && Time.time - _lastHitTime >= _settings.HitReactionCooldownSeconds)
            {
                _lastHitTime = Time.time;
            }

            _lastHealthFraction = health;
        }

        // A swing is remembered a little past the next one due, so the attack does not flicker between bites.
        private bool IsAttacking()
        {
            return _prey != null && _prey.IsAlive
                && Time.time - _lastSwingTime <= _settings.SecondsBetweenAttacks * 1.5f;
        }

        // Only a standing mutant: a walking one is turned by its NavMeshAgent.
        private bool TurnTowardsPrey()
        {
            if (!_unit.IsAlive || !_agent.enabled || _agent.velocity.sqrMagnitude > 0.01f)
            {
                return false;
            }

            Transform body = _unit.transform;
            Vector3 toPrey = _prey.Position.ToUnity() - body.position;
            toPrey.y = 0f;
            if (toPrey.sqrMagnitude < Mathf.Epsilon)
            {
                return false;
            }

            float angle = Vector3.Angle(body.forward, toPrey);
            Quaternion facing = Quaternion.LookRotation(toPrey);
            body.rotation = Quaternion.RotateTowards(body.rotation, facing, _settings.TurnDegreesPerSecond * Time.deltaTime);
            return angle > FacingSlackDegrees;
        }

        private void Show(MutantPose pose)
        {
            if (pose == _pose)
            {
                return;
            }

            _pose = pose;
            _animator.CrossFadeInFixedTime(pose.ToString(), CrossFadeSeconds);
        }

        private void OnSwing(ICombatTarget target)
        {
            _prey = target;
            _lastSwingTime = Time.time;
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

            _unit.Combat.Fired += OnSwing;
            _unit.Combat.Missed += OnSwing;
            _unit.Died += OnDied;
            _isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_isSubscribed)
            {
                return;
            }

            _unit.Combat.Fired -= OnSwing;
            _unit.Combat.Missed -= OnSwing;
            _unit.Died -= OnDied;
            _isSubscribed = false;
        }
    }
}
