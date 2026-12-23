using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// The split toning made for golden hour: highlights gently warm, shadows toward sky blue. Neutral grey is no tint,
    /// so a weaker tint lies closer to grey.
    /// </summary>
    public static class GoldenTint
    {
        private static readonly Color Neutral = new Color(0.5f, 0.5f, 0.5f);
        private static readonly Color FullShadows = new Color(0.46f, 0.49f, 0.54f);
        private static readonly Color FullHighlights = new Color(0.54f, 0.51f, 0.47f);

        /// <param name="toning">The volume component to set.</param>
        /// <param name="share">0 is neutral, 1 the full tint.</param>
        public static void Apply(SplitToning toning, float share)
        {
            toning.shadows.Override(Color.Lerp(Neutral, FullShadows, share));
            toning.highlights.Override(Color.Lerp(Neutral, FullHighlights, share));
        }
    }
}
