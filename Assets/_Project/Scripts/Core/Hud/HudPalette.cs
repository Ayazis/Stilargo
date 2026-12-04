namespace Stilargo.Core.Hud
{
    /// <summary>
    /// Every HUD colour from <c>Hud.json</c>. The legend colours describe the world markers; keep them in step with the
    /// marker views (OwnerMarkerView, LastKnownMarkerView, NoisePulseView), which draw with their own colours.
    /// </summary>
    public sealed class HudPalette
    {
        public static readonly HudColor DefaultPanel = new HudColor(0.08f, 0.09f, 0.10f, 0.8f);
        public static readonly HudColor DefaultButton = new HudColor(0.22f, 0.24f, 0.27f, 1f);
        public static readonly HudColor DefaultActiveButton = new HudColor(0.78f, 0.58f, 0.16f, 1f);
        public static readonly HudColor DefaultText = new HudColor(0.92f, 0.92f, 0.90f, 1f);
        public static readonly HudColor DefaultMutedText = new HudColor(0.65f, 0.66f, 0.66f, 1f);
        public static readonly HudColor DefaultOwnRing = new HudColor(0.2f, 0.45f, 0.9f, 1f);
        public static readonly HudColor DefaultRivalRing = new HudColor(0.85f, 0.2f, 0.15f, 1f);
        public static readonly HudColor DefaultLastKnownRing = new HudColor(0.7f, 0.7f, 0.7f, 1f);
        public static readonly HudColor DefaultSoundPulse = new HudColor(0.95f, 0.5f, 0.12f, 1f);
        public static readonly HudColor DefaultBackdrop = new HudColor(0f, 0f, 0f, 0.55f);

        public HudColor Panel { get; private set; } = DefaultPanel;

        public HudColor Button { get; private set; } = DefaultButton;

        /// <summary>A button whose option is currently chosen (stance, training skill, settings).</summary>
        public HudColor ActiveButton { get; private set; } = DefaultActiveButton;

        public HudColor Text { get; private set; } = DefaultText;

        /// <summary>Secondary lines: headings, room lists, legend text.</summary>
        public HudColor MutedText { get; private set; } = DefaultMutedText;

        public HudColor OwnRing { get; private set; } = DefaultOwnRing;

        public HudColor RivalRing { get; private set; } = DefaultRivalRing;

        public HudColor LastKnownRing { get; private set; } = DefaultLastKnownRing;

        public HudColor SoundPulse { get; private set; } = DefaultSoundPulse;

        /// <summary>The dimmed screen behind the Esc menu.</summary>
        public HudColor Backdrop { get; private set; } = DefaultBackdrop;

        public HudPalette WithPanelColors(HudColor panel, HudColor button, HudColor activeButton)
        {
            Panel = panel;
            Button = button;
            ActiveButton = activeButton;
            return this;
        }

        public HudPalette WithTextColors(HudColor text, HudColor mutedText)
        {
            Text = text;
            MutedText = mutedText;
            return this;
        }

        public HudPalette WithOwnerRingColors(HudColor own, HudColor rival)
        {
            OwnRing = own;
            RivalRing = rival;
            return this;
        }

        public HudPalette WithBackdropColor(HudColor backdrop)
        {
            Backdrop = backdrop;
            return this;
        }

        public HudPalette WithLegendColors(HudColor lastKnown, HudColor soundPulse)
        {
            LastKnownRing = lastKnown;
            SoundPulse = soundPulse;
            return this;
        }
    }
}
