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

        /// <summary>
        /// Whether some ground within a few metres of a point was ever seen. Where none was, the picture is black. Always
        /// true while the fog is lifted.
        /// </summary>
        bool IsExploredAround(WorldPoint point);

        /// <summary>
        /// How far along <paramref name="forward"/> there is anything but black to see from <paramref name="eye"/>, with
        /// some room to spare. Infinite while the fog is lifted.
        /// </summary>
        float FarthestExploredDepth(System.Numerics.Vector3 eye, System.Numerics.Vector3 forward);

        /// <summary>Positions outside the map count as not visible.</summary>
        bool IsVisible(WorldPoint position);
    }
}
