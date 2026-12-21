using NUnit.Framework;
using Stilargo.Core.Animation;
using Stilargo.Core.Combat;
using Stilargo.Editor.Units;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Animation
{
    public sealed class AttackContactTests
    {
        private const int Samples = 40;

        [TestCase(UnitAvatars.PlayerAvatarA, SoldierActions.Punch, ContactTiming.PunchPhase)]
        [TestCase(UnitAvatars.PlayerAvatarA, SoldierActions.Slash, ContactTiming.SlashPhase)]
        [TestCase(UnitAvatars.PlayerAvatarA, SoldierActions.Takedown, ContactTiming.TakedownPhase)]
        [TestCase(UnitAvatars.PlayerAvatarB, SoldierActions.Punch, ContactTiming.PunchPhase)]
        [TestCase(UnitAvatars.PlayerAvatarB, SoldierActions.Slash, ContactTiming.SlashPhase)]
        [TestCase(UnitAvatars.PlayerAvatarB, SoldierActions.Takedown, ContactTiming.TakedownPhase)]
        [TestCase(UnitAvatars.PlayerAvatarC, SoldierActions.Punch, ContactTiming.PunchPhase)]
        [TestCase(UnitAvatars.PlayerAvatarC, SoldierActions.Slash, ContactTiming.SlashPhase)]
        [TestCase(UnitAvatars.PlayerAvatarC, SoldierActions.Takedown, ContactTiming.TakedownPhase)]
        [TestCase(UnitAvatars.MutantAvatar, "Attack", ContactTiming.MutantPhase)]
        public void ContactMatchesMaximumForwardReach(string avatar, string state, float phase)
        {
            int layer = avatar == UnitAvatars.MutantAvatar || state == SoldierActions.Takedown ? 0 : 1;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Units/{avatar}.prefab");
            GameObject instance = Object.Instantiate(prefab);
            try
            {
                Animator animator = instance.GetComponentInChildren<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Rebind();
                if (layer > 0)
                {
                    animator.Play(UnitPoseState.UnarmedIdle, 0, 0f);
                    animator.SetLayerWeight(layer, 1f);
                }

                float maximum = 0f;
                float contact = 0f;
                for (int step = 0; step < Samples; step++)
                {
                    float progress = (float)step / Samples;
                    if (avatar != UnitAvatars.MutantAvatar)
                    {
                        animator.SetFloat(SoldierActions.ProgressParameter, progress);
                    }

                    animator.Play(state, layer, progress);
                    animator.Update(0f);
                    float right = animator.GetBoneTransform(HumanBodyBones.RightHand).position.z;
                    maximum = Mathf.Max(maximum, right);
                    if (step == Mathf.RoundToInt(phase * Samples))
                    {
                        contact = right;
                    }
                }

                Assert.That(contact, Is.GreaterThan(0.2f));
                Assert.That(contact, Is.EqualTo(maximum).Within(0.05f));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}
