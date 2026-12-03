using System;

namespace Stilargo.Core.Audio
{
    /// <summary>
    /// A beast's throaty growl: a low, rough tone with a fast flutter. A longer, louder-starting growl serves as an
    /// attack snarl.
    /// </summary>
    public sealed class GrowlRecipe : ISoundRecipe
    {
        private const float FlutterHertz = 28f;
        private const float FlutterDepth = 0.6f;
        private const float RoughCutoffHertz = 600f;
        private const float RoughLevel = 0.8f;
        private const float AttackSeconds = 0.05f;
        private const float Peak = 0.8f;

        private readonly float _toneHertz;
        private readonly float _durationSeconds;
        private readonly int _seed;

        public GrowlRecipe(float toneHertz, float durationSeconds, int seed)
        {
            if (!(toneHertz > 0f) || float.IsInfinity(toneHertz))
            {
                throw new ArgumentOutOfRangeException(nameof(toneHertz), toneHertz, "Tone must be a positive frequency.");
            }

            if (!(durationSeconds > 0f) || float.IsInfinity(durationSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(durationSeconds), durationSeconds, "Duration must be a positive number.");
            }

            _toneHertz = toneHertz;
            _durationSeconds = durationSeconds;
            _seed = seed;
        }

        public SoundChannel Channel => SoundChannel.Effects;

        public float[] Render(int sampleRate)
        {
            var random = new Random(_seed);
            var samples = new float[Signal.SampleCount(_durationSeconds, sampleRate)];
            float roughFactor = Signal.LowPassFactor(RoughCutoffHertz, sampleRate);
            float rough = 0f;
            for (int index = 0; index < samples.Length; index++)
            {
                float time = index / (float)sampleRate;
                rough += roughFactor * (Signal.Noise(random) - rough);
                float flutter = 1f - (FlutterDepth * (0.5f + (0.5f * Signal.Sine(FlutterHertz, time))));
                float tone = Signal.Sine(_toneHertz, time) + (Signal.Sine(_toneHertz * 2f, time) * 0.5f);
                float envelope = Math.Min(1f, time / AttackSeconds) * (1f - (time / _durationSeconds));
                samples[index] = (tone + (rough * RoughLevel)) * flutter * envelope;
            }

            return Signal.Normalise(samples, Peak);
        }
    }
}
