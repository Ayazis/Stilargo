using System;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>evening</c> part of a preset in <c>Lighting.json</c>; left out, the preset is daylight.</summary>
    [Serializable]
    public sealed class EveningLightEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool isOn;
        [SerializeField] private float exposureEv = EveningLight.DefaultExposureEv;
        [SerializeField] private float skyNits = EveningLight.DefaultSkyNits;
        [SerializeField] private float ambientShare = EveningLight.DefaultAmbientShare;
        [SerializeField] private float[] hazeColorLinear = { EveningHaze.DefaultColor.R, EveningHaze.DefaultColor.G, EveningHaze.DefaultColor.B };
        [SerializeField] private float hazeNits = EveningHaze.DefaultNits;
        [SerializeField] private float litAirMetres = EveningHaze.DefaultLitAirMetres;
        [SerializeField] private float litAirForwardScatter = EveningHaze.DefaultForwardScatter;
        [SerializeField] private float lampCandela;
        [SerializeField] private float lampRangeMetres = LampLight.DefaultRangeMetres;
        [SerializeField] private float lampTemperatureKelvin = LampLight.DefaultTemperatureKelvin;
        [SerializeField] private float lanternCandela;
        [SerializeField] private float lanternRangeMetres = LampLight.DefaultRangeMetres;
        [SerializeField] private float lanternTemperatureKelvin = LampLight.DefaultTemperatureKelvin;
        [SerializeField] private float flashlightCandela = FlashlightLight.DefaultCandela;
        [SerializeField] private float flashlightRangeMetres = FlashlightLight.DefaultRangeMetres;
        [SerializeField] private float flashlightTemperatureKelvin = FlashlightLight.DefaultTemperatureKelvin;
        [SerializeField] private float flashlightConeDegrees = FlashlightLight.DefaultConeDegrees;
        [SerializeField] private float flashlightInnerConeShare = FlashlightLight.DefaultInnerConeShare;
        [SerializeField] private float flashlightTiltDownDegrees = FlashlightLight.DefaultTiltDownDegrees;
        [SerializeField] private float flashlightLensNits = FlashlightLight.DefaultLensNits;
        [SerializeField] private float soldierGlowCandela = FlashlightLight.DefaultGlowCandela;
        [SerializeField] private float soldierGlowRangeMetres = FlashlightLight.DefaultGlowRangeMetres;
        [SerializeField] private float soldierGlowTemperatureKelvin = FlashlightLight.DefaultGlowTemperatureKelvin;
        [SerializeField] private float findGlowCandela = FlashlightLight.DefaultFindGlowCandela;
        [SerializeField] private float findGlowRangeMetres = FlashlightLight.DefaultFindGlowRangeMetres;
        [SerializeField] private float findGlowTemperatureKelvin = FlashlightLight.DefaultFindGlowTemperatureKelvin;
        [SerializeField] private float darkHouseAmbientShare = HouseDarkness.DefaultAmbientShare;
        [SerializeField] private float darkHouseWindowLightShare = HouseDarkness.DefaultWindowLightShare;
        [SerializeField] private float bulbNits;
        [SerializeField] private float windowNits;
        [SerializeField] private float bloom = EveningFinish.DefaultBloom;
        [SerializeField] private float contactShade = EveningFinish.DefaultContactShade;
        [SerializeField] private float vignette = EveningFinish.DefaultVignette;

        public static EveningLightEntry From(EveningLight evening)
        {
            if (evening == null)
            {
                return new EveningLightEntry();
            }

            LinearColor haze = evening.Haze.Color;
            return new EveningLightEntry
            {
                isOn = true,
                exposureEv = evening.ExposureEv,
                skyNits = evening.SkyNits,
                ambientShare = evening.AmbientShare,
                hazeColorLinear = new[] { haze.R, haze.G, haze.B },
                hazeNits = evening.Haze.Nits,
                litAirMetres = evening.Haze.LitAirMetres,
                litAirForwardScatter = evening.Haze.ForwardScatter,
                lampCandela = evening.Lamps.Candela,
                lampRangeMetres = evening.Lamps.RangeMetres,
                lampTemperatureKelvin = evening.Lamps.TemperatureKelvin,
                lanternCandela = evening.Lantern.Candela,
                lanternRangeMetres = evening.Lantern.RangeMetres,
                lanternTemperatureKelvin = evening.Lantern.TemperatureKelvin,
                flashlightCandela = evening.Flashlight.Beam.Lamp.Candela,
                flashlightRangeMetres = evening.Flashlight.Beam.Lamp.RangeMetres,
                flashlightTemperatureKelvin = evening.Flashlight.Beam.Lamp.TemperatureKelvin,
                flashlightConeDegrees = evening.Flashlight.Beam.ConeDegrees,
                flashlightInnerConeShare = evening.Flashlight.Beam.InnerConeShare,
                flashlightTiltDownDegrees = evening.Flashlight.TiltDownDegrees,
                flashlightLensNits = evening.Flashlight.LensNits,
                soldierGlowCandela = evening.Flashlight.SoldierGlow.Candela,
                soldierGlowRangeMetres = evening.Flashlight.SoldierGlow.RangeMetres,
                soldierGlowTemperatureKelvin = evening.Flashlight.SoldierGlow.TemperatureKelvin,
                findGlowCandela = evening.Flashlight.FindGlow.Candela,
                findGlowRangeMetres = evening.Flashlight.FindGlow.RangeMetres,
                findGlowTemperatureKelvin = evening.Flashlight.FindGlow.TemperatureKelvin,
                darkHouseAmbientShare = evening.Darkness.AmbientShare,
                darkHouseWindowLightShare = evening.Darkness.WindowLightShare,
                bulbNits = evening.BulbNits,
                windowNits = evening.WindowNits,
                bloom = evening.Finish.Bloom,
                contactShade = evening.Finish.ContactShade,
                vignette = evening.Finish.Vignette
            };
        }

        /// <summary>The evening light, or null for a daylight preset.</summary>
        public EveningLight ToEvening()
        {
            if (!isOn)
            {
                return null;
            }

            return new EveningLight(exposureEv, skyNits, ambientShare)
                .WithHaze(new EveningHaze(LinearColorArray.ToColor(hazeColorLinear, nameof(hazeColorLinear)), hazeNits)
                    .WithLitAir(litAirMetres, litAirForwardScatter))
                .WithLamps(
                    new LampLight(lampCandela, lampRangeMetres, lampTemperatureKelvin),
                    new LampLight(lanternCandela, lanternRangeMetres, lanternTemperatureKelvin))
                .WithDarkHouse(ToFlashlight(), new HouseDarkness(darkHouseAmbientShare, darkHouseWindowLightShare))
                .WithGlow(bulbNits, windowNits)
                .WithFinish(new EveningFinish(bloom, contactShade, vignette));
        }

        private FlashlightLight ToFlashlight()
        {
            var lamp = new LampLight(flashlightCandela, flashlightRangeMetres, flashlightTemperatureKelvin);
            var beam = new SpotBeam(lamp, flashlightConeDegrees, flashlightInnerConeShare);
            return new FlashlightLight(beam, flashlightTiltDownDegrees, flashlightLensNits)
                .WithSoldierGlow(new LampLight(soldierGlowCandela, soldierGlowRangeMetres, soldierGlowTemperatureKelvin))
                .WithFindGlow(new LampLight(findGlowCandela, findGlowRangeMetres, findGlowTemperatureKelvin));
        }
    }
}
