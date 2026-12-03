using System.Collections.Generic;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Intel
{
    /// <summary>The enemies a team may spot right now: the other side's soldiers and mutants, not buildings.</summary>
    public interface ISightingSources
    {
        IEnumerable<ICombatTarget> Current { get; }
    }
}
