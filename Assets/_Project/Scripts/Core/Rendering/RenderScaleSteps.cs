namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// The render scales the graphics menu steps through, named like DLSS's and FSR's quality modes so players
    /// recognise them.
    /// </summary>
    public static class RenderScaleSteps
    {
        public const string CustomName = "Custom";

        private static readonly (float Percent, string Name)[] Steps =
        {
            (100f, "Native"),
            (77f, "Ultra quality"),
            (67f, "Quality"),
            (58f, "Balanced"),
            (50f, "Performance")
        };

        public static string NameOf(float percent)
        {
            foreach ((float stepPercent, string name) in Steps)
            {
                if (stepPercent == percent)
                {
                    return name;
                }
            }

            return CustomName;
        }

        /// <summary>The next lower step, wrapping round to full size; a value between steps goes to the next lower one.</summary>
        public static float After(float percent)
        {
            foreach ((float stepPercent, string _) in Steps)
            {
                if (stepPercent < percent)
                {
                    return stepPercent;
                }
            }

            return Steps[0].Percent;
        }
    }
}
