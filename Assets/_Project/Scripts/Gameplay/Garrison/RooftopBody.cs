using System;
using Stilargo.Core.City;
using Stilargo.Core.Fog;
using UnityEngine;

namespace Stilargo.Gameplay.Garrison
{
    /// <summary>
    /// Stands a soldier's visible body on what is left of a ruin's roof. The unit itself keeps the height of its slot,
    /// which counts for sight and shooting; under a whole roof nobody sees the difference, over a hole it would hang in the air.
    /// </summary>
    public sealed class RooftopBody
    {
        private const float FeetHalfSizeMetres = 0.3f;

        private readonly Transform _body;
        private readonly Transform _unit;
        private readonly RoofHeights _brokenRoofs;
        private float _liftMetres;

        /// <param name="body">What is seen of the soldier, a child of its unit.</param>
        public RooftopBody(Transform body, RoofHeights brokenRoofs)
        {
            _body = body != null ? body : throw new ArgumentNullException(nameof(body));
            _unit = body.parent;
            _brokenRoofs = brokenRoofs ?? throw new ArgumentNullException(nameof(brokenRoofs));
        }

        /// <param name="feet">Where the slot has the soldier stand.</param>
        public void StandOn(Vector3 feet)
        {
            float roof = _brokenRoofs.HighestUnder(new WorldPoint(feet.x, feet.z), FeetHalfSizeMetres, feet.y);
            Lift(roof - feet.y);
        }

        public void StepOff()
        {
            Lift(0f);
        }

        // A fallen soldier's body is no longer its unit's: it stays where it lies.
        private void Lift(float metres)
        {
            if (_body == null || _body.parent != _unit)
            {
                return;
            }

            _body.localPosition += Vector3.up * (metres - _liftMetres);
            _liftMetres = metres;
        }
    }
}
