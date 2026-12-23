using System;
using System.Collections.Generic;
using Unity.Profiling;
using Unity.Profiling.LowLevel;
using Unity.Profiling.LowLevel.Unsafe;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Reads how long the GPU spent on each of HDRP's render passes in the last frame. Unity only measures passes in
    /// development players (Stilargo → Build Performance Player); in a release player there is nothing to record.
    /// </summary>
    public sealed class GpuPassRecorders : IDisposable
    {
        private const double MillisecondsPerNanosecond = 1e-6;
        private const int LastFrameOnly = 1;

        private const ProfilerRecorderOptions Options = ProfilerRecorderOptions.GpuRecorder
            | ProfilerRecorderOptions.SumAllSamplesInFrame
            | ProfilerRecorderOptions.WrapAroundWhenCapacityReached
            | ProfilerRecorderOptions.StartImmediately;

        private readonly Dictionary<string, ProfilerRecorder> _recorders = new Dictionary<string, ProfilerRecorder>();

        /// <summary>Records every pass that has run so far, so create this once the game renders normally.</summary>
        public GpuPassRecorders()
        {
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            foreach (ProfilerRecorderHandle handle in handles)
            {
                ProfilerRecorderDescription marker = ProfilerRecorderHandle.GetDescription(handle);
                if (IsGpuPass(marker) && !_recorders.ContainsKey(marker.Name))
                {
                    Record(marker.Name);
                }
            }
        }

        public bool IsMeasuring => _recorders.Count > 0;

        public IEnumerable<KeyValuePair<string, double>> LastFrameMilliseconds()
        {
            foreach (KeyValuePair<string, ProfilerRecorder> pass in _recorders)
            {
                yield return new KeyValuePair<string, double>(pass.Key, Math.Max(0L, pass.Value.LastValue) * MillisecondsPerNanosecond);
            }
        }

        public void Dispose()
        {
            foreach (ProfilerRecorder recorder in _recorders.Values)
            {
                recorder.Dispose();
            }

            _recorders.Clear();
        }

        private static bool IsGpuPass(ProfilerRecorderDescription marker)
        {
            return (marker.Flags & MarkerFlags.SampleGPU) != 0 && marker.Category.Name == ProfilerCategory.Render.Name;
        }

        private void Record(string name)
        {
            var recorder = new ProfilerRecorder(ProfilerCategory.Render, name, LastFrameOnly, Options);
            if (recorder.Valid)
            {
                _recorders.Add(name, recorder);
                return;
            }

            recorder.Dispose();
        }
    }
}
