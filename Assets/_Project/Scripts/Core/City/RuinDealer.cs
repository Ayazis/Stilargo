using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.City
{
    /// <summary>
    /// Gives the houses that stand as ruins their models. Where several fit, they are dealt out in turn, so houses of one
    /// size near each other differ and the same town always looks the same.
    /// </summary>
    public sealed class RuinDealer
    {
        private readonly IReadOnlyList<RuinKind> _kinds;

        /// <param name="kinds">The ruins there are; those that fit the same plots are dealt out in this order.</param>
        public RuinDealer(IReadOnlyList<RuinKind> kinds)
        {
            _kinds = kinds ?? throw new ArgumentNullException(nameof(kinds));
        }

        /// <summary>Per ruined plot the number of its kind; a plot that no ruin fits is left out and stays whole.</summary>
        public IReadOnlyDictionary<Plot, int> Deal(CityLayout layout, RuinedHousesSettings where)
        {
            if (layout == null || where == null)
            {
                throw new ArgumentNullException(layout == null ? nameof(layout) : nameof(where));
            }

            var dealt = new Dictionary<Plot, int>();
            var turns = new Dictionary<int, int>();
            foreach (Plot plot in layout.Plots.Where(plot => where.Covers(plot, layout.CellSize)))
            {
                List<int> fitting = Enumerable.Range(0, _kinds.Count).Where(kind => _kinds[kind].Fits(plot, layout)).ToList();
                if (fitting.Count == 0)
                {
                    continue;
                }

                turns.TryGetValue(fitting[0], out int turn);
                dealt.Add(plot, fitting[turn % fitting.Count]);
                turns[fitting[0]] = turn + 1;
            }

            return dealt;
        }
    }
}
