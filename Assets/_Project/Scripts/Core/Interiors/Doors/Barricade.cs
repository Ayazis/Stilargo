using System;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>Planks over a door or a window, which take the blows before what is behind them does.</summary>
    public sealed class Barricade
    {
        private readonly float _hitPoints;
        private readonly DoorSettings _settings;

        /// <param name="hitPoints">How much bashing it absorbs when it is fresh.</param>
        /// <param name="settings">How many planks it takes and whether it can break at all.</param>
        public Barricade(float hitPoints, DoorSettings settings)
        {
            _hitPoints = hitPoints > 0f && !float.IsInfinity(hitPoints)
                ? hitPoints
                : throw new ArgumentOutOfRangeException(nameof(hitPoints), hitPoints, "Must be positive.");
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public float Health { get; private set; }

        public bool IsUp => Health > 0f;

        public float Fraction => Health / _hitPoints;

        public bool IsImpenetrable => IsUp && !_settings.BarricadesCanBreak;

        public void PutUp()
        {
            Health = _hitPoints;
        }

        /// <summary>Returns the planks that are still whole: all of them only if it was never hit.</summary>
        public int TakeDown()
        {
            if (!IsUp)
            {
                throw new InvalidOperationException("There is no barricade to tear down.");
            }

            int planks = (int)Math.Floor(_settings.PlanksPerBarricade * Fraction);
            Health = 0f;
            return planks;
        }

        /// <summary>Takes a blow and returns the damage that gets past it.</summary>
        public float Absorb(float damage)
        {
            if (!(damage >= 0f) || float.IsInfinity(damage))
            {
                throw new ArgumentOutOfRangeException(nameof(damage), damage, "Must be zero or positive.");
            }

            if (IsImpenetrable)
            {
                return 0f;
            }

            float absorbed = Math.Min(Health, damage);
            Health -= absorbed;
            return damage - absorbed;
        }
    }
}
