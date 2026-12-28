using UnityEngine;

namespace Stilargo.Gameplay.Animation
{
    /// <summary>Bends an arm or a leg so that its hand or foot gets to a point, as far as it is long.</summary>
    internal readonly struct LimbReach
    {
        // Fully stretched a limb has no elbow or knee left to bend.
        private const float LongestShare = 0.995f;

        private readonly Transform _upper;
        private readonly Transform _lower;
        private readonly Transform _end;

        public LimbReach(Animator animator, (HumanBodyBones Upper, HumanBodyBones Lower, HumanBodyBones End) limb)
        {
            _upper = animator.GetBoneTransform(limb.Upper);
            _lower = animator.GetBoneTransform(limb.Lower);
            _end = animator.GetBoneTransform(limb.End);
        }

        /// <param name="bendTowards">The direction the knee or elbow points in.</param>
        /// <param name="weight">0 leaves the limb as it is, 1 brings it all the way.</param>
        public void Reach(Vector3 point, Vector3 bendTowards, float weight)
        {
            Quaternion endRotation = _end.rotation;
            Vector3 root = _upper.position;
            Vector3 target = Vector3.Lerp(_end.position, point, weight);
            float upper = Vector3.Distance(root, _lower.position);
            float lower = Vector3.Distance(_lower.position, _end.position);
            Vector3 way = (target - root).normalized;
            float reach = Mathf.Clamp(Vector3.Distance(root, target), Mathf.Abs(upper - lower) + Mathf.Epsilon, (upper + lower) * LongestShare);
            float cosine = Mathf.Clamp(((upper * upper) + (reach * reach) - (lower * lower)) / (2f * upper * reach), -1f, 1f);
            Vector3 bend = Vector3.Slerp(BendNow(way), Vector3.ProjectOnPlane(bendTowards, way).normalized, weight);
            Vector3 joint = root + (way * (cosine * upper)) + (bend * (Mathf.Sqrt(1f - (cosine * cosine)) * upper));

            _upper.rotation = Quaternion.FromToRotation(_lower.position - root, joint - root) * _upper.rotation;
            _lower.rotation = Quaternion.FromToRotation(_end.position - _lower.position, root + (way * reach) - _lower.position) * _lower.rotation;
            _end.rotation = endRotation;
        }

        private Vector3 BendNow(Vector3 way)
        {
            return Vector3.ProjectOnPlane(_lower.position - _upper.position, way).normalized;
        }
    }
}
