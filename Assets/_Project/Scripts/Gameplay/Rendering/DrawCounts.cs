using System;
using Unity.Profiling;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// How much the last frame drew: what the main thread's render work grows with. Release players count these too.
    /// </summary>
    public sealed class DrawCounts : IDisposable
    {
        private const double PerMillion = 1e-6;

        private readonly ProfilerRecorder _draws = Count("Draw Calls Count");
        private readonly ProfilerRecorder _setPasses = Count("SetPass Calls Count");
        private readonly ProfilerRecorder _shadowCasters = Count("Shadow Casters Count");
        private readonly ProfilerRecorder _triangles = Count("Triangles Count");

        public string Describe()
        {
            return FormattableString.Invariant(
                $"draws {_draws.LastValue}, set-pass {_setPasses.LastValue}, shadow casters {_shadowCasters.LastValue}, triangles {_triangles.LastValue * PerMillion:0.0} M");
        }

        public void Dispose()
        {
            _draws.Dispose();
            _setPasses.Dispose();
            _shadowCasters.Dispose();
            _triangles.Dispose();
        }

        private static ProfilerRecorder Count(string counter)
        {
            return ProfilerRecorder.StartNew(ProfilerCategory.Render, counter);
        }
    }
}
