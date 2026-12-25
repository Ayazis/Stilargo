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
    /// after the animation the spine and chest twist (within limits) so the line through both hands, and with it
    /// the rifle, lines up on the target even while running. On the move without a target the same twist carries the
    /// rifle forwards, because the pose laid over the walking legs holds it straight across the body.
    /// Each shot also kicks the chest back a little. Sits on the unit root next to the NavMeshAgent.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class AimFacing : MonoBehaviour, IAim
    {
        private const float DefaultTurnDegreesPerSecond = 360f;
        private const float DefaultAimHoldSeconds = 2f;
        private const float DefaultStandingSpeedMetresPerSecond = 0.5f;
        private const float DefaultMaxTwistYawDegrees = 80f;
        // Left of straight ahead, the way a rifle is carried at a jog.
        private const float DefaultCarriedRifleYawDegrees = -35f;
        private const float DefaultMaxTwistPitchDegrees = 35f;
        private const float DefaultTwistBlendPerSecond = 10f;
        private const float DefaultChestRecoilDegrees = 3f;
        private const float DefaultRecoverySeconds = 0.12f;

        // The upper joint carries the shoulders and turns a little more than the lower one.
        private const float LowerShare = 0.4f;
        private const float UpperShare = 0.6f;

        [SerializeField, Min(0f)] private float _turnDegreesPerSecond = DefaultTurnDegreesPerSecond;
        [SerializeField, Min(0f)] private float _aimHoldSeconds = DefaultAimHoldSeconds;
        [SerializeField, Min(0f)] private float _standingSpeedMetresPerSecond = DefaultStandingSpeedMetresPerSecond;
        [SerializeField, Range(0f, 90f)] private float _maxTwistYawDegrees = DefaultMaxTwistYawDegrees;
        [SerializeField, Range(0f, 90f)] private float _maxTwistPitchDegrees = DefaultMaxTwistPitchDegrees;
        [SerializeField, Min(0.01f)] private float _twistBlendPerSecond = DefaultTwistBlendPerSecond;
        [SerializeField, Range(-90f, 90f)] private float _carriedRifleYawDegrees = DefaultCarriedRifleYawDegrees;
        [SerializeField, Min(0f)] private float _chestRecoilDegrees = DefaultChestRecoilDegrees;
        [SerializeField, Min(0.01f)] private float _recoverySeconds = DefaultRecoverySeconds;

        private NavMeshAgent _agent;
        private Animator _animator;
        private Renderer _skin;
        private Transform _rightHand;
        private Transform _leftHand;
        private Transform _lowerBack;
        private Transform _upperBack;
        private Transform _head;
        private AimTwistLimits _limits;
        private RecoilKick _recoil;
        private UnitCombat _combat;
        private ICombatTarget _target;
        private Vector3 _aimPoint;
        private float _lastShotTime = float.NegativeInfinity;
        private float _twistWeight;
        private float _carryWeight;
        private bool _isSubscribed;
        private UnitAnimationView _view;
        private bool IsUsingHands => _view != null && _view.Actions != null && _view.Actions.IsBusy
            || _combat.Reaction != null && _combat.Reaction.IsActive;

        private bool IsLying => _view != null && _view.IsLying;

        public Vector3 Point => _aimPoint;

        // A downed or fallen body has its animator off: it no longer aims.
        public float Weight => IsPosed ? _twistWeight : 0f;

        private bool IsPosed => _animator != null && _animator.enabled && _animator.gameObject.activeInHierarchy;

        private bool IsConstructed => _combat != null;

        private bool IsAiming => _target != null && Time.time - _lastShotTime <= _aimHoldSeconds;

        // A soldier about to walk off first turns that way; aiming must not turn it back.
        private bool IsStanding => !_agent.enabled
            || (_agent.velocity.magnitude < _standingSpeedMetresPerSecond && !IsSettingOff);

        private bool IsSettingOff => _agent.hasPath && _agent.desiredVelocity.magnitude >= _standingSpeedMetresPerSecond;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _view = GetComponent<UnitAnimationView>();
            _animator = GetComponentInChildren<Animator>();
            if (_animator == null)
            {
                throw new InvalidOperationException($"{nameof(AimFacing)} on '{name}' needs an avatar Animator below it.");
            }

            FindTwistBones();
            _rightHand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
            _leftHand = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
            _head = _animator.GetBoneTransform(HumanBodyBones.Head);
            if (_rightHand == null || _leftHand == null || _head == null)
            {
                throw new InvalidOperationException($"{nameof(AimFacing)} on '{name}' needs a humanoid avatar with head and hands.");
            }

            _skin = _animator.GetComponentInChildren<SkinnedMeshRenderer>();
            _limits = new AimTwistLimits(_maxTwistYawDegrees, _maxTwistPitchDegrees);
            _recoil = new RecoilKick(_recoverySeconds);
        }

        // Some skeletons (3ds Max Biped, as in Rocketbox) hang the thighs from the spine, so twisting it would
        // swing the legs off their stride; there the twist starts one joint higher.
        private void FindTwistBones()
        {
            Transform spine = _animator.GetBoneTransform(HumanBodyBones.Spine);
            Transform chest = _animator.GetBoneTransform(HumanBodyBones.Chest);
            Transform thigh = _animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            if (spine == null || chest == null || thigh == null)
            {
                throw new InvalidOperationException($"{nameof(AimFacing)} on '{name}' needs a humanoid avatar with spine, chest and legs.");
            }

            bool areLegsOnSpine = thigh.IsChildOf(spine);
            Transform upperChest = _animator.GetBoneTransform(HumanBodyBones.UpperChest);
            _lowerBack = areLegsOnSpine ? chest : spine;
            _upperBack = areLegsOnSpine && upperChest != null ? upperChest : chest;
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
            if (!IsConstructed || !_combat.IsArmed || !IsAiming || IsUsingHands)
            {
                return;
            }

            FollowLivingTarget();
            if (!IsPosed || !IsStanding)
            {
                return;
            }

            Vector3 toTarget = _aimPoint - transform.position;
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
            // Twisting bones the Animator no longer re-poses would add up frame after frame.
            // Lying down the rifle already points forwards; the upright twist would wrench the back.
            if (!IsConstructed || !_combat.IsArmed || !IsPosed || IsUsingHands || IsLying)
            {
                _twistWeight = 0f;
                _carryWeight = 0f;
                return;
            }

            float step = _twistBlendPerSecond * Time.deltaTime;
            _twistWeight = Mathf.MoveTowards(_twistWeight, IsAiming ? 1f : 0f, step);
            _carryWeight = Mathf.MoveTowards(_carryWeight, IsStanding ? 0f : 1f, step);
            float weight = Mathf.Max(_twistWeight, _carryWeight);

            // An unseen avatar is not re-posed by its Animator (culling), so twisting it again would add up.
            if (weight <= 0f || (_skin != null && !_skin.isVisible))
            {
                return;
            }

            AimTwist twist = TwistForRifle();
            float yaw = twist.YawDegrees * weight;
            float pitch = twist.PitchDegrees * weight;
            Quaternion unturnedHead = _head.rotation;
            Twist(_lowerBack, yaw * LowerShare, pitch * LowerShare);
            Twist(_upperBack, yaw * UpperShare, (pitch * UpperShare) + (_chestRecoilDegrees * _recoil.Amount));
            LookAhead(unturnedHead);
        }

        // The head does not go round with the torso: it looks where the legs go, or at the target while aiming.
        private void LookAhead(Quaternion unturnedHead)
        {
            float yaw = 0f;
            if (_twistWeight > 0f)
            {
                Vector3 toTarget = transform.InverseTransformDirection(_aimPoint - _head.position);
                yaw = AimTwist.Towards(YawDegrees(toTarget), 0f, _limits).YawDegrees * _twistWeight;
            }

            _head.rotation = Quaternion.AngleAxis(yaw, transform.up) * unturnedHead;
        }

        // A dead target may already be destroyed, so the aim stays where it last stood.
        private void FollowLivingTarget()
        {
            if (_target.IsAlive)
            {
                _aimPoint = _target.Position.ToUnity();
            }
        }

        // The clips hold the rifle well off the body's facing, so the twist turns the hands onto the target, not the chest.
        private AimTwist TwistForRifle()
        {
            Vector3 held = transform.InverseTransformDirection(_leftHand.position - _rightHand.position);
            float yaw = _carriedRifleYawDegrees;
            if (_combat.Gear?.Equipped == Equipment.Pistol)
            {
                // Both hands meet at the pistol grip, so their separation is not a barrel direction.
                held = Vector3.forward;
                yaw = 0f;
            }
            float pitch = PitchDegrees(held);
            if (_twistWeight > 0f)
            {
                Vector3 wanted = transform.InverseTransformDirection(_aimPoint - _rightHand.position);
                yaw = Mathf.LerpAngle(yaw, YawDegrees(wanted), _twistWeight);
                pitch = Mathf.LerpAngle(pitch, PitchDegrees(wanted), _twistWeight);
            }

            return AimTwist.Towards(yaw - YawDegrees(held), pitch - PitchDegrees(held), _limits);
        }

        private static float YawDegrees(Vector3 local)
        {
            return Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
        }

        private static float PitchDegrees(Vector3 local)
        {
            return Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;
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
            _aimPoint = target.Position.ToUnity();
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
