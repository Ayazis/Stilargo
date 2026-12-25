using System;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.Units
{
    /// <summary>
    /// Measures how fast the run clip carries a soldier over the ground: how far its hips travel in one cycle.
    /// Units match their run playback to it, so their feet do not slide.
    /// </summary>
    public static class RunClipSpeed
    {
        // Low enough for a crawl; a clip that stays in place still reads as nothing.
        private const float PlausibleMinimumMetresPerSecond = 0.15f;
        private const float PlausibleMaximumMetresPerSecond = 8f;

        public static float MeasureMetresPerSecond(GameObject avatarPrefab, AnimationClip clip)
        {
            if (avatarPrefab == null)
            {
                throw new ArgumentNullException(nameof(avatarPrefab));
            }

            if (clip == null)
            {
                throw new ArgumentNullException(nameof(clip));
            }

            GameObject avatar = UnityEngine.Object.Instantiate(avatarPrefab);
            bool wasAnimating = AnimationMode.InAnimationMode();
            if (!wasAnimating)
            {
                AnimationMode.StartAnimationMode();
            }

            try
            {
                Animator animator = avatar.GetComponentInChildren<Animator>();
                if (animator == null || !animator.isHuman)
                {
                    throw new InvalidOperationException($"{avatarPrefab.name} has no humanoid Animator to measure the run on.");
                }

                float speed = HipsSpeed(animator, clip);
                if (!(speed >= PlausibleMinimumMetresPerSecond && speed <= PlausibleMaximumMetresPerSecond))
                {
                    throw new InvalidOperationException($"Measured an implausible run speed of {speed:0.00} m/s from {clip.name} on {avatarPrefab.name}.");
                }

                return speed;
            }
            finally
            {
                if (!wasAnimating)
                {
                    AnimationMode.StopAnimationMode();
                }

                UnityEngine.Object.DestroyImmediate(avatar);
            }
        }

        // Judging by the planted foot instead counts the flight phase of a run as ground contact and reads far too slow.
        private static float HipsSpeed(Animator animator, AnimationClip clip)
        {
            Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            Vector3 start = SampledPosition(animator, clip, hips, 0f);
            Vector3 travelled = SampledPosition(animator, clip, hips, clip.length) - start;
            travelled.y = 0f;
            return travelled.magnitude / clip.length;
        }

        private static Vector3 SampledPosition(Animator animator, AnimationClip clip, Transform bone, float seconds)
        {
            AnimationMode.BeginSampling();
            AnimationMode.SampleAnimationClip(animator.gameObject, clip, seconds);
            AnimationMode.EndSampling();
            return bone.position;
        }
    }
}
