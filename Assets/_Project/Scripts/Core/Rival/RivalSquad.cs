using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// The rival's units and the point they first gathered at. Recruits join during the match. A unit can be
    /// withdrawn, e.g. when badly hurt: it stays in the squad but strategies give it no orders until it rejoins.
    /// </summary>
    public sealed class RivalSquad
    {
        private readonly List<IRivalUnit> _units;
        private readonly HashSet<IRivalUnit> _withdrawn = new HashSet<IRivalUnit>();
        private readonly HashSet<IRivalUnit> _onDuty = new HashSet<IRivalUnit>();

        public RivalSquad(IReadOnlyList<IRivalUnit> units, Vector3 startPosition)
        {
            if (units == null)
            {
                throw new ArgumentNullException(nameof(units));
            }

            if (units.Count == 0 || units.Any(unit => unit == null))
            {
                throw new ArgumentException("A squad needs at least one unit and no null entries.", nameof(units));
            }

            _units = units.ToList();
            StartPosition = startPosition;
        }

        /// <summary>Raised when a recruit joins.</summary>
        public event Action<IRivalUnit> Joined;

        /// <summary>All units, dead and withdrawn ones included, so each keeps its index for spreading out.</summary>
        public IReadOnlyList<IRivalUnit> Units => _units;

        /// <summary>Where the squad first gathered; its home until the rival owns a house.</summary>
        public Vector3 StartPosition { get; }

        public bool HasAliveUnits => LivingCount > 0;

        // A loop rather than LINQ: the brain, the HUD and the chronicle ask every frame.
        public int LivingCount
        {
            get
            {
                int count = 0;
                foreach (IRivalUnit unit in _units)
                {
                    if (unit.IsAlive)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>Living units that take orders from the strategies, in squad order.</summary>
        public IEnumerable<IRivalUnit> Available => _units.Where(IsAvailable);

        /// <summary>The combined health of the available units, so two half-dead soldiers count as one.</summary>
        public float AvailableStrength => Available.Sum(unit => unit.HealthFraction);

        public void Add(IRivalUnit unit)
        {
            if (unit == null)
            {
                throw new ArgumentNullException(nameof(unit));
            }

            if (_units.Contains(unit))
            {
                throw new InvalidOperationException("The unit is already in the squad.");
            }

            _units.Add(unit);
            Joined?.Invoke(unit);
        }

        public bool IsAvailable(IRivalUnit unit)
        {
            return unit.IsAlive && !_withdrawn.Contains(unit) && !_onDuty.Contains(unit);
        }

        /// <summary>True while the unit is busy with a task of its own, e.g. carrying a downed teammate home.</summary>
        public bool IsOnDuty(IRivalUnit unit)
        {
            return _onDuty.Contains(unit);
        }

        /// <summary>Takes the unit off the strategies' hands for a task of its own until <see cref="EndDuty"/>.</summary>
        public void AssignDuty(IRivalUnit unit)
        {
            if (!_units.Contains(unit))
            {
                throw new ArgumentException("The unit is not in the squad.", nameof(unit));
            }

            _onDuty.Add(unit);
        }

        public void EndDuty(IRivalUnit unit)
        {
            _onDuty.Remove(unit);
        }

        public bool IsWithdrawn(IRivalUnit unit)
        {
            return _withdrawn.Contains(unit);
        }

        /// <summary>The living units that were withdrawn, e.g. too hurt to fight.</summary>
        public int WithdrawnCount => _units.Count(unit => unit.IsAlive && _withdrawn.Contains(unit));

        /// <summary>Hands a withdrawn unit back to the strategies.</summary>
        public void Rejoin(IRivalUnit unit)
        {
            if (!_withdrawn.Remove(unit))
            {
                throw new ArgumentException("The unit is not withdrawn.", nameof(unit));
            }
        }

        /// <summary>Takes the unit off the strategies' hands until it rejoins.</summary>
        public void Withdraw(IRivalUnit unit)
        {
            if (!_units.Contains(unit))
            {
                throw new ArgumentException("The unit is not in the squad.", nameof(unit));
            }

            _withdrawn.Add(unit);
        }

        /// <summary>Orders the unit to the destination unless it is already within the tolerance of it.</summary>
        public static void SendUnlessNear(IRivalUnit unit, Vector3 destination, float toleranceMetres)
        {
            if (GroundDistance.Between(unit.Position, destination) <= toleranceMetres)
            {
                return;
            }

            unit.Orders.MoveTo(destination);
        }
    }
}
