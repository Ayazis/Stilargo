using System;
using System.Collections.Generic;
using Stilargo.Core.Audio;
using UnityEngine;

namespace Stilargo.Gameplay.Audio
{
    /// <summary>The <see cref="DistanceRolloff"/> gains as Unity custom rolloff curves, built once.</summary>
    public sealed class RolloffCurves
    {
        public RolloffCurves(DistanceRolloff rolloff)
        {
            if (rolloff == null)
            {
                throw new ArgumentNullException(nameof(rolloff));
            }

            MaxDistanceMetres = rolloff.MaxDistanceMetres;
            SingleLayer = ToCurve(rolloff.Sample(rolloff.SingleLayerGain));
            CloseLayer = ToCurve(rolloff.Sample(rolloff.CloseLayerGain));
            DistantLayer = ToCurve(rolloff.Sample(rolloff.DistantLayerGain));
        }

        public float MaxDistanceMetres { get; }

        public AnimationCurve SingleLayer { get; }

        public AnimationCurve CloseLayer { get; }

        public AnimationCurve DistantLayer { get; }

        private static AnimationCurve ToCurve(IReadOnlyList<System.Numerics.Vector2> points)
        {
            var keys = new Keyframe[points.Count];
            for (int index = 0; index < points.Count; index++)
            {
                keys[index] = new Keyframe(points[index].X, points[index].Y);
            }

            var curve = new AnimationCurve(keys);
            for (int index = 0; index < keys.Length; index++)
            {
                curve.SmoothTangents(index, 0f);
            }

            return curve;
        }
    }
}
