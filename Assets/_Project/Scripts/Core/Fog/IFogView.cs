using System;

namespace Stilargo.Core.Fog
{
    /// <summary>A fog of war as the screen shows it: the overlay paints it, fog-hidden objects follow it.</summary>
    public interface IFogView
    {
        event Action Refreshed;

        int Width { get; }

        int Height { get; }

        float CellSize { get; }

        /// <summary>False while the fog is lifted: everything shows, the map's surroundings included.</summary>
        bool IsFogEnabled { get; }

        /// <summary>Goes up whenever the picture changes, indoors or out; a refresh that shows the same keeps it.</summary>
        int Version { get; }

        /// <summary>Copies every cell's state at once; cell (x, y) lands at index (y * Width) + x.</summary>
        void CopyStatesTo(VisibilityState[] destination);

        /// <summary>Positions outside the map count as not visible.</summary>
        bool IsVisible(WorldPoint position);
    }
}
