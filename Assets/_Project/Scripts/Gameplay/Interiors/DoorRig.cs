using System;
using System.Linq;
using Stilargo.Core.Interiors.Doors;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// The parts of an authored double door (<c>Tools/Art/build_doors.py</c>): two hinged leaves with damaged
    /// variants, the broken door, the barricade boards in the order they come off, and a socket on the inside.
    /// Directions are worked out from where the parts sit, so the model's import axes don't matter.
    /// </summary>
    public sealed class DoorRig : MonoBehaviour, IDoorLook
    {
        [SerializeField] private Transform _insideSocket;
        [SerializeField] private Transform _hingeA;
        [SerializeField] private Transform _hingeB;
        [SerializeField] private GameObject _leafA;
        [SerializeField] private GameObject _damagedLeafA;
        [SerializeField] private GameObject _leafB;
        [SerializeField] private GameObject _damagedLeafB;
        [SerializeField] private GameObject _broken;
        [SerializeField] private GameObject[] _boards = Array.Empty<GameObject>();
        [SerializeField, Range(0f, 120f)] private float _openDegrees = 90f;

        private Leaf _a;
        private Leaf _b;
        private bool _isCaptured;

        public int BoardCount => _boards.Length;

        /// <summary>The way into the room, in the rig's own space, level with the floor.</summary>
        public Vector3 LocalInside
        {
            get
            {
                Vector3 toInside = transform.InverseTransformPoint(_insideSocket.position);
                return Mathf.Abs(toInside.x) > Mathf.Abs(toInside.z)
                    ? Vector3.right * Mathf.Sign(toInside.x)
                    : Vector3.forward * Mathf.Sign(toInside.z);
            }
        }

        /// <summary>Hangs a door model under <paramref name="parent"/>, turned so its inside socket points along <paramref name="inward"/>.</summary>
        public static DoorRig Hang(GameObject prefab, Transform parent, Vector3 inward)
        {
            GameObject model = Instantiate(prefab, parent);
            var rig = model.GetComponent<DoorRig>();
            if (rig == null)
            {
                throw new InvalidOperationException($"Door model {prefab.name} has no {nameof(DoorRig)}; rebuild it with Stilargo → Build World Prefab.");
            }

            model.transform.localPosition = Vector3.zero;
            float yaw = Vector3.SignedAngle(rig.LocalInside, inward, Vector3.up);
            model.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return rig;
        }

        /// <summary>Hides the door and its frame for good, to nail the boards over something else.</summary>
        public void KeepOnlyBoards()
        {
            foreach (Renderer part in GetComponentsInChildren<Renderer>(true))
            {
                if (!_boards.Any(board => board != null && part.transform.IsChildOf(board.transform)))
                {
                    part.gameObject.SetActive(false);
                }
            }
        }

        public void SetOpen(float progress)
        {
            Capture();
            _a.Turn(_openDegrees * progress);
            _b.Turn(_openDegrees * progress);
        }

        public void Show(DoorCondition condition)
        {
            bool isHanging = condition != DoorCondition.Broken;
            bool isDamaged = condition == DoorCondition.Damaged;
            _hingeA.gameObject.SetActive(isHanging);
            _hingeB.gameObject.SetActive(isHanging);
            SetShown(_leafA, !isDamaged);
            SetShown(_leafB, !isDamaged);
            SetShown(_damagedLeafA, isDamaged);
            SetShown(_damagedLeafB, isDamaged);
            SetShown(_broken, !isHanging);
        }

        // Board 1 comes off first, so the last ones stay up longest.
        public void ShowBoards(int count)
        {
            for (int board = 0; board < _boards.Length; board++)
            {
                SetShown(_boards[board], board >= _boards.Length - count);
            }
        }

        private static void SetShown(GameObject part, bool isShown)
        {
            if (part != null)
            {
                part.SetActive(isShown);
            }
        }

        // Read once, while both leaves are still shut.
        private void Capture()
        {
            if (_isCaptured)
            {
                return;
            }

            _isCaptured = true;
            _a = Leaf.From(_hingeA, _leafA, this);
            _b = Leaf.From(_hingeB, _leafB, this);
        }

        private readonly struct Leaf
        {
            private readonly Transform _hinge;
            private readonly Quaternion _closed;
            private readonly Vector3 _axis;

            private Leaf(Transform hinge, Quaternion closed, Vector3 axis)
            {
                _hinge = hinge;
                _closed = closed;
                _axis = axis;
            }

            // Turns whichever way carries the free edge into the room.
            public static Leaf From(Transform hinge, GameObject leaf, DoorRig rig)
            {
                Renderer body = leaf.GetComponentInChildren<Renderer>(true);
                Vector3 up = rig.transform.up;
                Vector3 inside = rig.transform.TransformDirection(rig.LocalInside);
                float sign = Mathf.Sign(Vector3.Dot(Vector3.Cross(up, body.bounds.center - hinge.position), inside));
                return new Leaf(hinge, hinge.localRotation, hinge.parent.InverseTransformDirection(up * sign));
            }

            public void Turn(float degrees)
            {
                _hinge.localRotation = Quaternion.AngleAxis(degrees, _axis) * _closed;
            }
        }
    }
}
