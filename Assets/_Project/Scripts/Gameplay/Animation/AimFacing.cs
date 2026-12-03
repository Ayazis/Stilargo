using System;
using Stilargo.Core.Animation;
using Stilargo.Core.Combat;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Animation
{
    /// <summary>
    /// Points the soldier at what it is shooting: a standing unit turns on the spot towards its last target, and
    /// after the animation the spine and chest twist (within limits) so the rifle lines up even while running.
    /// Each shot also kicks the chest back a little. Sits on the unit root next to the NavMeshAgent.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class AimFacing : MonoBehaviour
    {
        private const float DefaultTurnDegreesPerSecond = 360f;
        private const float DefaultAimHoldSeconds = 2f;
        private const float DefaultStandingSpeedMetresPerSecond = 0.5f;
        private const float DefaultMaxTwistYawDegrees = 60f;
        private const float DefaultMaxTwistPitchDegrees = 35f;
        private const float DefaultTwistBlendPerSecond = 4f;
        private const float DefaultChestRecoilDegrees = 3f;
        private const float DefaultRecoverySeconds = 0.12f;

        // The chest carries the shoulders and turns a little more than the lower spine.
        private const float SpineShare = 0.4f;
        private const float ChestShare = 0.6f;

        [SerializeField, Min(0f)] private float _turnDegreesPerSecond = DefaultTurnDegreesPerSecond;
        [SerializeField, Min(0f)] private float _aimHoldSeconds = DefaultAimHoldSeconds;
        [SerializeField, Min(0f)] private float _standingSpeedMetresPerSecond = DefaultStandingSpeedMetresPerSecond;
        [SerializeField, Range(0f, 90f)] private float _maxTwistYawDegrees = DefaultMaxTwistYawDegrees;
        [SerializeField, Range(0f, 90f)] private float _maxTwistPitchDegrees = DefaultMaxTwistPitchDegrees;
        [SerializeField, Min(0.01f)] private float _twistBlendPerSecond = DefaultTwistBlendPerSecond;
        [SerializeField, Min(0f)] private float _chestRecoilDegrees = DefaultChestRecoilDegrees;
        [SerializeField, Min(0.01f)] private float _recoverySeconds = DefaultRecoverySeconds;

        private NavMeshAgent _agent;
        private Renderer _skin;
        private Transform _spine;
        private Transform _chest;
        private AimTwistLimits _limits;
        private RecoilKick _recoil;
        private UnitCombat _combat;
        private ICombatTarget _target;
        private float _lastShotTime = float.NegativeInfinity;
        private float _twistWeight;
        private bool _isSubscribed;

        private bool IsConstructed => _combat != null;

        private bool IsAiming => _target != null && Time.time - _lastShotTime <= _aimHoldSeconds;

        private bool IsStanding => !_agent.enabled || _agent.velocity.magnitude < _standingSpeedMetresPerSecond;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            Animator animator = GetComponentInChildren<Animator>();
            if (animator == null)
            {
                throw new InvalidOperationException($"{nameof(AimFacing)} on '{name}' needs an avatar Animator below it.");
            }

            _spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            _chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            if (_spine == null || _chest == null)
            {
                throw new InvalidOperationException($"{nameof(AimFacing)} on '{name}' needs a humanoid avatar with spine and chest.");
            }

            _skin = animator.GetComponentInChildren<SkinnedMeshRenderer>();
            _limits = new AimTwistLimits(_maxTwistYawDegrees, _maxTwistPitchDegrees);
            _recoil = new RecoilKick(_recoverySeconds);
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        public void Construct(UnitCombat combat)
        {
            if (IsConstructed)
            {
                throw new InvalidOperationException($"{name} is already constructed.");
            }

            _combat = combat ?? throw new ArgumentNullException(nameof(combat));
            Subscribe();
        }

        private void Update()
        {
            if (!IsAiming || !IsStanding)
            {
                return;
            }

            Vector3 toTarget = _target.Position.ToUnity() - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude <= Mathf.Epsilon)
            {
                return;
            }

            Quaternion facing = Quaternion.LookRotation(toTarget, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, _turnDegreesPerSecond * Time.deltaTime);
        }

        private void LateUpdate()
        {
            _recoil.Tick(Time.deltaTime);
            float goal = IsAiming ? 1f : 0f;
            _twistWeight = Mathf.MoveTowards(_twistWeight, goal, _twistBlendPerSecond * Time.deltaTime);

            // An unseen avatar is not re-posed by its Animator (culling), so twisting it again would add up.
            if (_twistWeight <= 0f || (_skin != null && !_skin.isVisible))
            {
                return;
            }

            AimTwist twist = TwistTowardsTarget();
            float yaw = twist.YawDegrees * _twistWeight;
            float pitch = twist.PitchDegrees * _twistWeight;
            Twist(_spine, yaw * SpineShare, pitch * SpineShare);
            Twist(_chest, yaw * ChestShare, (pitch * ChestShare) + (_chestRecoilDegrees * _recoil.Amount));
        }

        private AimTwist TwistTowardsTarget()
        {
            if (_target == null)
            {
                return new AimTwist(0f, 0f);
            }

            Vector3 local = transform.InverseTransformDirection(_target.Position.ToUnity() - _chest.position);
            float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            float flat = new Vector2(local.x, local.z).magnitude;
            float pitch = Mathf.Atan2(local.y, flat) * Mathf.Rad2Deg;
            return AimTwist.Towards(yaw, pitch, _limits);
        }

        // Pitch is positive upwards; Unity turns about +X forwards and down, hence the minus.
        private void Twist(Transform bone, float yawDegrees, float pitchDegrees)
        {
            Quaternion turn = Quaternion.AngleAxis(yawDegrees, transform.up) * Quaternion.AngleAxis(-pitchDegrees, transform.right);
            bone.rotation = turn * bone.rotation;
        }

        private void OnShot(ICombatTarget target)
        {
            _target = target;
            _lastShotTime = Time.time;
            _recoil.Kick();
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
