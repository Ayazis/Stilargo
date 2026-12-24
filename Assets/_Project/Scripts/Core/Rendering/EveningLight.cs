using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// What makes a lighting preset an evening: a painted dusk sky, haze, a fixed exposure that keeps it dark, and the
    /// lamps, lit windows and lantern that light it. Without one a preset is daylight and all of these are off.
    /// </summary>
    public sealed class EveningLight
    {
        public const float DefaultExposureEv = 12f;
        public const float DefaultSkyNits = 12500f;
        public const float DefaultAmbientShare = 0.8f;
        public const float MinExposureEv = -5f;
        public const float MaxExposureEv = 20f;

        public EveningLight(float exposureEv, float skyNits, float ambientShare)
        {
            if (!(exposureEv >= MinExposureEv) || exposureEv > MaxExposureEv)
            {
                throw new ArgumentOutOfRangeException(nameof(exposureEv), exposureEv, $"Must be between {MinExposureEv} and {MaxExposureEv}.");
            }

            LightingPreset.RequireNonNegative(skyNits, nameof(skyNits));
            LightingPreset.RequireNonNegative(ambientShare, nameof(ambientShare));
            ExposureEv = exposureEv;
            SkyNits = skyNits;
            AmbientShare = ambientShare;
        }

        /// <summary>Fixed exposure (EV100); the automatic one would brighten an evening into a dull day.</summary>
        public float ExposureEv { get; }

        /// <summary>Brightness of the painted sky where its picture is 1.</summary>
        public float SkyNits { get; }

        /// <summary>How much of the sky's light reaches surfaces (1 = all of it).</summary>
        public float AmbientShare { get; }

        /// <summary>Colour and brightness of far haze; the preset's fog distance says how thick it is.</summary>
        public EveningHaze Haze { get; private set; } = EveningHaze.Default;

        /// <summary>Street and bridge lamps.</summary>
        public LampLight Lamps { get; private set; } = LampLight.Off;

        /// <summary>The light a soldier carries inside the start house.</summary>
        public LampLight Lantern { get; private set; } = LampLight.Off;

        /// <summary>What lights a dark house instead of the lantern, in a scenario with a flashlight.</summary>
        public FlashlightLight Flashlight { get; private set; } = FlashlightLight.Default;

        /// <summary>How dark a scenario makes the house.</summary>
        public HouseDarkness Darkness { get; private set; } = HouseDarkness.Default;

        /// <summary>Brightness of the lamps' own glass.</summary>
        public float BulbNits { get; private set; }

        /// <summary>Brightness of the windows that have a light on.</summary>
        public float WindowNits { get; private set; }

        /// <summary>Bloom, contact shade and darkened corners.</summary>
        public EveningFinish Finish { get; private set; } = EveningFinish.Default;

        public EveningLight WithHaze(EveningHaze haze)
        {
            Haze = haze ?? throw new ArgumentNullException(nameof(haze));
            return this;
        }

        public EveningLight WithLamps(LampLight lamps, LampLight lantern)
        {
            Lamps = lamps ?? throw new ArgumentNullException(nameof(lamps));
            Lantern = lantern ?? throw new ArgumentNullException(nameof(lantern));
            return this;
        }

        public EveningLight WithDarkHouse(FlashlightLight flashlight, HouseDarkness darkness)
        {
            Flashlight = flashlight ?? throw new ArgumentNullException(nameof(flashlight));
            Darkness = darkness ?? throw new ArgumentNullException(nameof(darkness));
            return this;
        }

        public EveningLight WithGlow(float bulbNits, float windowNits)
        {
            LightingPreset.RequireNonNegative(bulbNits, nameof(bulbNits));
            LightingPreset.RequireNonNegative(windowNits, nameof(windowNits));
            BulbNits = bulbNits;
            WindowNits = windowNits;
            return this;
        }

        public EveningLight WithFinish(EveningFinish finish)
        {
            Finish = finish ?? throw new ArgumentNullException(nameof(finish));
            return this;
        }
    }
}
