using System;
using Stilargo.Core.Animation;
using Stilargo.Core.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Animation
{
    /// <summary>
    /// Plays the unit's pose on its avatar's Animator. Sits on the unit root next to the NavMeshAgent;
    /// the pose rules live in <see cref="UnitPosePicker"/>. Animator states are named after <see cref="UnitPose"/>.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class UnitAnimationView : MonoBehaviour
    {
        // Below a slow walk the unit reads as standing; aiming lingers after each shot so bursts do not flicker.
        private const float DefaultRunThresholdMetresPerSecond = 0.5f;
        private const float DefaultAimHoldSeconds = 2f;
        private const float DefaultCrossFadeSeconds = 0.25f;

        // Measured from the clips by the scene creator; these defaults are only stand-ins until then.
        private const float DefaultRunClipMetresPerSecond = 3.6f;
        private const float DefaultRunClipSeconds = 0.93f;
        private const float DefaultWalkClipMetresPerSecond = 1f;
        private const float DefaultWalkClipSeconds = 1.33f;

        // Only the soldiers' controller has it: the rifle pose laid over the walking legs.
        private const int UpperBodyLayer = 1;

        // Outside this range a sped-up or slowed-down run looks wrong, so the feet slip a little instead.
        private const float MinRunPlaybackRate = 0.4f;
        private const float MaxRunPlaybackRate = 1.6f;

        // A walk sped up further than this scurries; the jog takes over.
        private const float MaxWalkPlaybackRate = 1.6f;

        /// <summary>The Animator float that sets how fast the run state plays.</summary>
        public const string RunSpeedParameter = "RunSpeed";

        /// <summary>The Animator float that mixes the soldiers' walk (0) into their jog (1).</summary>
        public const string JogWeightParameter = "JogWeight";

        [SerializeField] private Animator _animator;
        [SerializeField, Min(0.01f)] private float _runThresholdMetresPerSecond = DefaultRunThresholdMetresPerSecond;
        [SerializeField, Min(0f)] private float _aimHoldSeconds = DefaultAimHoldSeconds;
        [SerializeField, Min(0f)] private float _crossFadeSeconds = DefaultCrossFadeSeconds;
        [SerializeField, Min(0.1f)] private float _runClipMetresPerSecond = DefaultRunClipMetresPerSecond;
        [SerializeField, Min(0.1f)] private float _runClipSeconds = DefaultRunClipSeconds;
        [SerializeField, Min(0.1f)] private float _walkClipMetresPerSecond = DefaultWalkClipMetresPerSecond;
        [SerializeField, Min(0.1f)] private float _walkClipSeconds = DefaultWalkClipSeconds;

        private NavMeshAgent _agent;
        private UnitPosePicker _picker;
        private UnitCombat _combat;
        private StrideBlend _stride;
        private float _lastShotTime = float.NegativeInfinity;
        private string _stateName = UnitPose.Idle.ToString();
        private bool _isArmed = true;
        private bool _isSubscribed;

        /// <summary>The avatar that is seen; it stays behind as a body when the unit dies.</summary>
        public Transform Body => _animator.transform;

        private bool IsConstructed => _combat != null;

        private bool HasUpperBodyLayer => _animator.layerCount > UpperBodyLayer;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _picker = new UnitPosePicker(_runThresholdMetresPerSecond, _aimHoldSeconds);
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        /// <summary>Plays poses on a different avatar, such as the mutant model replacing a cloned soldier's.</summary>
        public void UseAvatar(Animator animator)
        {
            if (IsConstructed)
            {
                throw new InvalidOperationException($"{name} is already constructed; swap the avatar before Construct.");
            }

            if (animator == null)
            {
                throw new ArgumentNullException(nameof(animator));
            }

            _animator = animator;
            // The measured speed belongs to the replaced model's run.
            _runClipMetresPerSecond = DefaultRunClipMetresPerSecond;
        }

        /// <summary>For a soldier who has no gun: its arms hang and swing instead of holding one.</summary>
        public void DropRifle()
        {
            _isArmed = false;
        }

        public void Construct(UnitCombat combat)
        {
            if (IsConstructed)
            {
                throw new InvalidOperationException($"{name} is already constructed.");
            }

            if (_animator == null)
            {
                throw new InvalidOperationException($"{name} needs an Animator assigned.");
            }

            _combat = combat ?? throw new ArgumentNullException(nameof(combat));
            Subscribe();
        }

        private void Update()
        {
            if (!IsConstructed)
            {
                return;
            }

            float speed = CurrentSpeed();
            MatchRunToSpeed(speed);
            UnitPose pose = _picker.Pick(CurrentInput(speed));
            FadeUpperBody(pose);
            string stateName = UnitPoseState.NameFor(pose, _isArmed);
            if (stateName == _stateName)
            {
                return;
            }

            _stateName = stateName;
            _animator.CrossFadeInFixedTime(stateName, _crossFadeSeconds);
        }

        // Plays the run as fast as the unit really moves, so its feet stay planted instead of gliding.
        private void MatchRunToSpeed(float speedMetresPerSecond)
        {
            float rate = speedMetresPerSecond / _runClipMetresPerSecond;
            if (HasUpperBodyLayer)
            {
                _stride ??= CreateStrideBlend();
                _animator.SetFloat(JogWeightParameter, _stride.JogWeight(speedMetresPerSecond));
                rate = _stride.PlaybackRate(speedMetresPerSecond);
            }

            _animator.SetFloat(RunSpeedParameter, Mathf.Clamp(rate, MinRunPlaybackRate, MaxRunPlaybackRate));
        }

        private StrideBlend CreateStrideBlend()
        {
            Gait walk = new Gait(_walkClipMetresPerSecond, _walkClipSeconds);
            return new StrideBlend(walk, new Gait(_runClipMetresPerSecond, _runClipSeconds), MaxWalkPlaybackRate);
        }

        // The rifle stays up while the legs walk; the standing poses bring their own upper body.
        private void FadeUpperBody(UnitPose pose)
        {
            if (!HasUpperBodyLayer)
            {
                return;
            }

            float goal = _isArmed && pose == UnitPose.Run ? 1f : 0f;
            float step = Time.deltaTime / Mathf.Max(_crossFadeSeconds, Time.deltaTime);
            _animator.SetLayerWeight(UpperBodyLayer, Mathf.MoveTowards(_animator.GetLayerWeight(UpperBodyLayer), goal, step));
        }

        private float CurrentSpeed()
        {
            return _agent.enabled ? _agent.velocity.magnitude : 0f;
        }

        private UnitPoseInput CurrentInput(float speedMetresPerSecond)
        {
            bool isInCover = _combat.Protection.HitChanceMultiplier < 1f;
            return new UnitPoseInput(speedMetresPerSecond, Time.time - _lastShotTime, isInCover);
        }

        private void OnShot(ICombatTarget target)
        {
            _lastShotTime = Time.time;
        }

        private void Subscribe()
        {
            if (!IsConstructed || _isSubscribed)
            {
                return;
            }

            _combat.Fired += OnShot;
            _combat.Missed += OnShot;
            _isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_isSubscribed)
            {
                return;
            }

            _combat.Fired -= OnShot;
            _combat.Missed -= OnShot;
            _isSubscribed = false;
        }
    }
}
