using System;

namespace Stilargo.Core.Capture
{
    /// <summary>The eased travel of a drawer or door, from 0 (closed) to 1 (open).</summary>
    public static class PartMotion
    {
        public static float Progress(float elapsedSeconds, float delaySeconds, float durationSeconds)
        {
            float linear = Math.Clamp((elapsedSeconds - delaySeconds) / durationSeconds, 0f, 1f);
            return linear * linear * (3f - (2f * linear));
        }
    }
}
