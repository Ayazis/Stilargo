using System;
using System.Numerics;

namespace Stilargo.Core.Combat
{
    /// <summary>Captures the original target through the contact callback, even if targeting changes.</summary>
    internal sealed class AttackWindup
    {
        private Action<Vector3> _contact;
        private float _remaining;

        public bool IsPending => _contact != null;

        public void Start(float delay, Action<Vector3> contact)
        {
            if (IsPending)
            {
                throw new InvalidOperationException("An attack is already in progress.");
            }

            _remaining = delay;
            _contact = contact ?? throw new ArgumentNullException(nameof(contact));
        }

        public void Cancel()
        {
            _contact = null;
        }

        public void Tick(float seconds, Vector3 origin)
        {
            if (!IsPending)
            {
                return;
            }

            _remaining -= seconds;
            if (_remaining <= 0f)
            {
                Action<Vector3> resolve = _contact;
                Cancel();
                resolve(origin);
            }
        }
    }
}
