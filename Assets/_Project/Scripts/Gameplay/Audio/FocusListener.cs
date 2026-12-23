using System;
using Stilargo.Gameplay.CameraControl;
using UnityEngine;

namespace Stilargo.Gameplay.Audio
{
    /// <summary>
    /// The game's ears: stays on the point the camera looks at, on the storey in view, facing the way the view faces. World sounds
    /// are then as loud as their distance from the centre of the screen, whatever the zoom, so a fight in view is
    /// heard and one across town is not.
    /// </summary>
    [RequireComponent(typeof(AudioListener))]
    public sealed class FocusListener : MonoBehaviour
    {
        private RtsCameraRig _rig;
        private Func<Vector3> _earPoint;

        public void Construct(RtsCameraRig rig, Func<Vector3> earPoint)
        {
            if (rig == null)
            {
                throw new ArgumentNullException(nameof(rig));
            }

            _rig = rig;
            _earPoint = earPoint ?? throw new ArgumentNullException(nameof(earPoint));
            FollowFocus();
        }

        private void LateUpdate()
        {
            if (_rig == null)
            {
                return;
            }

            FollowFocus();
        }

        private void FollowFocus()
        {
            transform.SetPositionAndRotation(_earPoint(), _rig.FlatFacing);
        }
    }
}
