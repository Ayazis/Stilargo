using System;

namespace Stilargo.Core.Hud
{
    /// <summary>One graphics menu slider over a fixed number of steps: its current label and value, and what moving it does.</summary>
    public sealed class GraphicsMenuSlider
    {
        private readonly Func<string> _label;
        private readonly Func<int> _step;

        public GraphicsMenuSlider(Func<string> label, int stepCount, Func<int> step, Action<int> setStep)
        {
            if (stepCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(stepCount), stepCount, "A slider needs at least one step.");
            }

            _label = label ?? throw new ArgumentNullException(nameof(label));
            _step = step ?? throw new ArgumentNullException(nameof(step));
            SetStep = setStep ?? throw new ArgumentNullException(nameof(setStep));
            StepCount = stepCount;
        }

        public string Label => _label();

        /// <summary>The number of positions; the slider runs from step 0 to StepCount - 1.</summary>
        public int StepCount { get; }

        public int Step => _step();

        public Action<int> SetStep { get; }
    }
}
