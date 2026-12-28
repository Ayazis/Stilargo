using System;
using System.Linq;
using Stilargo.Core.Boats;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// The two loose oars of the rowing boat model (<c>Tools/Art/build_rowing_boat.py</c>): shipped inside the boat, or in
    /// the oarlocks in front of the rower and following the stroke.
    /// </summary>
    internal sealed class BoatOars
    {
        private const string NameStart = "Oar";
        private const int OarCount = 2;

        // In the boat, from its middle at the waterline.
        private const float LockAlongMetres = 0.34f;
        private const float LockAsideMetres = 0.68f;
        private const float LockHeightMetres = 0.526f;
        private const float GripMetres = 0.58f;
        private const float FeatheredDegrees = 80f;

        // Pushed out this far halfway between the floor and the oarlock, so the grip swings past the rower's body.
        private const float PushedOutMetres = 0.35f;

        private readonly Oar[] _oars;

        public BoatOars(Transform boat)
        {
            _oars = boat.GetComponentsInChildren<MeshFilter>()
                .Where(part => part.name.StartsWith(NameStart, StringComparison.Ordinal))
                .Select(part => new Oar(part))
                .ToArray();
            if (_oars.Length != OarCount)
            {
                throw new InvalidOperationException($"'{boat.name}' has {_oars.Length} loose oars instead of {OarCount}. Run Stilargo → Rebuild Rowing Boat.");
            }
        }

        /// <summary>Lays the oars back in the boat.</summary>
        public void Ship()
        {
            foreach (Oar oar in _oars)
            {
                oar.Ship();
            }
        }

        /// <param name="frame">The boat, looking in the direction it goes.</param>
        /// <param name="taken">0 for lying in the boat, 1 for in the oarlocks.</param>
        /// <returns>Where the hands go: on the port side and on the starboard side of the boat.</returns>
        public (Vector3 Port, Vector3 Starboard) Row(BoatFrame frame, OarStroke stroke, float taken)
        {
            // Which oar lies on which side depends on the way the boat goes.
            bool isFirstPort = _oars[0].IsOnPortSide(frame);
            Vector3 port = Move(_oars[isFirstPort ? 0 : 1], -1, frame, (stroke, taken));
            Vector3 starboard = Move(_oars[isFirstPort ? 1 : 0], 1, frame, (stroke, taken));
            return (port, starboard);
        }

        private static Vector3 Move(Oar oar, int side, BoatFrame frame, (OarStroke Stroke, float Taken) rowing)
        {
            float sweep = rowing.Stroke.SweepDegrees * Mathf.Deg2Rad;
            float lift = rowing.Stroke.LiftDegrees * Mathf.Deg2Rad;
            Vector3 level = (frame.Ahead * Mathf.Sin(sweep)) + (frame.Starboard * (side * Mathf.Cos(sweep)));
            Vector3 towardsBlade = ((level * Mathf.Cos(lift)) + (frame.Up * Mathf.Sin(lift))).normalized;
            Vector3 across = Vector3.Cross(towardsBlade, frame.Up).normalized;
            Vector3 face = Quaternion.AngleAxis(FeatheredDegrees * (1f - rowing.Stroke.InWater), towardsBlade) * across;
            Vector3 oarlock = frame.Point(-LockAlongMetres, LockHeightMetres, side * LockAsideMetres);
            Vector3 pushedOut = frame.Starboard * (side * PushedOutMetres * Mathf.Sin(rowing.Taken * Mathf.PI));
            oar.Hold(oarlock, (towardsBlade, face), rowing.Taken);
            oar.Shift(pushedOut);
            return oar.Along(-GripMetres);
        }

        private sealed class Oar
        {
            private readonly Transform _transform;
            private readonly Vector3 _shippedAt;
            private readonly Quaternion _shippedTurn;
            private readonly Vector3 _towardsBlade;
            private readonly Vector3 _face;
            private readonly Quaternion _fromModel;

            // The model's own axes change on import, so they are read from its shape: longest is the shaft, thinnest the blade's face.
            public Oar(MeshFilter part)
            {
                _transform = part.transform;
                _shippedAt = _transform.localPosition;
                _shippedTurn = _transform.localRotation;
                Bounds shape = part.sharedMesh.bounds;
                int[] axes = { 0, 1, 2 };
                int longest = axes.OrderByDescending(axis => shape.size[axis]).First();
                int thinnest = axes.OrderBy(axis => shape.size[axis]).First();
                _towardsBlade = Vector3.zero;
                _towardsBlade[longest] = Mathf.Sign(shape.center[longest]);
                _face = Vector3.zero;
                _face[thinnest] = 1f;
                _fromModel = Quaternion.Inverse(Quaternion.LookRotation(_towardsBlade, _face));
            }

            public bool IsOnPortSide(BoatFrame frame)
            {
                return Vector3.Dot(ShippedPlace - frame.Middle, frame.Starboard) < 0f;
            }

            private Vector3 ShippedPlace => _transform.parent.TransformPoint(_shippedAt);

            public void Ship()
            {
                _transform.localPosition = _shippedAt;
                _transform.localRotation = _shippedTurn;
            }

            public void Hold(Vector3 oarlock, (Vector3 TowardsBlade, Vector3 Face) direction, float taken)
            {
                // Turning the shaft and rolling the blade apart keeps the oar level; one turn for both stands it upright halfway.
                Quaternion shipped = _transform.parent.rotation * _shippedTurn;
                Vector3 shippedFace = shipped * _face;

                // Both sides of the blade are the same, so it rolls to the nearest one.
                Vector3 heldFace = direction.Face * Mathf.Sign(Vector3.Dot(shippedFace, direction.Face));
                Vector3 towardsBlade = Vector3.Slerp(shipped * _towardsBlade, direction.TowardsBlade, taken);
                Vector3 face = Vector3.Slerp(shippedFace, heldFace, taken);
                _transform.SetPositionAndRotation(
                    Vector3.Lerp(ShippedPlace, oarlock, taken), Quaternion.LookRotation(towardsBlade, face) * _fromModel);
            }

            public void Shift(Vector3 offset)
            {
                _transform.position += offset;
            }

            /// <summary>A point on the shaft, in metres from the oarlock towards the blade.</summary>
            public Vector3 Along(float metres)
            {
                return _transform.position + (_transform.rotation * _towardsBlade * metres);
            }
        }
    }
}
