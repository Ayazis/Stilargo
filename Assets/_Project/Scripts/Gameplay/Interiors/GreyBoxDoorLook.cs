using System;
using Stilargo.Core.Interiors.Doors;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>The placeholder door: one box leaf on a hinge and one bundle of planks for any barricade.</summary>
    public sealed class GreyBoxDoorLook : IDoorLook
    {
        private readonly Transform _hinge;
        private readonly GameObject _barricade;
        private readonly Quaternion _openRotation;

        public GreyBoxDoorLook(Transform hinge, GameObject barricade, float openYawDegrees)
        {
            _hinge = hinge != null ? hinge : throw new ArgumentNullException(nameof(hinge));
            _barricade = barricade != null ? barricade : throw new ArgumentNullException(nameof(barricade));
            _openRotation = Quaternion.Euler(0f, openYawDegrees, 0f);
        }

        public int BoardCount => 1;

        public void SetOpen(float progress)
        {
            _hinge.localRotation = Quaternion.Slerp(Quaternion.identity, _openRotation, progress);
        }

        public void Show(DoorCondition condition)
        {
            _hinge.gameObject.SetActive(condition != DoorCondition.Broken);
        }

        public void ShowBoards(int count)
        {
            _barricade.SetActive(count > 0);
        }
    }
}
