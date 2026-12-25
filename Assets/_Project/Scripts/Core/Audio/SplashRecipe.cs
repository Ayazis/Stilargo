using System;

namespace Stilargo.Core.Audio
{
    /// <summary>Something small falling into water: a burst of spray, then a few bubbles whose pitch rises as they close.</summary>
    public sealed class SplashRecipe : ISoundRecipe
    {
        private const float DurationSeconds = 0.75f;
        private const float SprayCutoffHertz = 3200f;
        private const float SprayAttackSeconds = 0.012f;
        private const float SprayTimeConstant = 0.11f;
        private const float SprayShare = 0.7f;
        private const int Bubbles = 6;
        private const float FirstBubbleSeconds = 0.03f;
        private const float LastBubbleSeconds = 0.42f;
        private const float LowestBubbleHertz = 380f;
        private const float BubbleHertzRange = 520f;
        private const float BubbleRisePerSecond = 5f;
        private const float BubbleTimeConstant = 0.035f;
        private const float Peak = 0.75f;

        private readonly int _seed;

        public SplashRecipe(int seed)
        {
            _seed = seed;
        }

        public SoundChannel Channel => SoundChannel.Effects;

        public float[] Render(int sampleRate)
        {
            var random = new Random(_seed);
            var samples = new float[Signal.SampleCount(DurationSeconds, sampleRate)];
            AddSpray(samples, sampleRate, random);
            for (int bubble = 0; bubble < Bubbles; bubble++)
            {
                float share = (float)random.NextDouble();
                float start = FirstBubbleSeconds + ((LastBubbleSeconds - FirstBubbleSeconds) * share);
                AddBubble(samples, sampleRate, (start, LowestBubbleHertz + (BubbleHertzRange * (float)random.NextDouble())));
            }

            return Signal.Normalise(samples, Peak);
        }

        private static void AddSpray(float[] samples, int sampleRate, Random random)
        {
            float factor = Signal.LowPassFactor(SprayCutoffHertz, sampleRate);
            float spray = 0f;
            for (int index = 0; index < samples.Length; index++)
            {
                float time = index / (float)sampleRate;
                spray += factor * (Signal.Noise(random) - spray);
                samples[index] += spray * SprayShare * Math.Min(1f, time / SprayAttackSeconds) * Signal.Decay(time, SprayTimeConstant);
            }
        }

        private static void AddBubble(float[] samples, int sampleRate, (float StartSeconds, float Hertz) bubble)
        {
            for (int index = (int)(bubble.StartSeconds * sampleRate); index < samples.Length; index++)
            {
                float time = (index / (float)sampleRate) - bubble.StartSeconds;
                // The phase of a tone that climbs steadily is the integral of its pitch.
                float cycles = time * (1f + (BubbleRisePerSecond * time * 0.5f));
                samples[index] += Signal.Sine(bubble.Hertz, cycles) * Signal.Decay(time, BubbleTimeConstant);
            }
        }
    }
}
