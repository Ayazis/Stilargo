using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Hud;

namespace Stilargo.Core.Interiors.Dressing
{
    /// <summary>How one kind of room is dressed: its wall paint, the props it wants, most important first, and its litter.</summary>
    public sealed class RoomDressing
    {
        public RoomDressing(string roomKind, HudColor paint)
        {
            if (string.IsNullOrWhiteSpace(roomKind))
            {
                throw new ArgumentException("A room dressing needs a room kind.", nameof(roomKind));
            }

            RoomKind = roomKind;
            Paint = paint;
        }

        public string RoomKind { get; }

        public HudColor Paint { get; }

        public IReadOnlyList<PropSpec> Props { get; private set; } = Array.Empty<PropSpec>();

        /// <summary>Pieces strewn along the walls at random.</summary>
        public IReadOnlyList<PropSpec> Litter { get; private set; } = Array.Empty<PropSpec>();

        public RoomDressing WithProps(IEnumerable<PropSpec> props)
        {
            Props = RequireNoNulls(props, nameof(props));
            return this;
        }

        public RoomDressing WithLitter(IEnumerable<PropSpec> litter)
        {
            Litter = RequireNoNulls(litter, nameof(litter));
            if (Litter.Any(piece => piece.IsSolid))
            {
                throw new ArgumentException($"Room '{RoomKind}': litter must not block walking.", nameof(litter));
            }

            return this;
        }

        private static IReadOnlyList<PropSpec> RequireNoNulls(IEnumerable<PropSpec> items, string name)
        {
            List<PropSpec> list = (items ?? throw new ArgumentNullException(name)).ToList();
            return list.Contains(null) ? throw new ArgumentException("Must not contain null.", name) : list;
        }
    }
}
