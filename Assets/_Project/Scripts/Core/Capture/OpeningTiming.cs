using System;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Capture
{
    /// <summary>
    /// When things happen after a soldier starts on a container: first the hand arrives, then the drawer or doors
    /// move, and only once they are open are the finds reported. Seen, heard and read in that order.
    /// </summary>
    public sealed class OpeningTiming
    {
        private readonly StartHouseSettings _settings;

        public OpeningTiming(StartHouseSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public float HandReachSeconds => _settings.HandReachSeconds;

        /// <summary>When the drawer or doors start to move; a lock is worked first.</summary>
        public float PartsStartSeconds(OpeningKind opening)
        {
            bool hasLock = opening == OpeningKind.KeyUnlock || opening == OpeningKind.Forced;
            return HandReachSeconds + (hasLock ? _settings.UnlockSeconds : 0f);
        }

        /// <summary>When the finds can be seen. A pack has nothing to open.</summary>
        public float RevealSeconds(OpeningKind opening)
        {
            return opening == OpeningKind.Pack ? HandReachSeconds : PartsStartSeconds(opening) + _settings.OpenSeconds;
        }
    }
}
