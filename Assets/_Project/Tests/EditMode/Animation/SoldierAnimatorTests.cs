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
        private const float LyingHeadMetres = 0.75f;
        private const float LyingHipsMetres = 0.45f;
        private const float GroundToleranceMetres = 0.15f;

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

        [TestCase(UnitAvatars.PlayerAvatarA)]
        [TestCase(UnitAvatars.PlayerAvatarB)]
        [TestCase(UnitAvatars.PlayerAvatarC)]
        public void ProneStatesLieOnTheGround(string avatarName)
        {
            GameObject instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Units/{avatarName}.prefab"));
            try
            {
                Animator animator = instance.GetComponentInChildren<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Rebind();
                foreach (string state in new[]
                {
                    ProneSequence.Idle, ProneSequence.Crawl, ProneSequence.UnarmedIdle, ProneSequence.UnarmedCrawl
                })
                {
                    AssertLies(animator, state);
                }
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [TestCase(ProneSequence.GetDown, 0f, 1f)]
        [TestCase(ProneSequence.GetUp, 1f, 0f)]
        public void GettingDownAndUpGoesBetweenTheKneeAndTheGround(string state, float kneeling, float lying)
        {
            GameObject instance = Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Units/{UnitAvatars.PlayerAvatarA}.prefab"));
            try
            {
                Animator animator = instance.GetComponentInChildren<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Rebind();

                Assert.Greater(HeightInPose(animator, state, (HumanBodyBones.Head, kneeling)), LyingHeadMetres);
                Assert.Less(HeightInPose(animator, state, (HumanBodyBones.Hips, lying)), LyingHipsMetres);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [TestCase(UnitAnimatorAsset.CrawlFile, UnitAnimationView.CrawlClipMetresPerSecond)]
        [TestCase(UnitAnimatorAsset.UnarmedCrawlFile, UnitAnimationView.UnarmedCrawlClipMetresPerSecond)]
        public void TheCrawlCoversTheGroundAsFastAsTheViewAssumes(string file, float assumed)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Units/{UnitAvatars.PlayerAvatarA}.prefab");
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath($"Assets/_Project/Art/Animations/Mixamo/{file}.fbx").OfType<AnimationClip>()
                .First(asset => !asset.name.StartsWith("__preview__"));

            Assert.AreEqual(assumed, RunClipSpeed.MeasureMetresPerSecond(prefab, clip), ClipSpeedTolerance);
        }

        private static void AssertLies(Animator animator, string state)
        {
            for (int step = 0; step <= 4; step++)
            {
                animator.Play(state, 0, step / 4f);
                animator.Update(0f);
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName(state), state);
                Assert.Less(Height(animator, HumanBodyBones.Hips), LyingHipsMetres, state);
                Assert.Less(Height(animator, HumanBodyBones.Head), LyingHeadMetres, state);
                Assert.Greater(Height(animator, HumanBodyBones.Hips), -GroundToleranceMetres, state);
                Assert.Greater(Height(animator, HumanBodyBones.Head), -GroundToleranceMetres, state);
            }
        }

        private static float HeightInPose(Animator animator, string state, (HumanBodyBones Bone, float Progress) sample)
        {
            animator.SetFloat(ProneSequence.ProgressParameter, sample.Progress);
            animator.Play(state, 0, 0f);
            animator.Update(0f);
            return Height(animator, sample.Bone);
        }

        private static float Height(Animator animator, HumanBodyBones bone)
        {
            return animator.GetBoneTransform(bone).position.y - animator.transform.position.y;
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
