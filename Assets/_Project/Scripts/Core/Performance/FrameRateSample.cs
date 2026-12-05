namespace Stilargo.Core.Performance
{
    /// <summary>The frame rate measured over one refresh interval.</summary>
    public readonly struct FrameRateSample
    {
        public FrameRateSample(float framesPerSecond, float averageFrameMilliseconds, float worstFrameMilliseconds)
        {
            FramesPerSecond = framesPerSecond;
            AverageFrameMilliseconds = averageFrameMilliseconds;
            WorstFrameMilliseconds = worstFrameMilliseconds;
        }

        public float FramesPerSecond { get; }

        public float AverageFrameMilliseconds { get; }

        public float WorstFrameMilliseconds { get; }
    }
}
