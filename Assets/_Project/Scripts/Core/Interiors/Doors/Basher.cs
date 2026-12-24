using System;
using System.Numerics;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// The rules of bashing something in: a hunting mutant that is stuck in front of it with its goal on the other side
    /// waits a moment and then hits it, loudly, until it gives or the mutant loses interest or walks away.
    /// </summary>
    public class Basher<TWayIn> : IBasher
        where TWayIn : class, IWayIn
    {
        private readonly DoorSettings _settings;
        private readonly Func<BasherState, TWayIn> _findTarget;
        private float _secondsToNoise;
        private float _secondsToFirstBlow;

        /// <param name="settings">How hard, how far and how loudly mutants bash.</param>
        /// <param name="findTarget">What a mutant in this state could bash from where it stands, or null.</param>
        public Basher(DoorSettings settings, Func<BasherState, TWayIn> findTarget)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _findTarget = findTarget ?? throw new ArgumentNullException(nameof(findTarget));
        }

        /// <summary>A blow that carries as far as <see cref="DoorSettings.BashNoiseMetres"/>, at most once per interval.</summary>
        public event Action<TWayIn> NoiseMade;

        /// <summary>What was bashed no longer stops anyone: it broke, or someone opened it.</summary>
        public event Action<TWayIn> Gave;

        /// <summary>What is being bashed, or null.</summary>
        public TWayIn Target { get; private set; }

        public Vector3 Goal { get; private set; }

        public bool IsBashing => Target != null;

        public DoorSpot TargetSpot => IsBashing ? Target.Spot : default;

        public void Tick(BasherState state, float seconds)
        {
            if (!(seconds >= 0f) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Must be zero or positive.");
            }

            if (Target == null)
            {
                TryStart(state);
                return;
            }

            if (!state.IsHunting || Target.Spot.GroundDistanceTo(state.Position) > _settings.BashReachMetres)
            {
                Target = null;
                return;
            }

            Bash(seconds);
        }

        private void TryStart(BasherState state)
        {
            if (!state.IsHunting || !state.IsStuck)
            {
                return;
            }

            TWayIn found = _findTarget(state);
            if (found == null || found.IsImpenetrable || found.Spot.SideOf(state.Goal) == found.Spot.SideOf(state.Position))
            {
                return;
            }

            Target = found;
            Goal = state.Goal;
            _secondsToNoise = 0f;
            _secondsToFirstBlow = _settings.BashDelaySeconds;
        }

        private void Bash(float seconds)
        {
            TWayIn target = Target;
            if (target.KeepsMutantsOut && _secondsToFirstBlow > 0f)
            {
                _secondsToFirstBlow -= seconds;
                return;
            }

            if (target.KeepsMutantsOut)
            {
                if (_secondsToNoise <= 0f)
                {
                    _secondsToNoise += _settings.BashNoiseIntervalSeconds;
                    NoiseMade?.Invoke(target);
                }

                _secondsToNoise -= seconds;
                target.Bash(_settings.BashDamagePerSecond * seconds);
            }

            if (!target.KeepsMutantsOut)
            {
                Target = null;
                Gave?.Invoke(target);
            }
        }
    }
}
