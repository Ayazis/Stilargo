using System;
using UnityEngine;

namespace Stilargo.Gameplay.Animation
{
    /// <summary>
    /// Fits the sitting clip to a real seat: hips on it, feet on the floor, and the hands on what they hold. Whoever seats
    /// the unit gives the pose every frame; without one the clip plays as it is.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class SeatedBody : MonoBehaviour
    {
        // After the seat has moved, before the weapon is put in the hands.
        private const int ExecutionOrder = 60;
        private const float Half = 0.5f;

        private Transform _hips;
        private Transform _spine;
        private Transform _chest;
        private LimbReach _leftLeg;
        private LimbReach _rightLeg;
        private LimbReach _leftArm;
        private LimbReach _rightArm;
        private SeatedPose? _pose;

        private void Awake()
        {
            Animator animator = GetComponentInChildren<Animator>();
            if (animator == null || !animator.isHuman)
            {
                throw new InvalidOperationException($"{nameof(SeatedBody)} on '{name}' needs a humanoid avatar below it.");
            }

            _hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            _spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            Transform chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            _chest = chest != null ? chest : _spine;
            _leftLeg = new LimbReach(animator, (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot));
            _rightLeg = new LimbReach(animator, (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot));
            _leftArm = new LimbReach(animator, (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand));
            _rightArm = new LimbReach(animator, (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand));
        }

        /// <summary>Holds for this frame.</summary>
        public void Sit(SeatedPose pose)
        {
            _pose = pose;
        }

        private void LateUpdate()
        {
            if (!_pose.HasValue)
            {
                return;
            }

            SeatedPose pose = _pose.Value;
            _pose = null;
            Vector3 right = Vector3.Cross(Vector3.up, pose.Forward);
            _hips.position = Vector3.Lerp(_hips.position, pose.Hips, pose.Sitting);
            Quaternion lean = Quaternion.AngleAxis(pose.LeanDegrees * Half * pose.Sitting, right);
            _spine.rotation = lean * _spine.rotation;
            _chest.rotation = lean * _chest.rotation;

            Vector3 kneesUp = Vector3.up + (pose.Forward * Half);
            _leftLeg.Reach(pose.LeftFoot, kneesUp, pose.Sitting);
            _rightLeg.Reach(pose.RightFoot, kneesUp, pose.Sitting);
            if (pose.Holding > 0f)
            {
                _leftArm.Reach(pose.LeftHand, Vector3.down - right, pose.Holding);
                _rightArm.Reach(pose.RightHand, Vector3.down + right, pose.Holding);
            }
        }
    }
}
