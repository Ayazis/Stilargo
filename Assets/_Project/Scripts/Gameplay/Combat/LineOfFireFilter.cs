using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Mutants;

namespace Stilargo.Gameplay.Combat
{
    /// <summary>A soldier only shoots at what it has a clear line to: not through walls, shut doors, furniture or floors.</summary>
    public sealed class LineOfFireFilter : ITargetFilter
    {
        private readonly ISightLine _sightLine;

        public LineOfFireFilter(ISightLine sightLine)
        {
            _sightLine = sightLine ?? throw new ArgumentNullException(nameof(sightLine));
        }

        public bool Allows(System.Numerics.Vector3 unitPosition, ICombatTarget target)
        {
            return _sightLine.IsClear(unitPosition, target.Position);
        }
    }
}
