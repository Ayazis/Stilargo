using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Sound
{
    /// <summary>Decides whether listeners hear a shot and how precisely they can place it.</summary>
    public sealed class NoiseHearing
    {
        private const float FullTurnRadians = 2f * MathF.PI;

        private readonly NoiseSettings _settings;
        private readonly IRandomSource _random;

        public NoiseHearing(NoiseSettings settings, IRandomSource random)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public bool TryHear(Vector3 shotPosition, IReadOnlyList<Vector3> listenerPositions, out HeardNoise noise)
        {
            if (listenerPositions == null)
            {
                throw new ArgumentNullException(nameof(listenerPositions));
            }

            noise = default;
            float nearest = NearestDistance(shotPosition, listenerPositions);
            if (nearest > _settings.HearingRadiusMetres)
            {
                return false;
            }

            float error = MathF.Max(_settings.MinErrorMetres, _settings.ErrorFractionOfDistance * nearest);
            noise = new HeardNoise(shotPosition + RandomGroundOffset(error), error);
            return true;
        }

        private static float NearestDistance(Vector3 shotPosition, IReadOnlyList<Vector3> listenerPositions)
        {
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < listenerPositions.Count; i++)
            {
                nearest = MathF.Min(nearest, GroundDistance.Between(shotPosition, listenerPositions[i]));
            }

            return nearest;
        }

        private Vector3 RandomGroundOffset(float maxRadius)
        {
            float angle = _random.NextFloat() * FullTurnRadians;
            // Square root keeps the offset uniformly spread over the disc instead of bunching at the centre.
            float radius = maxRadius * MathF.Sqrt(_random.NextFloat());
            return new Vector3(MathF.Cos(angle) * radius, 0f, MathF.Sin(angle) * radius);
        }
    }
}
