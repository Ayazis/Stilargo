using System;
using System.Numerics;

namespace Stilargo.Core.Sound
{
    /// <summary>
    /// A point a sound spreads from in straight lines: its source, or the corner or shut door it last came past. Past a
    /// corner or door it has a heading, and the further it bends away from that, the more range it loses.
    /// </summary>
    public readonly struct SoundOrigin
    {
        private const float QuarterTurnRadians = MathF.PI / 2f;
        private const float NoDistanceMetres = 0.001f;

        /// <summary>A sound that spreads equally in every direction.</summary>
        public SoundOrigin(Vector3 position, SoundSample sample)
            : this(position, sample, Vector2.Zero)
        {
        }

        private SoundOrigin(Vector3 position, SoundSample sample, Vector2 heading)
        {
            Position = position;
            Sample = sample;
            Heading = heading;
        }

        public Vector3 Position { get; }

        public SoundSample Sample { get; }

        /// <summary>The way the sound was going when it got here, on the ground; zero where it spreads all round.</summary>
        public Vector2 Heading { get; }

        /// <summary>The sound going on from <paramref name="position"/>, still headed away from this origin.</summary>
        public SoundOrigin Continue(Vector3 position, SoundSample sample)
        {
            Vector2 offset = Flat(position - Position);
            float distance = offset.Length();
            return new SoundOrigin(position, sample, distance > NoDistanceMetres ? offset / distance : Heading);
        }

        /// <summary>The sound at a point in a straight line from here.</summary>
        public SoundSample At(Vector3 point, float cornerKeptFraction)
        {
            Vector2 offset = Flat(point - Position);
            float distance = offset.Length();
            float range = Sample.RangeLeftMetres;
            if (Heading != Vector2.Zero && distance > NoDistanceMetres)
            {
                float turn = MathF.Acos(Math.Clamp(Vector2.Dot(Heading, offset / distance), -1f, 1f));
                range *= MathF.Pow(cornerKeptFraction, turn / QuarterTurnRadians);
            }

            return new SoundSample(Sample.TravelledMetres + distance, range - distance);
        }

        private static Vector2 Flat(Vector3 vector)
        {
            return new Vector2(vector.X, vector.Z);
        }
    }
}
