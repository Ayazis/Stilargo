namespace Stilargo.Gameplay.Rendering
{
    /// <summary>Something that draws markers for the player and can take them out of the picture.</summary>
    public interface IMarkerDisplay
    {
        void HideMarkers();

        void ShowMarkers();
    }
}
