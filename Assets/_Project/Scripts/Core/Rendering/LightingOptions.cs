using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// The match's lighting while the player tunes it: starts from a preset, then every dial and the time of day change
    /// it at once. With a time of day set, the sun's brightness and colour and the fill are the daytime values that the
    /// hour dims and warms, so the order in which they are changed does not matter.
    /// </summary>
    public sealed class LightingOptions
    {
        public const string SavedLookName = "savedLook";
        private const float FullTurnDegrees = 360f;

        private readonly ILightingLookStore _store;
        private readonly DayCycle _dayCycle;
        private readonly IReadOnlyList<LightingPreset> _shippedPresets;
        private readonly Dictionary<LightingDial, float> _values = new Dictionary<LightingDial, float>();
        private LightingPreset _savedLook;
        private LightingPreset _basis;

        public LightingOptions(MatchLightingSettings settings, ILightingLookStore store, Random random)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            _store = store ?? throw new ArgumentNullException(nameof(store));
            _dayCycle = new DayCycle(settings.TimeOfDay);
            _shippedPresets = settings.Presets;
            _savedLook = _store.TryLoad(out LightingPreset saved) ? saved : null;
            StartFrom(_savedLook ?? settings.PresetFor(random));
        }

        public event Action Changed;

        /// <summary>The shipped presets, followed by the player's saved look if there is one.</summary>
        public IReadOnlyList<LightingPreset> Presets => HasSavedLook ? _shippedPresets.Append(_savedLook).ToList() : _shippedPresets;

        public bool HasSavedLook => _savedLook != null;

        /// <summary>The preset the current look started from.</summary>
        public string PresetName => _basis.Name;

        /// <summary>True once anything differs from the picked preset.</summary>
        public bool IsTuned { get; private set; }

        /// <summary>The hour from 0 up to 24; null while the sun stands where the preset or the sun dials put it.</summary>
        public float? Hour { get; private set; }

        public bool IsVolumetricFogEnabled { get; private set; }

        public bool AreCloudsEnabled { get; private set; }

        /// <summary>The look to light the match with now.</summary>
        public LightingPreset Current { get; private set; }

        public float ValueOf(LightingDial dial)
        {
            return _values[dial];
        }

        public void PickPreset(LightingPreset preset)
        {
            StartFrom(preset ?? throw new ArgumentNullException(nameof(preset)));
            Changed?.Invoke();
        }

        public void SetValue(LightingDial dial, float value)
        {
            _values[dial] = value;
            if (dial == LightingDial.SunHeight || dial == LightingDial.SunDirection)
            {
                Hour = null;
            }

            ApplyTuning();
        }

        public void SetHour(float hour)
        {
            SunLight sun = _dayCycle.SunAt(hour, DaytimeSun());
            Hour = hour;
            _values[LightingDial.SunHeight] = sun.PitchDegrees;
            _values[LightingDial.SunDirection] = sun.YawDegrees;
            ApplyTuning();
        }

        public void ToggleVolumetricFog()
        {
            IsVolumetricFogEnabled = !IsVolumetricFogEnabled;
            ApplyTuning();
        }

        public void ToggleClouds()
        {
            AreCloudsEnabled = !AreCloudsEnabled;
            ApplyTuning();
        }

        /// <summary>Keeps the current look; matches start with it until <see cref="ForgetSavedLook"/>.</summary>
        public void SaveLook()
        {
            LightingPreset look = Compose(SavedLookName);
            _store.Save(look);
            _savedLook = look;
            PickPreset(look);
        }

        /// <summary>Matches start with the preset from <c>Lighting.json</c> again; what is on screen stays.</summary>
        public void ForgetSavedLook()
        {
            _store.Forget();
            _savedLook = null;
            Changed?.Invoke();
        }

        private void StartFrom(LightingPreset preset)
        {
            _basis = preset;
            Hour = null;
            IsTuned = false;
            _values[LightingDial.SunHeight] = preset.Sun.PitchDegrees;
            _values[LightingDial.SunDirection] = ((preset.Sun.YawDegrees % FullTurnDegrees) + FullTurnDegrees) % FullTurnDegrees;
            _values[LightingDial.SunBrightness] = preset.Sun.IlluminanceLux;
            _values[LightingDial.SunTemperature] = preset.Sun.TemperatureKelvin;
            _values[LightingDial.ShadowSoftness] = preset.Sun.ShadowSoftness;
            _values[LightingDial.FillBrightness] = preset.Fill.IlluminanceLux;
            _values[LightingDial.Exposure] = preset.ExposureCompensationEv;
            _values[LightingDial.FogDistance] = preset.Atmosphere.FogMeanFreePathMetres;
            _values[LightingDial.OvercastSky] = preset.Atmosphere.OvercastSkyLux;
            _values[LightingDial.Saturation] = preset.Grade.SaturationPercent;
            _values[LightingDial.Contrast] = preset.Grade.ContrastPercent;
            _values[LightingDial.Warmth] = preset.Grade.WarmthPercent;
            _values[LightingDial.GoldenTint] = preset.Grade.GoldenTintPercent;
            IsVolumetricFogEnabled = preset.Atmosphere.IsVolumetricFogEnabled;
            AreCloudsEnabled = preset.Atmosphere.AreCloudsEnabled;
            Current = preset;
        }

        private void ApplyTuning()
        {
            IsTuned = true;
            Current = Compose(_basis.Name);
            Changed?.Invoke();
        }

        private LightingPreset Compose(string name)
        {
            SunLight sun = DaytimeSun();
            var fill = new FillLight(_values[LightingDial.FillBrightness], _basis.Fill.TemperatureKelvin);
            if (Hour.HasValue)
            {
                sun = _dayCycle.SunAt(Hour.Value, sun);
                fill = _dayCycle.FillAt(Hour.Value, fill);
            }

            return new LightingPreset(name, sun, fill, _values[LightingDial.Exposure])
                .WithAtmosphere(ComposeAtmosphere())
                .WithGrade(ComposeGrade())
                .WithEvening(_basis.Evening);
        }

        private ColorGrade ComposeGrade()
        {
            return new ColorGrade(_values[LightingDial.Saturation], _values[LightingDial.Contrast], _values[LightingDial.Warmth])
                .WithGoldenTint(_values[LightingDial.GoldenTint]);
        }

        private SunLight DaytimeSun()
        {
            return new SunLight(_values[LightingDial.SunHeight], _values[LightingDial.SunDirection], _values[LightingDial.SunTemperature], _values[LightingDial.SunBrightness])
                .WithShadowSoftness(_values[LightingDial.ShadowSoftness]);
        }

        private SkyAtmosphere ComposeAtmosphere()
        {
            float overcastSkyLux = _values[LightingDial.OvercastSky];
            SkyAtmosphere atmosphere = new SkyAtmosphere(_values[LightingDial.FogDistance])
                .WithOvercastSky(Hour.HasValue ? _dayCycle.OvercastSkyLuxAt(Hour.Value, overcastSkyLux) : overcastSkyLux);
            if (IsVolumetricFogEnabled)
            {
                atmosphere.WithVolumetricFog();
            }

            if (AreCloudsEnabled)
            {
                atmosphere.WithClouds();
            }

            return atmosphere;
        }
    }
}
