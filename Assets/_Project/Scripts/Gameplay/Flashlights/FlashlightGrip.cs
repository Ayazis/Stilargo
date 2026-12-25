using System;
using Stilargo.Core.Combat;
using Stilargo.Gameplay.Animation;
using Stilargo.Gameplay.Combat;
using UnityEngine;

namespace Stilargo.Gameplay.Flashlights
{
    /// <summary>
    /// Holds a soldier's flashlight: in the left hand with the forearm raised while both hands are free of guns and
    /// work, or under the barrel of a rifle. The pose goes over the one the Animator wrote this frame.
    /// </summary>
    internal sealed class FlashlightGrip
    {
        // The hand bone sits at the wrist; the palm is a little further along the forearm.
        private const float PalmMetres = 0.07f;
        private const float ForearmDrop = 0.25f;
        private const float RaisesPerSecond = 6f;
        private static readonly Vector3 UnderBarrelMetres = new Vector3(0f, -0.055f, -0.25f);

        private readonly CombatUnit _unit;
        private readonly UnitAnimationView _view;
        private readonly Transform _elbow;
        private readonly Transform _hand;
        private readonly Transform _muzzle;
        private float _raised;

        public FlashlightGrip(CombatUnit unit)
        {
            _unit = unit != null ? unit : throw new ArgumentNullException(nameof(unit));
            _view = unit.GetComponent<UnitAnimationView>();
            Animator animator = unit.GetComponentInChildren<Animator>();
            _elbow = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            _hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            _muzzle = unit.GetComponentInChildren<WeaponHold>(true).Muzzle;
        }

        private bool IsRifleHeld => _unit.Combat.Gear.Equipped == Equipment.Rifle && (_view.Actions == null || _view.Actions.ShowsGun);

        // Lying down, a raised forearm would point into the ground.
        private bool AreHandsFree => _unit.Combat.Gear.Equipped == Equipment.Melee && !_view.IsLying
            && (_view.Actions == null || !_view.Actions.IsBusy);

        /// <param name="aim">Where the beam points; a flashlight in the hand points there too.</param>
        public void Hold(FlashlightModel flashlight, Quaternion aim)
        {
            RaiseForearm();
            if (IsRifleHeld)
            {
                flashlight.Place(_muzzle.position + (_muzzle.rotation * UnderBarrelMetres), _muzzle.rotation);
                return;
            }

            Vector3 forearm = (_hand.position - _elbow.position).normalized;
            flashlight.Place(_hand.position + (forearm * PalmMetres), aim);
        }

        private void RaiseForearm()
        {
            _raised = Mathf.MoveTowards(_raised, AreHandsFree ? 1f : 0f, RaisesPerSecond * Time.deltaTime);
            if (_raised <= 0f)
            {
                return;
            }

            Vector3 raised = _unit.transform.forward + (Vector3.down * ForearmDrop);
            Quaternion turn = Quaternion.FromToRotation(_hand.position - _elbow.position, raised);
            _elbow.rotation = Quaternion.Slerp(Quaternion.identity, turn, _raised) * _elbow.rotation;
        }
    }
}
