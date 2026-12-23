using System;
using Stilargo.Core.Interiors.Dressing;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>How the walls of the start house look: the paint of each room and what the years did to it.</summary>
    public sealed class WallFinish
    {
        public WallFinish(RoomPaints paints, WallWearSettings wear)
        {
            Paints = paints ?? throw new ArgumentNullException(nameof(paints));
            Wear = wear ?? throw new ArgumentNullException(nameof(wear));
        }

        /// <summary>One paint for every room, aged as usual.</summary>
        public static WallFinish Plain => new WallFinish(new RoomPaints(RoomDressingSettings.Bare), new WallWearSettings());

        public RoomPaints Paints { get; }

        public WallWearSettings Wear { get; }
    }
}
