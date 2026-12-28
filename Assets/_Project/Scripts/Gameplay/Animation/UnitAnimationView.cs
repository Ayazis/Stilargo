using System;
using Stilargo.Core.Animation;
using Stilargo.Core.Boats;
using Stilargo.Core.Combat;
using Stilargo.Gameplay.Units;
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

        // Only the soldiers have a masked layer for weapons and gestures.
        private const int UpperBodyLayer = 1;
        private const float GestureFadeSeconds = 0.09f;

        // Soldiers step along at any speed that shows: hurt, carrying or staggering ones move slower than a slow walk.
        private const float StepThresholdMetresPerSecond = 0.08f;
        private const float MinStepPlaybackRate = 0.08f;

        /// <summary>How fast the crouched walk clip covers the ground; a test measures it from the clip.</summary>
        public const float CrouchClipMetresPerSecond = 0.74f;
        private const int LocomotionLayer = 0;

        // The clips kneel down and rise in close to two seconds; played this fast a key press still feels answered.
        private const float DefaultGetDownSeconds = 1.1f;
        private const float DefaultGetUpSeconds = 1.1f;

        // Between standing and lying the bodies are far apart, so the blend takes a little longer.
        private const float ProneCrossFadeSeconds = 0.35f;

        /// <summary>How fast the crawl with a gun covers the ground; a test measures it from the clip.</summary>
        public const float CrawlClipMetresPerSecond = 0.22f;

        /// <summary>How fast the crawl with empty hands covers the ground; a test measures it from the clip.</summary>
        public const float UnarmedCrawlClipMetresPerSecond = 0.6f;

        /// <summary>How the limping clips cover the ground; a test measures them from the clips.</summary>
        public static readonly Gait LimpWalk = new Gait(1.314f, 1.633f);
        public static readonly Gait LimpRun = new Gait(2.591f, 0.633f);

        // Outside this range a sped-up or slowed-down run looks wrong, so the feet slip a little instead.
        private const float MinRunPlaybackRate = 0.4f;
        private const float MaxRunPlaybackRate = 1.6f;

        // The crawl clip is very slow; hurrying it further than a run still looks better than sliding.
        private const float MaxCrawlPlaybackRate = 2f;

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
        [SerializeField, Min(0.1f)] private float _getDownSeconds = DefaultGetDownSeconds;
        [SerializeField, Min(0.1f)] private float _getUpSeconds = DefaultGetUpSeconds;

        private NavMeshAgent _agent;
        private UnitPosePicker _picker;
        private UnitCombat _combat;
        private StrideBlend _stride;
        private StrideBlend _limp;
        private Func<bool> _isLimping = () => false;
        private readonly FootstepCycle _footsteps = new FootstepCycle();
        private float _lastShotTime = float.NegativeInfinity;
        private string _stateName = UnitPose.Idle.ToString();
        private bool _isSubscribed;
        private string _upperState;
        private ProneSequence _prone;
        private RiderMotion _ride;
        private bool _isRiding;

        public SoldierActions Actions { get; private set; }

        public event Action FootPlanted;

        /// <summary>The avatar that is seen; it stays behind as a body when the unit dies.</summary>
        public Transform Body => _animator.transform;

        /// <summary>True from the first move down onto the belly until the unit is up again.</summary>
        public bool IsLying => _prone.IsLying;

        private bool IsConstructed => _combat != null;

        private bool HasUpperBodyLayer => _animator.layerCount > UpperBodyLayer;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _picker = new UnitPosePicker(_runThresholdMetresPerSecond, _aimHoldSeconds);
            _prone = new ProneSequence(_getDownSeconds, _getUpSeconds);
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
            Actions?.Clear();
            _footsteps.Reset();
            _upperState = null;
            _stateName = null;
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
            // The bootstrapper runs before Animator initialization, so layerCount may still be zero.
            if (combat.Gear != null)
            {
                Actions = new SoldierActions(combat.Gear);
            }
            Subscribe();
        }

        /// <summary>From now on the unit limps for as long as this holds.</summary>
        public void LimpWhile(Func<bool> isLimping)
        {
            _isLimping = isLimping ?? throw new ArgumentNullException(nameof(isLimping));
        }

        private void Update()
        {
            if (!IsConstructed)
            {
                return;
            }

            Actions?.Tick(Time.deltaTime);
            LookAtRide();
            float speed = CurrentSpeed();
            bool stepping = HasUpperBodyLayer && speed > StepThresholdMetresPerSecond;
            bool sneaking = stepping && !_isRiding && _combat.Movement.IsSneaking;
            UnitPose pose = stepping ? UnitPose.Run : _picker.Pick(CurrentInput(speed));
            string proneState = AdvanceProne(speed);
            MatchRunToSpeed(speed);
            FadeUpperBody(pose);
            TraceTakedown();
            bool holdsRifle = _combat.IsArmed && Actions?.IsPistol != true;
            string stateName = IsClimbing() ? UnitPoseState.Climb
                : _isRiding && _ride.Sitting > 0f ? UnitPoseState.Sit
                : IsTakingDown() ? SoldierActions.Takedown
                : proneState ?? (sneaking ? SoldierActions.CrouchWalk
                    : _isLimping() ? UnitPoseState.NameForLimping(pose, holdsRifle)
                    : UnitPoseState.NameFor(pose, holdsRifle));
            if (stateName == _stateName)
            {
                return;
            }

            if (_stateName == SoldierActions.Takedown)
            {
                Debug.Log($"[TakedownTrace] leaves for {stateName}: action {Actions?.Current} path {_agent.hasPath}");
            }

            float fade = IsProneState(stateName) || IsProneState(_stateName) ? ProneCrossFadeSeconds : _crossFadeSeconds;
            _stateName = stateName;
            if (stateName == SoldierActions.Takedown)
            {
                Debug.Log($"[TakedownTrace] {name} stabs; state exists: {_animator.HasState(LocomotionLayer, Animator.StringToHash(stateName))}");
            }

            _animator.CrossFadeInFixedTime(stateName, fade, LocomotionLayer);
        }

        // Someone in a boat walks and sits as the boat says, whatever posture was chosen on land. Only soldiers take it.
        private void LookAtRide()
        {
            _isRiding = HasUpperBodyLayer && _agent.TryGetRide(out _ride);
            if (Actions != null)
            {
                Actions.AreHandsTaken = _isRiding && _ride.IsRowing;
            }
        }

        private static bool IsProneState(string stateName)
        {
            return stateName != null && stateName.StartsWith(ProneSequence.StatePrefix, StringComparison.Ordinal);
        }

        // Only the soldiers have the clips.
        private string AdvanceProne(float speedMetresPerSecond)
        {
            if (!HasUpperBodyLayer)
            {
                return null;
            }

            bool wantsProne = !_isRiding && _combat.Movement.Current == Posture.Prone;
            bool isMoving = speedMetresPerSecond > StepThresholdMetresPerSecond;
            string state = _prone.Advance(new ProneInput(wantsProne, isMoving, _combat.IsArmed), Time.deltaTime);
            _animator.SetFloat(ProneSequence.ProgressParameter, _prone.Progress);
            return state;
        }

        // A new walk ends the gesture, so the legs never slide through the stab. Speed cannot tell: the soldier is
        // usually still braking when the blow starts.
        private bool IsTakingDown()
        {
            if (Actions?.Current != HandAction.Takedown)
            {
                return false;
            }

            if (!_agent.enabled || !_agent.hasPath)
            {
                return true;
            }

            Actions.Clear();
            return false;
        }

        private float _nextTrace;

        private void TraceTakedown()
        {
            if (_stateName != SoldierActions.Takedown || Time.time < _nextTrace)
            {
                return;
            }

            _nextTrace = Time.time + 0.2f;
            AnimatorClipInfo[] clips = _animator.GetCurrentAnimatorClipInfo(LocomotionLayer);
            AnimatorStateInfo state = _animator.GetCurrentAnimatorStateInfo(LocomotionLayer);
            Vector3 hand = transform.InverseTransformPoint(_animator.GetBoneTransform(HumanBodyBones.RightHand).position);
            Debug.Log($"[TakedownTrace] action {Actions?.Current} progress {Actions?.Progress:0.00} path {_agent.hasPath} "
                + $"inTakedown {state.IsName(SoldierActions.Takedown)} clip {(clips.Length > 0 ? clips[0].clip.name + " " + clips[0].clip.length : "none")} hand {hand}");
        }

        private void LateUpdate()
        {
            bool isStriding = _stateName == nameof(UnitPose.Run) || _stateName == UnitPoseState.Limp;
            if (FootPlanted == null || !isStriding || !_animator.isInitialized)
            {
                _footsteps.Reset();
                return;
            }

            AnimatorStateInfo gait = _animator.IsInTransition(LocomotionLayer)
                ? _animator.GetNextAnimatorStateInfo(LocomotionLayer)
                : _animator.GetCurrentAnimatorStateInfo(LocomotionLayer);
            if (!gait.IsName(_stateName))
            {
                return;
            }

            int plants = _footsteps.Advance(gait.normalizedTime);
            for (int plant = 0; plant < plants; plant++)
            {
                FootPlanted?.Invoke();
            }
        }

        // Plays the run as fast as the unit really moves, so its feet stay planted instead of gliding.
        private void MatchRunToSpeed(float speedMetresPerSecond)
        {
            float rate = speedMetresPerSecond / _runClipMetresPerSecond;
            float slowest = MinRunPlaybackRate;
            if (HasUpperBodyLayer)
            {
                StrideBlend stride = CurrentStride();
                _animator.SetFloat(JogWeightParameter, stride.JogWeight(speedMetresPerSecond));
                rate = IsLying ? speedMetresPerSecond / CrawlClipSpeed()
                    : !_isRiding && _combat.Movement.IsSneaking ? speedMetresPerSecond / CrouchClipMetresPerSecond
                    : stride.PlaybackRate(speedMetresPerSecond);
                slowest = MinStepPlaybackRate;
            }

            float fastest = IsLying ? MaxCrawlPlaybackRate : MaxRunPlaybackRate;
            _animator.SetFloat(RunSpeedParameter, Mathf.Clamp(rate, slowest, fastest));
        }

        private float CrawlClipSpeed()
        {
            return _combat.IsArmed ? CrawlClipMetresPerSecond : UnarmedCrawlClipMetresPerSecond;
        }

        private StrideBlend CurrentStride()
        {
            if (_isLimping())
            {
                return _limp ??= new StrideBlend(LimpWalk, LimpRun, MaxWalkPlaybackRate);
            }

            return _stride ??= CreateStrideBlend();
        }

        private StrideBlend CreateStrideBlend()
        {
            Gait walk = new Gait(_walkClipMetresPerSecond, _walkClipSeconds);
            return new StrideBlend(walk, new Gait(_runClipMetresPerSecond, _runClipSeconds), MaxWalkPlaybackRate);
        }

        // Keep the last sample while fading out. Resetting progress here rewinds a finished reload.
        private void FadeUpperBody(UnitPose pose)
        {
            if (!HasUpperBodyLayer)
            {
                return;
            }

            string state = Actions != null ? Actions.UpperBody(pose, Time.time - _lastShotTime)
                : _combat.IsArmed && pose == UnitPose.Run ? SoldierActions.Rifle : null;
            if (_combat.Reaction != null && _combat.Reaction.IsActive)
            {
                state = SoldierActions.Hit;
                _animator.SetFloat(SoldierActions.ProgressParameter, _combat.Reaction.Progress);
            }
            else if (Actions != null && Actions.IsBusy)
            {
                _animator.SetFloat(SoldierActions.ProgressParameter, Actions.Progress);
            }

            // The gestures were made for someone upright; laid over a lying body they reach into the ground.
            if (IsLying)
            {
                state = null;
            }

            if (state != null && state != _upperState)
            {
                _animator.CrossFadeInFixedTime(state, GestureFadeSeconds, UpperBodyLayer, 0f);
            }

            _upperState = state;
            float goal = state == null ? 0f : 1f;
            float step = Time.deltaTime / GestureFadeSeconds;
            _animator.SetLayerWeight(UpperBodyLayer, Mathf.MoveTowards(_animator.GetLayerWeight(UpperBodyLayer), goal, step));
        }

        // Only the soldiers have the clip; its state follows the climb instead of time.
        private bool IsClimbing()
        {
            if (!HasUpperBodyLayer || !_agent.TryGetClimbProgress(out float progress))
            {
                return false;
            }

            _animator.SetFloat(UnitPoseState.ClimbProgressParameter, progress);
            return true;
        }

        private float CurrentSpeed()
        {
            if (_isRiding)
            {
                return _ride.WalkMetresPerSecond;
            }

            return _agent.enabled ? _agent.velocity.magnitude : 0f;
        }

        private UnitPoseInput CurrentInput(float speedMetresPerSecond)
        {
            bool isInCover = _combat.Movement.IsSneaking || _combat.Protection.HitChanceMultiplier < 1f;
            return new UnitPoseInput(speedMetresPerSecond, Time.time - _lastShotTime, isInCover);
        }

        private void OnShot(ICombatTarget target)
        {
            Actions?.Clear();
            _lastShotTime = Time.time;
        }

        private void OnBandage()
        {
            Actions.Begin(HandAction.Bandage, default);
        }

        private void Subscribe()
        {
            if (!IsConstructed || _isSubscribed)
            {
                return;
            }

            _combat.Fired += OnShot;
            _combat.Missed += OnShot;
            if (Actions != null)
            {
                _combat.HandsUsed += Actions.Begin;
                _combat.Gear.Bandaged += OnBandage;
            }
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
            if (Actions != null)
            {
                _combat.HandsUsed -= Actions.Begin;
                _combat.Gear.Bandaged -= OnBandage;
            }
            _isSubscribed = false;
        }
    }
}
