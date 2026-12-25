using Stilargo.Core.Animation;
using Stilargo.Core.Combat;
using Stilargo.Gameplay.Units;
using Stilargo.Gameplay.Water;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Animation
{
    /// <summary>Face the interaction while stationary and add an overhand arc to the reach clip.</summary>
    [DefaultExecutionOrder(50)]
    public sealed class StrikeView : MonoBehaviour
    {
        private const float TurnRate = 840f;
        private const float WindupEnd = 0.39f;
        private const float Release = ContactTiming.ThrowRelease;
        private const float SideOffset = 0.24f;
        private const float TorsoTurn = 22f;
        private UnitAnimationView _view;
        private Animator _animator;
        private NavMeshAgent _agent;
        private SkinnedMeshRenderer _skin;
        private Transform _spine;
        private Transform _arm;
        private Transform _elbow;
        private Transform _hand;
        private WeaponHold _weapon;
        private OpenWater _water;

        public bool CanThrow => isActiveAndEnabled && _agent.enabled && _view.enabled
            && _animator != null && _animator.isActiveAndEnabled && Gesture != null;
        internal SoldierActions Gesture => _view.Actions;
        internal Vector3 Palm => _hand.position + transform.forward * 0.06f;

        private void Awake()
        {
            _view = GetComponent<UnitAnimationView>();
            _weapon = GetComponentInChildren<WeaponHold>(true);
            _agent = GetComponent<NavMeshAgent>();
            _animator = GetComponentInChildren<Animator>();
            _skin = _animator.GetComponentInChildren<SkinnedMeshRenderer>();
            _spine = _animator.GetBoneTransform(HumanBodyBones.Spine);
            _arm = _animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            _elbow = _animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            _hand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
        }

        public void HoldLure(LureFlight flight)
        {
            ThrownLure.Hold(this, flight, _weapon.PropMaterial).UseWater(_water);
        }

        /// <summary>What a thrown lure may fall into.</summary>
        public void UseWater(OpenWater water)
        {
            _water = water != null ? water : throw new System.ArgumentNullException(nameof(water));
        }

        private void LateUpdate()
        {
            SoldierActions action = _view.Actions;
            if (action == null || action.Current == HandAction.None || action.Current == HandAction.Bandage
                || _animator == null || !_animator.isActiveAndEnabled || !_agent.enabled)
            {
                return;
            }

            Vector3 offset = Vector3.ProjectOnPlane(action.Target.ToUnity() - transform.position, Vector3.up);
            if (!_agent.hasPath && offset.sqrMagnitude > Mathf.Epsilon)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(offset), TurnRate * Time.deltaTime);
            }

            if (action.Current == HandAction.Throw && _skin != null && _skin.isVisible)
            {
                Throw(action.Progress);
            }
        }

        private void Throw(float phase)
        {
            float swing = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(WindupEnd, Release, phase));
            float weight = Mathf.SmoothStep(0f, 1f, phase < Release ? phase / WindupEnd : (1f - phase) / (1f - Release));
            _spine.Rotate(Vector3.up, Mathf.Lerp(TorsoTurn, -TorsoTurn, swing) * weight, Space.World);
            Vector3 back = -transform.forward + transform.right;
            Vector3 outwards = transform.forward + transform.right * SideOffset;
            Reach((_arm, _elbow), Vector3.Slerp(back, outwards, swing), weight);
            Reach((_elbow, _hand), Vector3.Slerp(Vector3.up, transform.forward, swing), weight);
        }

        private static void Reach((Transform Joint, Transform End) bone, Vector3 direction, float weight)
        {
            Quaternion turn = Quaternion.FromToRotation(bone.End.position - bone.Joint.position, direction);
            bone.Joint.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight) * bone.Joint.rotation;
        }
    }
}
