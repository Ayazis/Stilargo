using System;
using System.Collections.Generic;
using Stilargo.Core.Capture;

namespace Stilargo.Core.Hud
{
    /// <summary>Opens when a soldier takes a knife from a container: what it is and how the silent takedown works.</summary>
    public sealed class KnifeFoundNotice
    {
        public const string Title = "Field knife";
        public const string Description = "A worn blade with a leather grip. It cuts deeper than bare fists and never runs out of ammunition.";
        public const string TakedownTitle = "Silent takedown from behind";
        public const string TakedownWarning = "If the mutant turns round or becomes alert, the chance is lost.";
        public const string DismissLabel = "Got it";

        /// <summary>The takedown in the order the player does it.</summary>
        public static readonly IReadOnlyList<string> TakedownSteps = new[]
        {
            "Select the Knife, then crouch (Ctrl) or go prone (Z).",
            "Sneak up behind a mutant that hasn't noticed you.",
            "When Stab changes to Takedown, click it. The mutant dies without a sound."
        };

        public KnifeFoundNotice(HouseSearch search)
        {
            if (search == null)
            {
                throw new ArgumentNullException(nameof(search));
            }

            search.KnifeFound += () => SetOpen(true);
        }

        public event Action<bool> OpenChanged;

        public bool IsOpen { get; private set; }

        public void Dismiss()
        {
            SetOpen(false);
        }

        private void SetOpen(bool isOpen)
        {
            if (IsOpen == isOpen)
            {
                return;
            }

            IsOpen = isOpen;
            OpenChanged?.Invoke(isOpen);
        }
    }
}
