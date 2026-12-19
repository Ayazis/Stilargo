using Stilargo.Core.City;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>Part of an outer wall that the cutaway can cut down when it faces the camera, or hide above the viewed floor.</summary>
    public interface ICutawayPart
    {
        int Floor { get; }

        Facing Outward { get; }

        void Hide();

        void Restore();

        /// <summary>Lowers the part's top to <paramref name="cutHeight"/> (world height), hiding it when nothing is left.</summary>
        void Cut(float cutHeight);
    }
}
