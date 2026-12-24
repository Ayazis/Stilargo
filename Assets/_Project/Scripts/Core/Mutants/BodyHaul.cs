using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Capture;

namespace Stilargo.Core.Mutants
{
    /// <summary>What one soldier does with bodies: picks one up, and lays it down again or shuts it away in a cupboard.</summary>
    public sealed class BodyHaul
    {
        private readonly MutantBodies _bodies;
        private readonly BodyCupboards _cupboards;
        private readonly Func<IReadOnlyList<SearchContainer>> _roomContainers;
        private MutantBody _carried;

        /// <param name="roomContainers">What stands in the room the soldier is in now; empty outdoors.</param>
        public BodyHaul(MutantBodies bodies, BodyCupboards cupboards, Func<IReadOnlyList<SearchContainer>> roomContainers)
        {
            _bodies = bodies ?? throw new ArgumentNullException(nameof(bodies));
            _cupboards = cupboards ?? throw new ArgumentNullException(nameof(cupboards));
            _roomContainers = roomContainers ?? throw new ArgumentNullException(nameof(roomContainers));
        }

        public bool IsCarrying => _carried != null;

        public bool CanPickUp(Vector3 position, float reachMetres)
        {
            return !IsCarrying && _bodies.NearestTo(position, reachMetres) != null;
        }

        public void PickUp(Vector3 position, float reachMetres)
        {
            MutantBody body = IsCarrying ? null : _bodies.NearestTo(position, reachMetres);
            if (body == null)
            {
                return;
            }

            body.PickUp();
            _carried = body;
        }

        public void Follow(Vector3 position)
        {
            _carried?.MoveTo(position);
        }

        public bool CanHide(Vector3 position)
        {
            return IsCarrying && _cupboards.FreeWithinReach(position, _roomContainers()) != null;
        }

        /// <summary>Lays the body down here, or hides it when an open, empty cupboard is within reach.</summary>
        public void PutDown(Vector3 position)
        {
            if (!CanHide(position))
            {
                Drop(position);
                return;
            }

            _cupboards.Fill(_cupboards.FreeWithinReach(position, _roomContainers()));
            _carried.Hide();
            _carried = null;
        }

        /// <summary>Lets go of the body on the spot, whatever is near.</summary>
        public void Drop(Vector3 position)
        {
            _carried?.PutDown(position);
            _carried = null;
        }
    }
}
