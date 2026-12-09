using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.Interiors
{
    /// <summary>
    /// How one building style or landmark lays out its floors: the first rooms of the ground floor and of each upper
    /// floor by kind id, the kind that fills the rest, and whether it has an attic.
    /// </summary>
    public sealed class InteriorTemplate
    {
        public InteriorTemplate(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("An interior template needs a key (a style, a landmark or Default).", nameof(key));
            }

            Key = key;
        }

        public string Key { get; }

        public FloorPlan Ground { get; private set; } = new FloorPlan(Array.Empty<string>(), RoomKind.DefaultId);

        public FloorPlan Upper { get; private set; } = new FloorPlan(Array.Empty<string>(), RoomKind.DefaultId);

        public bool HasAttic { get; private set; }

        public InteriorTemplate WithGround(FloorPlan plan)
        {
            Ground = plan ?? throw new ArgumentNullException(nameof(plan));
            return this;
        }

        public InteriorTemplate WithUpper(FloorPlan plan)
        {
            Upper = plan ?? throw new ArgumentNullException(nameof(plan));
            return this;
        }

        public InteriorTemplate WithAttic()
        {
            HasAttic = true;
            return this;
        }

        /// <summary>Every room kind id this template names.</summary>
        public IEnumerable<string> KindIds => Ground.KindIds.Concat(Upper.KindIds);
    }
}
