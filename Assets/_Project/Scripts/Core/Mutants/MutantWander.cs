using System;
using System.Numerics;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Mutants
{
    /// <summary>
    /// Picks where an idle mutant shambles next: a random point around its group's home,
    /// after pausing a while at each stop.
    /// </summary>
    public sealed class MutantWander
    {
        private const float FullTurnRadians = 2f * (float)Math.PI;

        private readonly MutantSettings _settings;
        private readonly IRandomSource _random;
        private Vector3 _centre;
        private Vector3? _post;
        private bool _returning;
        private float _pauseRemainingSeconds;

        public MutantWander(MutantSettings settings, IRandomSource random, Vector3 centre)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _centre = centre;
        }

        public Vector3 Centre => _centre;

        /// <summary>A house guard keeps two posts instead of drifting toward unseen soldiers.</summary>
        public MutantWander PatrolTo(Vector3 post)
        {
            _post = post;
            _pauseRemainingSeconds = _settings.WanderPauseSeconds;
            return this;
        }

        /// <summary>Moves the home a set distance towards <paramref name="point"/>, never past it.</summary>
        public void DriftHomeToward(Vector3 point)
        {
            if (_post.HasValue)
            {
                return;
            }

            Vector3 offset = new Vector3(point.X - _centre.X, 0f, point.Z - _centre.Z);
            float distance = offset.Length();
            if (distance <= 0f)
            {
                return;
            }

            float step = Math.Min(distance, _settings.HomeDriftMetres);
            _centre += offset / distance * step;
        }

        /// <summary>Call while the mutant stands idle; true once the pause is over and a new destination is chosen.</summary>
        public bool TryNextDestination(float deltaSeconds, out Vector3 destination)
        {
            if (!(deltaSeconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be a non-negative number.");
            }

            destination = _centre;
            _pauseRemainingSeconds = Math.Max(0f, _pauseRemainingSeconds - deltaSeconds);
            if (_pauseRemainingSeconds > 0f)
            {
                return false;
            }

            if (_post.HasValue)
            {
                destination = _returning ? _centre : _post.Value;
                _returning = !_returning;
            }
            else
            {
                destination = RandomPointAroundCentre();
            }

            _pauseRemainingSeconds = _settings.WanderPauseSeconds;
            return true;
        }

        private Vector3 RandomPointAroundCentre()
        {
            float angle = _random.NextFloat() * FullTurnRadians;
            // The square root spreads points evenly over the disc instead of bunching them at the centre.
            float distance = (float)Math.Sqrt(_random.NextFloat()) * _settings.WanderRadiusMetres;
            return new Vector3(
                _centre.X + (float)Math.Cos(angle) * distance,
                _centre.Y,
                _centre.Z + (float)Math.Sin(angle) * distance);
        }
    }
}
