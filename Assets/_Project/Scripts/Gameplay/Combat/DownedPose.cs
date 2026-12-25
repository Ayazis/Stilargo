using System;
using Stilargo.Gameplay.Animation;
using UnityEngine;

namespace Stilargo.Gameplay.Combat
{
    /// <summary>Lays a downed unit's avatar on the ground and stands it up again when it is rescued.</summary>
    public sealed class DownedPose : MonoBehaviour
    {
        private const float FallSeconds = 0.55f;
        private const float FallDegrees = 88f;

        private UnitAnimationView _view;
        private Animator _animator;
        private Transform _body;
        private Quaternion _standing;
        private Quaternion _lying;
        private float _fallAge = float.PositiveInfinity;

        /// <summary>Adds the pose to <paramref name="unit"/>; it follows the unit's Downed and Rescued events.</summary>
        public static void Attach(CombatUnit unit, UnitAnimationView view)
        {
            if (unit == null)
            {
                throw new ArgumentNullException(nameof(unit));
            }

            if (view == null)
            {
                throw new ArgumentNullException(nameof(view));
            }

            DownedPose pose = unit.gameObject.AddComponent<DownedPose>();
            pose._view = view;
            pose._body = view.Body;
            pose._animator = view.Body.GetComponentInChildren<Animator>();
            unit.Downed += pose.LieDown;
            unit.Rescued += pose.StandUp;
        }

        private void LieDown()
        {
            _view.enabled = false;
            if (_animator != null)
            {
                // Freezes the last pose, so the body falls as it stood.
                _animator.enabled = false;
            }

            _standing = _body.localRotation;

            // Falls backwards, away from where it was facing, pivoting on its feet. Someone already flat stays as is.
            _lying = _view.IsLying ? _standing : Quaternion.AngleAxis(-FallDegrees, Vector3.right) * _standing;
            _fallAge = 0f;
        }

        private void StandUp()
        {
            _fallAge = float.PositiveInfinity;
            _body.localRotation = _standing;
            if (_animator != null)
            {
                _animator.enabled = true;
            }

            _view.enabled = true;
        }

        private void Update()
        {
            if (_fallAge > FallSeconds)
            {
                return;
            }

            _fallAge += Time.deltaTime;
            float fall = Mathf.Clamp01(_fallAge / FallSeconds);
            _body.localRotation = Quaternion.Slerp(_standing, _lying, fall * fall);
        }
    }
}
