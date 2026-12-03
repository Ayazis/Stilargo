using System;

namespace Stilargo.Core.Animation
{
    /// <summary>
    /// How far a shot's recoil is still pushed out: 1 right after the shot, easing back to 0 over the recovery time.
    /// The ease is quadratic so the kick snaps out and settles softly.
    /// </summary>
    public sealed class RecoilKick
    {
        private readonly float _recoverySeconds;
        private float _remainingSeconds;

        public RecoilKick(float recoverySeconds)
        {
            if (recoverySeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(recoverySeconds), "Recovery must take some time.");
            }

            _recoverySeconds = recoverySeconds;
        }

        /// <summary>0 at rest, 1 at the moment of the shot.</summary>
        public float Amount
        {
            get
            {
                float fraction = _remainingSeconds / _recoverySeconds;
                return fraction * fraction;
            }
        }

        public void Kick()
        {
            _remainingSeconds = _recoverySeconds;
        }

        public void Tick(float deltaSeconds)
        {
            _remainingSeconds = Math.Max(0f, _remainingSeconds - deltaSeconds);
        }
    }
}
