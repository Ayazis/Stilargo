using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// Where a stretch of frames spent its time (milliseconds, means): the main thread, the render thread, and how long
    /// the main thread waited on present. A long present wait means the GPU is the limit, so whole-frame times then
    /// measure the GPU's cost; a short one means the CPU is, and GPU costs hide behind it.
    /// </summary>
    public sealed class FrameThreadTimes
    {
        private double _mainSum;
        private double _renderSum;
        private double _presentWaitSum;

        public int Count { get; private set; }

        public double MainThreadMilliseconds => Mean(_mainSum);

        public double RenderThreadMilliseconds => Mean(_renderSum);

        public double PresentWaitMilliseconds => Mean(_presentWaitSum);

        /// <summary>Share (0-1) of the main thread's time spent waiting on present.</summary>
        public double PresentWaitShare => MainThreadMilliseconds > 0d ? PresentWaitMilliseconds / MainThreadMilliseconds : 0d;

        public void Add(double mainMilliseconds, double renderMilliseconds, double presentWaitMilliseconds)
        {
            if (!(mainMilliseconds > 0d) || !(renderMilliseconds >= 0d) || !(presentWaitMilliseconds >= 0d)
                || double.IsInfinity(mainMilliseconds + renderMilliseconds + presentWaitMilliseconds))
            {
                throw new ArgumentOutOfRangeException(nameof(mainMilliseconds), "A frame takes a positive main-thread time; render and wait times are not negative.");
            }

            _mainSum += mainMilliseconds;
            _renderSum += renderMilliseconds;
            _presentWaitSum += presentWaitMilliseconds;
            Count++;
        }

        private double Mean(double sum)
        {
            if (Count == 0)
            {
                throw new InvalidOperationException("No frames were added.");
            }

            return sum / Count;
        }
    }
}
