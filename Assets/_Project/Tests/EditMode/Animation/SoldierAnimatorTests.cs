using System.Linq;
using NUnit.Framework;
using Stilargo.Core.Animation;
using Stilargo.Editor.Units;
using Stilargo.Gameplay.Animation;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Animation
{
    public sealed class SoldierAnimatorTests
    {
        private const int UpperBody = 1;
        private const float MinimumHandTravel = 0.025f;
        private const float MinimumStabTravel = 0.3f;
        private const string LocomotionPath = "Assets/_Project/Art/Animations/Quaternius/UAL1_Standard_RM.fbx";
        private const float ClipSpeedTolerance = 0.03f;

        [TestCase(UnitAvatars.PlayerAvatarA)]
        [TestCase(UnitAvatars.PlayerAvatarB)]
        [TestCase(UnitAvatars.PlayerAvatarC)]
        public void GesturesMoveHandsWithoutMovingFeet(string avatarName)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Units/{avatarName}.prefab");
            GameObject instance = Object.Instantiate(prefab);
            try
            {
                Animator animator = instance.GetComponentInChildren<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Rebind();
                animator.Play(SoldierActions.CrouchWalk, 0, 0.3f);
                animator.Update(0f);
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName(SoldierActions.CrouchWalk));
                animator.SetLayerWeight(UpperBody, 1f);
                foreach (string state in new[]
                {
                    SoldierActions.RifleReload, SoldierActions.PistolReload, SoldierActions.Punch,
                    SoldierActions.Slash, SoldierActions.Reach, SoldierActions.PickUp,
                    SoldierActions.Force, SoldierActions.Treat, SoldierActions.Hit
                })
                {
                    AssertGesture(animator, state);
                }
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [TestCase(UnitAvatars.PlayerAvatarA)]
        [TestCase(UnitAvatars.PlayerAvatarB)]
        [TestCase(UnitAvatars.PlayerAvatarC)]
        public void TakedownMovesTheStabbingHand(string avatarName)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Units/{avatarName}.prefab");
            GameObject instance = Object.Instantiate(prefab);
            try
            {
                Animator animator = instance.GetComponentInChildren<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Rebind();
                Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                Vector3 start = Vector3.zero;
                float travel = 0f;
                for (int step = 0; step <= 8; step++)
                {
                    animator.SetFloat(SoldierActions.ProgressParameter, step / 8f);
                    animator.Play(SoldierActions.Takedown, 0, 0f);
                    animator.Update(0f);
                    start = step == 0 ? hand.position : start;
                    travel = Mathf.Max(travel, Vector3.Distance(start, hand.position));
                }

                Assert.Greater(travel, MinimumStabTravel);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [TestCase(UnitAvatars.PlayerAvatarA)]
        [TestCase(UnitAvatars.PlayerAvatarB)]
        [TestCase(UnitAvatars.PlayerAvatarC)]
        public void CrouchedWalkCoversTheGroundAsFastAsTheViewAssumes(string avatarName)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Units/{avatarName}.prefab");
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(LocomotionPath).OfType<AnimationClip>()
                .First(asset => asset.name == SoldierActions.CrouchWalk);

            float measured = RunClipSpeed.MeasureMetresPerSecond(prefab, clip);

            Assert.AreEqual(UnitAnimationView.CrouchClipMetresPerSecond, measured, ClipSpeedTolerance);
        }

        [TestCase(UnitAnimatorAsset.LimpWalkFile)]
        [TestCase(UnitAnimatorAsset.LimpRunFile)]
        public void TheLimpCoversTheGroundAsFastAsTheViewAssumes(string file)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Units/{UnitAvatars.PlayerAvatarA}.prefab");
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath($"Assets/_Project/Art/Animations/Mixamo/{file}.fbx").OfType<AnimationClip>()
                .First(asset => !asset.name.StartsWith("__preview__"));
            Gait assumed = file == UnitAnimatorAsset.LimpWalkFile ? UnitAnimationView.LimpWalk : UnitAnimationView.LimpRun;

            Assert.AreEqual(assumed.MetresPerSecond, RunClipSpeed.MeasureMetresPerSecond(prefab, clip), ClipSpeedTolerance);
            Assert.AreEqual(assumed.CycleSeconds, clip.length, ClipSpeedTolerance);
        }

        [TestCase(UnitAvatars.PlayerAvatarA)]
        [TestCase(UnitAvatars.PlayerAvatarB)]
        [TestCase(UnitAvatars.PlayerAvatarC)]
        public void ClimbingCrouchesOnTheSillAndEndsStanding(string avatarName)
        {
            GameObject instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Units/{avatarName}.prefab"));
            try
            {
                Animator animator = instance.GetComponentInChildren<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Rebind();
                float standing = HipsAt(animator, 0f);
                Assert.Less(HipsAt(animator, 0.5f), standing * 0.75f);
                Assert.AreEqual(standing, HipsAt(animator, 1f), 0.03f);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static float HipsAt(Animator animator, float progress)
        {
            animator.SetFloat(UnitPoseState.ClimbProgressParameter, progress);
            animator.Play(UnitPoseState.Climb, 0, 0f);
            animator.Update(0f);
            return animator.GetBoneTransform(HumanBodyBones.Hips).position.y - animator.transform.position.y;
        }

        private static void AssertGesture(Animator animator, string state)
        {
            animator.SetFloat(SoldierActions.ProgressParameter, 0f);
            animator.Play(state, UpperBody, 0f);
            animator.Update(0f);
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(UpperBody).IsName(state), state);
            Transform foot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            Transform left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            Transform right = animator.GetBoneTransform(HumanBodyBones.RightHand);
            Vector3 start = foot.position;
            Vector3 leftStart = left.position;
            Vector3 rightStart = right.position;
            float travel = 0f;
            for (int step = 1; step <= 8; step++)
            {
                animator.SetFloat(SoldierActions.ProgressParameter, step / 8f);
                animator.Update(0f);
                travel = Mathf.Max(travel, Vector3.Distance(leftStart, left.position), Vector3.Distance(rightStart, right.position));
                Assert.Less(Vector3.Distance(start, foot.position), 0.01f, state);
            }

            Assert.Greater(travel, MinimumHandTravel, state);
        }
    }
}
