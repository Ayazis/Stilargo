using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// The moving parts and sockets of one piece of furniture. Directions are worked out from where the parts sit, so
    /// the model's import axes don't matter. Parts a piece lacks (a chest has no doors) are left empty.
    /// </summary>
    public sealed class FurnitureRig : MonoBehaviour
    {
        [SerializeField] private Transform _standSocket;
        [SerializeField] private Transform _lootSocket;
        [SerializeField] private Transform _rifleSocket;
        [SerializeField] private Transform _drawer;
        [SerializeField] private Transform _leftDoor;
        [SerializeField] private Transform _rightDoor;
        [SerializeField] private GameObject _closedLock;
        [SerializeField] private GameObject _brokenLock;
        [SerializeField, Min(0f)] private float _drawerTravelMetres = 0.3f;
        [SerializeField, Range(0f, 120f)] private float _doorOpenDegrees = 95f;

        private Vector3 _drawerClosed;
        private Door _left;
        private Door _right;
        private bool _isCaptured;

        public Transform LootSocket => _lootSocket;

        public Transform RifleSocket => _rifleSocket;

        /// <summary>The way the front looks, in the rig's own space, level with the floor.</summary>
        public Vector3 LocalFront
        {
            get
            {
                Vector3 toStand = transform.InverseTransformPoint(_standSocket.position);
                return Mathf.Abs(toStand.x) > Mathf.Abs(toStand.z)
                    ? Vector3.right * Mathf.Sign(toStand.x)
                    : Vector3.forward * Mathf.Sign(toStand.z);
            }
        }

        public void ShowLock(bool isClosed, bool isBroken)
        {
            SetShown(_closedLock, isClosed);
            SetShown(_brokenLock, isBroken);
        }

        /// <summary>Moves the drawer or doors: 0 is closed, 1 fully open.</summary>
        public void SetOpen(float progress)
        {
            Capture();
            if (_drawer != null)
            {
                Vector3 travel = transform.TransformDirection(LocalFront) * (_drawerTravelMetres * progress);
                _drawer.localPosition = _drawerClosed + _drawer.parent.InverseTransformVector(travel);
            }

            _left.Turn(_doorOpenDegrees * progress);
            _right.Turn(_doorOpenDegrees * progress);
        }

        private static void SetShown(GameObject part, bool isShown)
        {
            if (part != null)
            {
                part.SetActive(isShown);
            }
        }

        // Read once, while everything is still closed.
        private void Capture()
        {
            if (_isCaptured)
            {
                return;
            }

            _isCaptured = true;
            _drawerClosed = _drawer == null ? Vector3.zero : _drawer.localPosition;
            _left = Door.From(_leftDoor, this);
            _right = Door.From(_rightDoor, this);
        }

        private readonly struct Door
        {
            private readonly Transform _hinge;
            private readonly Quaternion _closed;
            private readonly Vector3 _axis;

            private Door(Transform hinge, Quaternion closed, Vector3 axis)
            {
                _hinge = hinge;
                _closed = closed;
                _axis = axis;
            }

            // Turns whichever way carries the free edge towards the front.
            public static Door From(Transform hinge, FurnitureRig rig)
            {
                if (hinge == null)
                {
                    return default;
                }

                Renderer leaf = hinge.GetComponentInChildren<Renderer>(true);
                Vector3 up = rig.transform.up;
                Vector3 front = rig.transform.TransformDirection(rig.LocalFront);
                float sign = Mathf.Sign(Vector3.Dot(Vector3.Cross(up, leaf.bounds.center - hinge.position), front));
                return new Door(hinge, hinge.localRotation, hinge.parent.InverseTransformDirection(up * sign));
            }

            public void Turn(float degrees)
            {
                if (_hinge != null)
                {
                    _hinge.localRotation = Quaternion.AngleAxis(degrees, _axis) * _closed;
                }
            }
        }
    }
}
