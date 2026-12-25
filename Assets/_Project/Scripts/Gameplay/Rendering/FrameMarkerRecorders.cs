using System;
using System.Collections.Generic;
using Unity.Profiling;
using Unity.Profiling.LowLevel;
using Unity.Profiling.LowLevel.Unsafe;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// Reads how long the last frame spent inside each of a set of profiler markers. Unity only measures these in
    /// development players (Stilargo → Build Performance Player); in a release player there is nothing to record.
    /// Every set holds the markers that have run so far, so create one once the game renders normally.
    /// </summary>
    public sealed class FrameMarkerRecorders : IDisposable
    {
        private const double MillisecondsPerNanosecond = 1e-6;
        private const int LastFrameOnly = 1;

        private const ProfilerRecorderOptions EverySampleOfTheFrame = ProfilerRecorderOptions.SumAllSamplesInFrame
            | ProfilerRecorderOptions.WrapAroundWhenCapacityReached
            | ProfilerRecorderOptions.StartImmediately;

        private readonly Dictionary<string, ProfilerRecorder> _recorders = new Dictionary<string, ProfilerRecorder>();

        private FrameMarkerRecorders(Func<ProfilerRecorderDescription, bool> isWanted, ProfilerRecorderOptions options)
        {
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            foreach (ProfilerRecorderHandle handle in handles)
            {
                ProfilerRecorderDescription marker = ProfilerRecorderHandle.GetDescription(handle);
                if (isWanted(marker) && !_recorders.ContainsKey(marker.Name))
                {
                    Record(marker, options);
                }
            }
        }

        public bool IsMeasuring => _recorders.Count > 0;

        /// <summary>What the graphics card spent on each of HDRP's render passes.</summary>
        public static FrameMarkerRecorders OfGpuPasses()
        {
            return new FrameMarkerRecorders(IsGpuPass, EverySampleOfTheFrame | ProfilerRecorderOptions.GpuRecorder);
        }

        /// <summary>What the calling thread (the main thread) spent in each marker.</summary>
        public static FrameMarkerRecorders OfThisThread()
        {
            return new FrameMarkerRecorders(IsCpuTime, EverySampleOfTheFrame | ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
        }

        public IEnumerable<KeyValuePair<string, double>> LastFrameMilliseconds()
        {
            foreach (KeyValuePair<string, ProfilerRecorder> marker in _recorders)
            {
                yield return new KeyValuePair<string, double>(marker.Key, Math.Max(0L, marker.Value.LastValue) * MillisecondsPerNanosecond);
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

        private static bool IsCpuTime(ProfilerRecorderDescription marker)
        {
            return marker.UnitType == ProfilerMarkerDataUnit.TimeNanoseconds && (marker.Flags & MarkerFlags.Counter) == 0;
        }

        private void Record(ProfilerRecorderDescription marker, ProfilerRecorderOptions options)
        {
            var recorder = new ProfilerRecorder(marker.Category, marker.Name, LastFrameOnly, options);
            if (recorder.Valid)
            {
                _recorders.Add(marker.Name, recorder);
                return;
            }

            recorder.Dispose();
        }
    }
}
