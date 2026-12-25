using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// Milliseconds per render pass or profiler marker, collected over a stretch of frames. They nest (a time includes the
    /// ones inside it), so the means don't add up to the frame.
    /// </summary>
    public sealed class PassTimes
    {
        private readonly Dictionary<string, double> _sums = new Dictionary<string, double>();

        public int FrameCount { get; private set; }

        /// <summary>Counts one more frame. A pass that didn't run in it adds nothing, which lowers its mean.</summary>
        public void AddFrame(IEnumerable<KeyValuePair<string, double>> passMilliseconds)
        {
            if (passMilliseconds == null)
            {
                throw new ArgumentNullException(nameof(passMilliseconds));
            }

            foreach (KeyValuePair<string, double> pass in passMilliseconds)
            {
                if (!(pass.Value >= 0d) || double.IsInfinity(pass.Value))
                {
                    throw new ArgumentOutOfRangeException(nameof(passMilliseconds), pass.Value, $"Pass '{pass.Key}' needs a finite time of zero or more.");
                }

                _sums.TryGetValue(pass.Key, out double sum);
                _sums[pass.Key] = sum + pass.Value;
            }

            FrameCount++;
        }

        /// <summary>Every pass whose mean is at least <paramref name="leastMilliseconds"/>, slowest first.</summary>
        public IReadOnlyList<KeyValuePair<string, double>> MeansFrom(double leastMilliseconds)
        {
            return _sums
                .Select(pass => new KeyValuePair<string, double>(pass.Key, pass.Value / FrameCount))
                .Where(pass => pass.Value >= leastMilliseconds)
                .OrderByDescending(pass => pass.Value)
                .ToList();
        }
    }
}
