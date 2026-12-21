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
        [SerializeField] private string panel = "#3E4433";
        [SerializeField] private string button = "#3A3E32";
        [SerializeField] private string activeButton = "#A07C44";
        [SerializeField] private string attackButton = "#852A1E";
        [SerializeField] private string actionButton = "#6B572E";
        [SerializeField] private string text = "#F5EFD8";
        [SerializeField] private string mutedText = "#C9C4AF";
        [SerializeField] private string friendly = "#79BAFB";
        [SerializeField] private string hostile = "#F06555";
        [SerializeField] private string rim = "#838273";
        [SerializeField] private string well = "#10110FE0";
        [SerializeField] private string value = "#EBC576";
        [SerializeField] private string ownRing = "#3373E6";
        [SerializeField] private string rivalRing = "#D93326";
        [SerializeField] private string lastKnownRing = "#B3B3B3";
        [SerializeField] private string soundPulse = "#F2801F";
        [SerializeField] private string pauseBackdrop = "#0000008C";

        public HudPalette ToPalette()
        {
            return new HudPalette()
                .WithPanelColors(HudColor.Parse(panel), HudColor.Parse(button), HudColor.Parse(activeButton))
                .WithAttackButtonColor(HudColor.Parse(attackButton))
                .WithActionButtonColor(HudColor.Parse(actionButton))
                .WithSideColors(HudColor.Parse(friendly), HudColor.Parse(hostile))
                .WithInstrumentColors(HudColor.Parse(rim), HudColor.Parse(well), HudColor.Parse(value))
                .WithTextColors(HudColor.Parse(text), HudColor.Parse(mutedText))
                .WithOwnerRingColors(HudColor.Parse(ownRing), HudColor.Parse(rivalRing))
                .WithLegendColors(HudColor.Parse(lastKnownRing), HudColor.Parse(soundPulse))
                .WithBackdropColor(HudColor.Parse(pauseBackdrop));
        }
    }
}
