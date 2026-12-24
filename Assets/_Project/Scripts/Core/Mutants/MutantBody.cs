using System;
using System.Numerics;

namespace Stilargo.Core.Mutants
{
    /// <summary>
    /// A felled mutant as a body that lies in the open, is carried, or is hidden for good. A carried or hidden one
    /// doesn't wake up; one in the open sleeps on for as long as it was knocked out.
    /// </summary>
    public sealed class MutantBody
    {
        private readonly IFallenMutant _mutant;
        private readonly float _lieSeconds;
        private float _age;
        private bool _isCarried;
        private bool _isHidden;

        public MutantBody(IFallenMutant mutant, float lieSeconds)
        {
            _mutant = mutant ?? throw new ArgumentNullException(nameof(mutant));
            _lieSeconds = lieSeconds;
            HoldOrRelease();
        }

        public Vector3 Position => _mutant.Position;

        public bool IsInTheOpen => !_isCarried && !_isHidden && _mutant.IsDown;

        /// <summary>True once there is nothing left to find or carry: hidden, awake again or cleared away.</summary>
        public bool IsGone => _isHidden || !_mutant.IsDown;

        public bool IsUnconscious => _mutant.IsUnconscious;

        public void Tick(float deltaSeconds)
        {
            _age += deltaSeconds;
            HoldOrRelease();
        }

        public void PickUp()
        {
            RequireInTheOpen();
            _isCarried = true;
            HoldOrRelease();
        }

        public void MoveTo(Vector3 position)
        {
            _mutant.MoveTo(position);
        }

        public void PutDown(Vector3 position)
        {
            RequireCarried();
            _isCarried = false;
            _mutant.MoveTo(position);
            HoldOrRelease();
        }

        public void Hide()
        {
            RequireCarried();
            _isCarried = false;
            _isHidden = true;
            HoldOrRelease();
            _mutant.Vanish();
        }

        public void Wake()
        {
            RequireInTheOpen();
            _mutant.Wake();
        }

        private void HoldOrRelease()
        {
            bool isDeadAndFresh = !_mutant.IsUnconscious && _age < _lieSeconds;
            _mutant.HoldsCondition = _isCarried || _isHidden || isDeadAndFresh;
        }

        private void RequireInTheOpen()
        {
            if (!IsInTheOpen)
            {
                throw new InvalidOperationException("Only a body that lies in the open can be picked up or woken.");
            }
        }

        private void RequireCarried()
        {
            if (!_isCarried)
            {
                throw new InvalidOperationException("Only a carried body can be put down or hidden.");
            }
        }
    }
}
