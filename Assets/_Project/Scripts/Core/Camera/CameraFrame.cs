namespace Stilargo.Core.Camera
{
    /// <summary>
    /// Per-frame facts the camera needs besides input: the window size and the elapsed time.
    /// </summary>
    public readonly struct CameraFrame
    {
        /// <summary>The longest frame the camera moves for.</summary>
        public const float LongestStepSeconds = 0.1f;

        public CameraFrame(ScreenSize screen, float deltaTime)
        {
            Screen = screen;
            DeltaTime = SettingGuard.NonNegative(deltaTime, nameof(deltaTime));
        }

        /// <summary>
        /// A frame whose time is capped, so the seconds-long frame after loading can't throw the camera across the map
        /// when the pointer rests on the screen edge.
        /// </summary>
        public static CameraFrame Capped(ScreenSize screen, float deltaTime)
        {
            return new CameraFrame(screen, deltaTime > LongestStepSeconds ? LongestStepSeconds : deltaTime);
        }

        public ScreenSize Screen { get; }

        public float DeltaTime { get; }
    }
}
