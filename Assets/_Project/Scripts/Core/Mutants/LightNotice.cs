using System;
using System.Numerics;

namespace Stilargo.Core.Mutants
{
    /// <summary>
    /// One mutant's reaction to light: shone on for a moment, also in the back, it goes to look where the light comes
    /// from, as it does for a sound. One that is already after someone pays it no attention.
    /// </summary>
    public sealed class LightNotice
    {
        private readonly MutantMind _mind;
        private readonly LightSettings _settings;
        private float _litSeconds;

        public LightNotice(MutantMind mind, LightSettings settings)
        {
            _mind = mind ?? throw new ArgumentNullException(nameof(mind));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <param name="source">Where the light on it comes from; null while it is in the dark.</param>
        public void Tick(Vector3? source, float seconds)
        {
            if (!source.HasValue)
            {
                _litSeconds = Math.Max(0f, _litSeconds - seconds);
                return;
            }

            _litSeconds = Math.Min(_settings.NoticeSeconds, _litSeconds + seconds);
            if (_litSeconds >= _settings.NoticeSeconds)
            {
                _mind.Notice(source.Value);
            }
        }
    }
}
