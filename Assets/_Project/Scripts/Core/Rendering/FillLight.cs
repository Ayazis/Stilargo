namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// The shadowless fill light of a <see cref="LightingPreset"/>, lighting walls that face away from the sun. With
    /// SSGI and reflection probes doing the bounce it is usually off (0 lux).
    /// </summary>
    public sealed class FillLight
    {
        public static readonly FillLight Off = new FillLight(0f, LightingPreset.MinTemperatureKelvin);

        public FillLight(float illuminanceLux, float temperatureKelvin)
        {
            LightingPreset.RequireNonNegative(illuminanceLux, nameof(illuminanceLux));
            LightingPreset.RequireTemperature(temperatureKelvin, nameof(temperatureKelvin));
            IlluminanceLux = illuminanceLux;
            TemperatureKelvin = temperatureKelvin;
        }

        public float IlluminanceLux { get; }

        public float TemperatureKelvin { get; }

        public bool IsOn => IlluminanceLux > 0f;
    }
}
