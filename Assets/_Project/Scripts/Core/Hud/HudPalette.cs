namespace Stilargo.Core.Hud
{
    /// <summary>
    /// Every HUD colour from <c>Hud.json</c>. The legend colours describe the world markers; keep them in step with the
    /// marker views (OwnerMarkerView, LastKnownMarkerView, NoisePulseView), which draw with their own colours.
    /// </summary>
    public sealed class HudPalette
    {
        public static readonly HudColor DefaultPanel = HudColor.Parse("#3E4433");
        public static readonly HudColor DefaultButton = HudColor.Parse("#3A3E32");
        public static readonly HudColor DefaultActiveButton = HudColor.Parse("#A07C44");
        public static readonly HudColor DefaultAttackButton = HudColor.Parse("#852A1E");
        public static readonly HudColor DefaultActionButton = HudColor.Parse("#6B572E");
        public static readonly HudColor DefaultText = HudColor.Parse("#F5EFD8");
        public static readonly HudColor DefaultMutedText = HudColor.Parse("#C9C4AF");
        public static readonly HudColor DefaultFriendly = HudColor.Parse("#79BAFB");
        public static readonly HudColor DefaultHostile = HudColor.Parse("#F06555");
        public static readonly HudColor DefaultRim = HudColor.Parse("#838273");
        public static readonly HudColor DefaultWell = HudColor.Parse("#10110FE0");
        public static readonly HudColor DefaultValue = HudColor.Parse("#EBC576");
        public static readonly HudColor DefaultOwnRing = new HudColor(0.2f, 0.45f, 0.9f, 1f);
        public static readonly HudColor DefaultRivalRing = new HudColor(0.85f, 0.2f, 0.15f, 1f);
        public static readonly HudColor DefaultLastKnownRing = new HudColor(0.7f, 0.7f, 0.7f, 1f);
        public static readonly HudColor DefaultSoundPulse = new HudColor(0.95f, 0.5f, 0.12f, 1f);
        public static readonly HudColor DefaultBackdrop = new HudColor(0f, 0f, 0f, 0.55f);

        public HudColor Panel { get; private set; } = DefaultPanel;

        public HudColor Button { get; private set; } = DefaultButton;

        /// <summary>A button whose option is currently chosen (stance, training skill, settings).</summary>
        public HudColor ActiveButton { get; private set; } = DefaultActiveButton;

        /// <summary>Something the soldier can do in the world: doors, drawers, items, takedowns, stairs.</summary>
        public HudColor ActionButton { get; private set; } = DefaultActionButton;

        public HudColor Text { get; private set; } = DefaultText;

        /// <summary>Secondary lines: headings, room lists, legend text.</summary>
        public HudColor MutedText { get; private set; } = DefaultMutedText;

        public HudColor OwnRing { get; private set; } = DefaultOwnRing;

        public HudColor RivalRing { get; private set; } = DefaultRivalRing;

        public HudColor LastKnownRing { get; private set; } = DefaultLastKnownRing;

        public HudColor SoundPulse { get; private set; } = DefaultSoundPulse;

        /// <summary>The dimmed screen behind the Esc menu.</summary>
        public HudColor Backdrop { get; private set; } = DefaultBackdrop;

        /// <summary>The command tray's weapon and strike buttons.</summary>
        public HudColor AttackButton { get; private set; } = DefaultAttackButton;

        /// <summary>Health, names and noise of the player's own soldiers.</summary>
        public HudColor Friendly { get; private set; } = DefaultFriendly;

        /// <summary>Health and alerts of anyone hostile.</summary>
        public HudColor Hostile { get; private set; } = DefaultHostile;

        /// <summary>The metal edge around plates and buttons.</summary>
        public HudColor Rim { get; private set; } = DefaultRim;

        /// <summary>The dark sunken face behind readouts, empty command slots and bars.</summary>
        public HudColor Well { get; private set; } = DefaultWell;

        /// <summary>Counts and icons in the readouts.</summary>
        public HudColor Value { get; private set; } = DefaultValue;

        public HudPalette WithAttackButtonColor(HudColor attackButton)
        {
            AttackButton = attackButton;
            return this;
        }

        public HudPalette WithActionButtonColor(HudColor actionButton)
        {
            ActionButton = actionButton;
            return this;
        }

        public HudPalette WithSideColors(HudColor friendly, HudColor hostile)
        {
            Friendly = friendly;
            Hostile = hostile;
            return this;
        }

        public HudPalette WithInstrumentColors(HudColor rim, HudColor well, HudColor value)
        {
            Rim = rim;
            Well = well;
            Value = value;
            return this;
        }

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
