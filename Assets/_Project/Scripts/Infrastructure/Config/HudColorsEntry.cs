using System;
using Stilargo.Core.Hud;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>
    /// The <c>colors</c> section of <c>Hud.json</c>, as <c>#RRGGBB</c> or <c>#RRGGBBAA</c>. The ring and pulse colours
    /// only colour the legend; the world markers keep their own colours.
    /// </summary>
    [Serializable]
    public sealed class HudColorsEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string panel = "#14171ACC";
        [SerializeField] private string button = "#383D45";
        [SerializeField] private string activeButton = "#C79429";
        [SerializeField] private string text = "#EBEBE6";
        [SerializeField] private string mutedText = "#A6A8A8";
        [SerializeField] private string ownRing = "#3373E6";
        [SerializeField] private string rivalRing = "#D93326";
        [SerializeField] private string lastKnownRing = "#B3B3B3";
        [SerializeField] private string soundPulse = "#F2801F";
        [SerializeField] private string pauseBackdrop = "#0000008C";

        public HudPalette ToPalette()
        {
            return new HudPalette()
                .WithPanelColors(HudColor.Parse(panel), HudColor.Parse(button), HudColor.Parse(activeButton))
                .WithTextColors(HudColor.Parse(text), HudColor.Parse(mutedText))
                .WithOwnerRingColors(HudColor.Parse(ownRing), HudColor.Parse(rivalRing))
                .WithLegendColors(HudColor.Parse(lastKnownRing), HudColor.Parse(soundPulse))
                .WithBackdropColor(HudColor.Parse(pauseBackdrop));
        }
    }
}
