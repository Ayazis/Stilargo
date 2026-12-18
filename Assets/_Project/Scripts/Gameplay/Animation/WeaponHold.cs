using System;
using Stilargo.Core.Animation;
using Stilargo.Core.Combat;
using UnityEngine;

namespace Stilargo.Gameplay.Animation
{
    /// <summary>
    /// Keeps the rifle in the soldier's hands: the grip at the right hand, the barrel towards the left (support)
    /// hand on the handguard, swung the last bit onto the target while aiming. Each shot kicks the rifle back and up and shows a brief muzzle flash.
    /// Sits on the avatar root; runs after <see cref="AimFacing"/> so it follows the twisted upper body.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class WeaponHold : MonoBehaviour
    {
        private const int ExecutionOrder = 100;
        private const float DefaultRecoilMetres = 0.04f;
        private const float DefaultRecoilPitchDegrees = 4f;
        private const float DefaultRecoverySeconds = 0.12f;
        private const float DefaultFlashSeconds = 0.05f;
        private const float FullTurnDegrees = 360f;
        // Enough to close what the body twist leaves over, without pulling the rifle out of the left hand.
        private const float DefaultMaxAimCorrectionDegrees = 30f;

        // The hand bone sits at the wrist; the palm, and so the grip, is a few centimetres further along the barrel.
        private static readonly Vector3 DefaultGripOffsetMetres = new Vector3(0f, 0f, 0.05f);

        // Hands closer than this give no usable barrel direction, so the body's facing is used instead.
        private const float MinHandSpanMetres = 0.05f;
        private static readonly Vector3 PistolMuzzle = new Vector3(0f, 0.052f, 0.156f);
        private const float ReloadTilt = 22f;
        private const float KnifeRestPitch = 42f;
        private const float KnifeSwingDegrees = 65f;

        [SerializeField] private Transform _rifle;
        [SerializeField] private Transform _muzzle;
        [SerializeField] private GameObject _flash;
        [Tooltip("Where the right hand holds the rifle, in the rifle's own space (metres).")]
        [SerializeField] private Vector3 _gripOffsetMetres = DefaultGripOffsetMetres;
        [Tooltip("Extra turn of the rifle in the hands (pitch, yaw, roll in degrees) to line it up with the clips.")]
        [SerializeField] private Vector3 _holdRotationDegrees = Vector3.zero;
        [SerializeField, Min(0f)] private float _recoilMetres = DefaultRecoilMetres;
        [SerializeField, Min(0f)] private float _recoilPitchDegrees = DefaultRecoilPitchDegrees;
        [SerializeField, Min(0.01f)] private float _recoverySeconds = DefaultRecoverySeconds;
        [SerializeField, Min(0.01f)] private float _flashSeconds = DefaultFlashSeconds;
        [SerializeField, Range(0f, 90f)] private float _maxAimCorrectionDegrees = DefaultMaxAimCorrectionDegrees;

        private Transform _rightHand;
        private Transform _leftHand;
        private RecoilKick _recoil;
        private UnitCombat _combat;
        private IAim _aim;
        private float _flashRemaining;
        private bool _isSubscribed;
        private SoldierActions _actions;
        private Transform _rifleModel;
        private Vector3 _rifleMuzzle;
        private MeshFilter _sidearm;
        private Mesh _pistol;
        private Mesh _knife;

        /// <summary>The barrel tip, where tracers start.</summary>
        public Transform Muzzle => _muzzle;
        internal Material PropMaterial { get; private set; }

        private bool IsConstructed => _combat != null;

        private void Awake()
        {
            if (_rifle == null || _muzzle == null || _flash == null)
            {
                throw new InvalidOperationException($"{nameof(WeaponHold)} on '{name}' needs its rifle, muzzle and flash.");
            }

            Animator animator = GetComponentInChildren<Animator>();
            if (animator == null)
            {
                throw new InvalidOperationException($"{nameof(WeaponHold)} on '{name}' needs an Animator below it.");
            }

            _rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            _leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            if (_rightHand == null || _leftHand == null)
            {
                throw new InvalidOperationException($"{nameof(WeaponHold)} on '{name}' needs a humanoid avatar with hands.");
            }

            _recoil = new RecoilKick(_recoverySeconds);
            _flash.SetActive(false);
        }

        private void CreateSidearms()
        {
            foreach (Transform child in _rifle)
            {
                if (child != _muzzle)
                {
                    _rifleModel = child;
                    break;
                }
            }

            _rifleMuzzle = _muzzle.localPosition;
            _pistol = SidearmMesh.Pistol();
            _knife = SidearmMesh.Knife();
            var model = new GameObject("Sidearm");
            model.transform.SetParent(_rifle, false);
            model.layer = _rifle.gameObject.layer;
            _sidearm = model.AddComponent<MeshFilter>();
            PropMaterial = _rifleModel.GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
            model.AddComponent<MeshRenderer>().sharedMaterial = PropMaterial;
            model.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_sidearm != null)
            {
                Destroy(_sidearm.gameObject);
            }

            if (_pistol != null)
            {
                Destroy(_pistol);
                Destroy(_knife);
            }
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
            _flash.SetActive(false);
        }

        public void Construct(UnitCombat combat, IAim aim, SoldierActions actions)
        {
            if (IsConstructed)
            {
                throw new InvalidOperationException($"{name} is already constructed.");
            }

            _aim = aim ?? throw new ArgumentNullException(nameof(aim));
            _combat = combat ?? throw new ArgumentNullException(nameof(combat));
            _actions = actions;
            if (_actions != null)
            {
                CreateSidearms();
            }
            Subscribe();
        }

        private void LateUpdate()
        {
            if (IsConstructed)
            {
                ShowEquipment();
            }

            _recoil.Tick(Time.deltaTime);
            UpdateFlash();
            if (!_rifle.gameObject.activeSelf)
            {
                return;
            }

            HoldInHands();
        }

        private void ShowEquipment()
        {
            SoldierActions action = _actions;
            bool visible = action == null ? _combat.IsArmed : action.ShowsGun || action.ShowsKnife;
            if (_rifle.gameObject.activeSelf != visible)
            {
                _rifle.gameObject.SetActive(visible);
            }

            if (action == null || !visible)
            {
                return;
            }

            bool sidearm = action.ShowsKnife || action.IsPistol;
            if (_sidearm.gameObject.activeSelf != sidearm)
            {
                _rifleModel.gameObject.SetActive(!sidearm);
                _sidearm.gameObject.SetActive(sidearm);
                _muzzle.localPosition = sidearm ? PistolMuzzle : _rifleMuzzle;
            }

            if (sidearm)
            {
                _sidearm.sharedMesh = action.ShowsKnife ? _knife : _pistol;
            }
        }

        private void HoldInHands()
        {
            Vector3 barrel = HeldDirection();
            Quaternion hold = Quaternion.LookRotation(barrel, transform.up) * Quaternion.Euler(_holdRotationDegrees);
            float kick = _recoil.Amount;
            Quaternion recoilPitch = Quaternion.Euler(-_recoilPitchDegrees * kick, 0f, 0f);
            _rifle.rotation = hold * recoilPitch;
            _rifle.position = _rightHand.position + (hold * _gripOffsetMetres) - (barrel * (_recoilMetres * kick));
        }

        private Vector3 HeldDirection()
        {
            SoldierActions action = _actions;
            if (action != null && action.ShowsKnife)
            {
                float swing = action.Current == HandAction.Slash ? (action.Progress * 2f - 1f) * KnifeSwingDegrees : 0f;
                float pitch = action.Current == HandAction.Slash ? 0f : KnifeRestPitch;
                return transform.rotation * Quaternion.Euler(pitch, -swing, 0f) * Vector3.forward;
            }

            if (action != null && _combat.Gear.IsReloading)
            {
                // The support hand leaves the gun to change magazines.
                float raise = Mathf.Sin(Mathf.PI * action.Progress);
                return Quaternion.AngleAxis(-ReloadTilt * raise, transform.right) * transform.forward;
            }

            return AimedDirection(action != null && action.IsPistol ? transform.forward : BarrelDirection());
        }

        private Vector3 BarrelDirection()
        {
            Vector3 span = _leftHand.position - _rightHand.position;
            return span.magnitude < MinHandSpanMetres ? transform.forward : span.normalized;
        }

        private Vector3 AimedDirection(Vector3 held)
        {
            if (_aim == null || _aim.Weight <= 0f)
            {
                return held;
            }

            Vector3 wanted = (_aim.Point - _rightHand.position).normalized;
            float maxRadians = _maxAimCorrectionDegrees * Mathf.Deg2Rad;
            Vector3 aimed = Vector3.RotateTowards(held, wanted, maxRadians, 0f);
            return Vector3.Slerp(held, aimed, _aim.Weight);
        }

        private void UpdateFlash()
        {
            if (_flashRemaining <= 0f)
            {
                return;
            }

            _flashRemaining -= Time.deltaTime;
            _flash.SetActive(_flashRemaining > 0f);
        }

        private void OnShot(ICombatTarget target)
        {
            _recoil.Kick();
            _flashRemaining = _flashSeconds;
            // A random roll keeps consecutive flashes from looking stamped.
            _flash.transform.Rotate(Vector3.forward, UnityEngine.Random.Range(0f, FullTurnDegrees), Space.Self);
            _flash.SetActive(true);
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
