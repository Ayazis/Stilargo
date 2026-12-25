using System;
using Stilargo.Core.Animation;
using UnityEngine;

namespace Stilargo.Gameplay.Animation
{
    /// <summary>Shows a roll of bandage in the soldier's right hand while they treat a wound, when the weapon is put away.</summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class BandageHold : MonoBehaviour
    {
        // After the clips and the turn of the upper body, like the weapon.
        private const int ExecutionOrder = 100;

        // The hand bone sits at the wrist; the roll lies in the palm, a little in front of it.
        private const float PalmMetres = 0.07f;

        private SoldierActions _actions;
        private Transform _hand;
        private GameObject _roll;

        public void Construct(SoldierActions actions)
        {
            if (_actions != null)
            {
                throw new InvalidOperationException($"{name} already holds bandages.");
            }

            _actions = actions ?? throw new ArgumentNullException(nameof(actions));
            Animator animator = GetComponentInChildren<Animator>();
            _hand = animator != null ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (_hand == null)
            {
                throw new InvalidOperationException($"{nameof(BandageHold)} on '{name}' needs a humanoid avatar with hands.");
            }

            _roll = HeldItems.Create(HeldItems.Bandage, animator.transform);
        }

        private void LateUpdate()
        {
            if (_actions == null)
            {
                return;
            }

            if (_roll.activeSelf != _actions.ShowsBandage)
            {
                _roll.SetActive(_actions.ShowsBandage);
            }

            if (_roll.activeSelf)
            {
                _roll.transform.SetPositionAndRotation(_hand.position + (transform.forward * PalmMetres), transform.rotation);
            }
        }
    }
}
