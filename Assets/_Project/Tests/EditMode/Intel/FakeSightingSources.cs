using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Intel;

namespace Stilargo.Tests.EditMode.Intel
{
    public sealed class FakeSightingSources : ISightingSources
    {
        public List<ICombatTarget> Enemies { get; } = new List<ICombatTarget>();

        public IEnumerable<ICombatTarget> Current => Enemies;
    }
}
