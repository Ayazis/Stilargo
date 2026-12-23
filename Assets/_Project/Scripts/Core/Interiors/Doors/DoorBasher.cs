using System;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// One mutant against the doors. Mutants can't work a handle, so a hunting mutant that is stuck at a shut door
    /// with its goal on the other side bashes it, loudly, until it gives or the mutant loses interest or walks away.
    /// </summary>
    public sealed class DoorBasher
    {
        private readonly HouseDoors _doors;
        private float _secondsToNoise;
        private float _secondsToFirstBlow;

        public DoorBasher(HouseDoors doors)
        {
            _doors = doors ?? throw new ArgumentNullException(nameof(doors));
        }

        /// <summary>A blow that carries as far as <see cref="DoorSettings.BashNoiseMetres"/>, at most once per interval.</summary>
        public event Action<Door> NoiseMade;

        /// <summary>The bashed door no longer stops anyone: it broke, or someone opened it.</summary>
        public event Action<Door> Gave;

        /// <summary>The door being bashed, or null.</summary>
        public Door Target { get; private set; }

        /// <summary>Where the mutant was heading when it started bashing.</summary>
        public System.Numerics.Vector3 Goal { get; private set; }

        public bool IsBashing => Target != null;

        private DoorSettings Settings => _doors.Settings;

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

            if (!state.IsHunting || Target.Spot.GroundDistanceTo(state.Position) > Settings.BashReachMetres)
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

            Door door = _doors.NearestShut(state.Position, state.Floor, Settings.BashReachMetres);
            if (door == null || door.IsImpenetrable || door.Spot.SideOf(state.Goal) == door.Spot.SideOf(state.Position))
            {
                return;
            }

            Target = door;
            Goal = state.Goal;
            _secondsToNoise = 0f;
            _secondsToFirstBlow = Settings.BashDelaySeconds;
        }

        private void Bash(float seconds)
        {
            Door door = Target;
            if (door.IsShut && _secondsToFirstBlow > 0f)
            {
                _secondsToFirstBlow -= seconds;
                return;
            }

            if (door.IsShut)
            {
                if (_secondsToNoise <= 0f)
                {
                    _secondsToNoise += Settings.BashNoiseIntervalSeconds;
                    NoiseMade?.Invoke(door);
                }

                _secondsToNoise -= seconds;
                door.Bash(Settings.BashDamagePerSecond * seconds);
            }

            if (!door.IsShut)
            {
                Target = null;
                Gave?.Invoke(door);
            }
        }
    }
}
