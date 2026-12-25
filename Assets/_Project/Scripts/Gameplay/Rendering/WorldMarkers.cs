namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// The layer of everything drawn in the world only to inform the player, such as rings and paths, so a camera can
    /// leave it out.
    /// </summary>
    public static class WorldMarkers
    {
        // Left unnamed in the tag manager: only code uses it, so no project setting changes.
        public const int Layer = 8;
        public const int Mask = 1 << Layer;
    }
}
