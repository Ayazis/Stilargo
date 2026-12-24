using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Interiors.BreakIns;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.Units
{
    /// <summary>
    /// Makes the soldiers' climb over a window sill: hands on the sill, one knee up, crouched on it, one leg down and
    /// landing with bent knees. Written as poses in muscle values, at the moments of <see cref="WindowClimb"/>, because no
    /// free clip fits the sill. It starts and ends in the pose of the standing clip.
    /// </summary>
    public static class ClimbClipAsset
    {
        private const string ClipPath = "Assets/_Project/Units/SoldierClimb.anim";
        private const string HeightCurve = "RootT.y";
        private const string LeftThigh = "Left Upper Leg Front-Back";
        private const string LeftKnee = "Left Lower Leg Stretch";
        private const string RightThigh = "Right Upper Leg Front-Back";
        private const string RightKnee = "Right Lower Leg Stretch";
        private const string LeftArmUp = "Left Arm Down-Up";
        private const string LeftArmBack = "Left Arm Front-Back";
        private const string LeftElbow = "Left Forearm Stretch";
        private const string RightArmUp = "Right Arm Down-Up";
        private const string RightArmBack = "Right Arm Front-Back";
        private const string RightElbow = "Right Forearm Stretch";
        private const string Head = "Head Nod Down-Up";

        // Thighs: negative is forward. Knees and elbows: 1 is straight. Arms: negative is forward, and down.
        private static readonly Pose[] Poses =
        {
            new Pose(WindowClimb.AtWall, 0.9f, 22f).Legs(0.2f, 0.7f, 0.5f, 0.8f).Arms(-0.15f, -0.75f, 0.65f).Looking(0.25f),
            new Pose((WindowClimb.AtWall + WindowClimb.OnSill) / 2f, 0.84f, 38f).Legs(0.55f, 0.9f, -1.1f, -0.65f).Arms(-0.45f, -0.45f, 0.9f).Looking(0.5f),
            new Pose(WindowClimb.OnSill, 0.52f, 44f).Legs(-1.1f, -0.6f, -1.15f, -0.7f).Arms(-0.4f, -0.45f, 0.75f).Looking(0.7f),
            new Pose(WindowClimb.OffSill, 0.55f, 38f).Legs(-1.0f, -0.35f, -1.1f, -0.65f).Arms(-0.4f, -0.3f, 0.75f).Looking(0.6f),
            new Pose((WindowClimb.OffSill + WindowClimb.Landed) / 2f, 0.78f, 18f).Legs(-0.15f, 0.7f, -0.9f, -0.5f).Arms(-0.3f, 0.35f, 0.7f).Looking(0.3f),
            new Pose(WindowClimb.Landed, 0.74f, 24f).Legs(-0.45f, 0f, -0.35f, 0.05f).Arms(-0.35f, -0.1f, 0.5f).Looking(0.2f),
        };

        /// <param name="avatarPrefab">A soldier, to read the standing pose from.</param>
        public static AnimationClip Build(GameObject avatarPrefab, AnimationClip standing)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
            if (clip == null)
            {
                clip = new AnimationClip { name = "SoldierClimb" };
                AssetDatabase.CreateAsset(clip, ClipPath);
            }

            clip.ClearCurves();
            Write(clip, StandingPose(avatarPrefab, standing));

            // The unit is moved by the climb itself, so nothing of the body's own movement may be taken as root motion.
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = false;
            settings.loopBlendOrientation = true;
            settings.loopBlendPositionY = true;
            settings.loopBlendPositionXZ = true;
            settings.keepOriginalOrientation = true;
            settings.keepOriginalPositionY = true;
            settings.keepOriginalPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            AssetDatabase.SaveAssets();
            return clip;
        }

        private static void Write(AnimationClip clip, HumanPose standing)
        {
            float stands = standing.bodyPosition.y;
            SetCurve(clip, HeightCurve, stands, pose => pose.Height);
            SetCurve(clip, "RootT.x", standing.bodyPosition.x, _ => 0f);
            SetCurve(clip, "RootT.z", standing.bodyPosition.z, _ => 0f);
            Quaternion rest = standing.bodyRotation;
            SetCurve(clip, "RootQ.x", rest.x, pose => pose.Rotation.x);
            SetCurve(clip, "RootQ.y", rest.y, pose => pose.Rotation.y);
            SetCurve(clip, "RootQ.z", rest.z, pose => pose.Rotation.z);
            SetCurve(clip, "RootQ.w", rest.w, pose => pose.Rotation.w);
            for (int muscle = 0; muscle < HumanTrait.MuscleCount; muscle++)
            {
                // Finger muscles go by other names in clips; the hands keep their default.
                string name = HumanTrait.MuscleName[muscle];
                if (!IsFinger(muscle))
                {
                    float still = standing.muscles[muscle];
                    SetCurve(clip, name, still, pose => pose.ValueOf(name, still));
                }
            }
        }

        private static bool IsFinger(int muscle)
        {
            int bone = HumanTrait.BoneFromMuscle(muscle);
            return bone >= (int)HumanBodyBones.LeftThumbProximal && bone <= (int)HumanBodyBones.RightLittleDistal;
        }

        private static void SetCurve(AnimationClip clip, string property, float standing, Func<Pose, float> valueIn)
        {
            IEnumerable<Keyframe> keys = Poses.Select(pose => new Keyframe(pose.Moment, valueIn(pose)))
                .Prepend(new Keyframe(0f, standing))
                .Append(new Keyframe(1f, standing));
            var curve = new AnimationCurve(keys.ToArray());
            for (int key = 0; key < curve.length; key++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, key, AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(curve, key, AnimationUtility.TangentMode.ClampedAuto);
            }

            clip.SetCurve(string.Empty, typeof(Animator), property, curve);
        }

        private static HumanPose StandingPose(GameObject avatarPrefab, AnimationClip standing)
        {
            GameObject avatar = UnityEngine.Object.Instantiate(avatarPrefab);
            AnimationMode.StartAnimationMode();
            try
            {
                Animator animator = avatar.GetComponentInChildren<Animator>();
                AnimationMode.BeginSampling();
                AnimationMode.SampleAnimationClip(animator.gameObject, standing, 0f);
                AnimationMode.EndSampling();
                using var handler = new HumanPoseHandler(animator.avatar, animator.transform);
                var pose = new HumanPose();
                handler.GetHumanPose(ref pose);
                return pose;
            }
            finally
            {
                AnimationMode.StopAnimationMode();
                UnityEngine.Object.DestroyImmediate(avatar);
            }
        }

        /// <summary>One moment of the climb; muscles it doesn't name stay as when standing.</summary>
        private sealed class Pose
        {
            private readonly Dictionary<string, float> _muscles = new Dictionary<string, float>();

            /// <param name="height">Of the body's middle above the feet, 1 being about its height when standing up straight.</param>
            public Pose(float moment, float height, float leanDegrees)
            {
                Moment = moment;
                Height = height;
                Rotation = Quaternion.Euler(leanDegrees, 0f, 0f);
            }

            public float Moment { get; }

            public float Height { get; }

            public Quaternion Rotation { get; }

            public Pose Legs(float leftThigh, float leftKnee, float rightThigh, float rightKnee)
            {
                _muscles[LeftThigh] = leftThigh;
                _muscles[LeftKnee] = leftKnee;
                _muscles[RightThigh] = rightThigh;
                _muscles[RightKnee] = rightKnee;
                return this;
            }

            public Pose Arms(float up, float back, float elbow)
            {
                _muscles[LeftArmUp] = _muscles[RightArmUp] = up;
                _muscles[LeftArmBack] = _muscles[RightArmBack] = back;
                _muscles[LeftElbow] = _muscles[RightElbow] = elbow;
                return this;
            }

            public Pose Looking(float up)
            {
                _muscles[Head] = up;
                return this;
            }

            public float ValueOf(string muscle, float standing)
            {
                return _muscles.TryGetValue(muscle, out float value) ? value : standing;
            }
        }
    }
}
