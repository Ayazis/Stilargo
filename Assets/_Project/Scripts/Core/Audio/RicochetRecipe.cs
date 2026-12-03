using System;

namespace Stilargo.Core.Audio
{
    /// <summary>A bullet glancing off stone: a short tick of grit and then a whine that falls in pitch.</summary>
    public sealed class RicochetRecipe : ISoundRecipe
    {
        private const float DurationSeconds = 0.45f;
        private const float WhineStartHertz = 2600f;
        private const float WhineEndHertz = 900f;
        private const float WhineTimeConstant = 0.14f;
        private const float TickCutoffHertz = 3000f;
        private const float TickTimeConstant = 0.008f;
        private const float Peak = 0.7f;

        private readonly int _seed;

        public RicochetRecipe(int seed)
        {
            _seed = seed;
        }

        public SoundChannel Channel => SoundChannel.Effects;

        public float[] Render(int sampleRate)
        {
            var random = new Random(_seed);
            var samples = new float[Signal.SampleCount(DurationSeconds, sampleRate)];
            float tickFactor = Signal.LowPassFactor(TickCutoffHertz, sampleRate);
            float tick = 0f;
            double phase = 0.0;
            for (int index = 0; index < samples.Length; index++)
            {
                float time = index / (float)sampleRate;
                tick += tickFactor * (Signal.Noise(random) - tick);
                float progress = time / DurationSeconds;
                float frequency = WhineStartHertz + ((WhineEndHertz - WhineStartHertz) * progress);
                phase += 2.0 * Math.PI * frequency / sampleRate;
                float whine = (float)Math.Sin(phase) * Signal.Decay(time, WhineTimeConstant);
                samples[index] = whine + (tick * Signal.Decay(time, TickTimeConstant));
            }

            return Signal.Normalise(samples, Peak);
        }
    }
}
