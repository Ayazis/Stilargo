using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Capture;

namespace Stilargo.Core.Mutants
{
    /// <summary>The cupboards with a body in them; each opened one has room for a single body.</summary>
    public sealed class BodyCupboards
    {
        private readonly HashSet<SearchContainer> _filled = new HashSet<SearchContainer>();

        /// <summary>An opened cupboard at arm's reach without a body in it; null for none.</summary>
        public SearchContainer FreeWithinReach(Vector3 position, IReadOnlyList<SearchContainer> containers)
        {
            foreach (SearchContainer container in containers)
            {
                if (container.IsCupboard && container.IsOpen && !_filled.Contains(container) && container.InReach(position))
                {
                    return container;
                }
            }

            return null;
        }

        public void Fill(SearchContainer cupboard)
        {
            if (!_filled.Add(cupboard ?? throw new ArgumentNullException(nameof(cupboard))))
            {
                throw new InvalidOperationException("This cupboard already holds a body.");
            }
        }
    }
}
