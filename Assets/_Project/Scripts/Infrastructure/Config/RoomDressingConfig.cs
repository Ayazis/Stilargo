using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Hud;
using Stilargo.Core.Interiors.Dressing;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>RoomDressing.json</c>: the start house's wall paint, props, litter and window light.</summary>
    [Serializable]
    public sealed class RoomDressingConfig
    {
        public const string FileName = "RoomDressing.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float passageMetres = RoomDressingSettings.DefaultPassageMetres;
        [SerializeField] private float litterPerWallMetre = RoomDressingSettings.DefaultLitterPerWallMetre;
        [SerializeField] private string plainPaintColor = RoomDressingSettings.DefaultPaintColor;
        [SerializeField] private float windowGlowNits = WindowGlow.DefaultLuminanceNits;
        [SerializeField] private float windowGlowRangeMetres = WindowGlow.DefaultRangeMetres;
        [SerializeField] private float windowGlowTemperatureKelvin = WindowGlow.DefaultTemperatureKelvin;
        [SerializeField] private PropEntry[] props = Array.Empty<PropEntry>();
        [SerializeField] private string[] litter = Array.Empty<string>();
        [SerializeField] private DressedRoomEntry[] rooms = Array.Empty<DressedRoomEntry>();

        public static RoomDressingSettings Load()
        {
            return ConfigFile.Read<RoomDressingConfig>(FileName).ToSettings();
        }

        public RoomDressingSettings ToSettings()
        {
            try
            {
                Dictionary<string, PropSpec> byId = props.Select(entry => entry.ToProp()).ToDictionary(prop => prop.Id);
                List<PropSpec> strewn = litter.Select(PropNamed).ToList();
                return new RoomDressingSettings(HudColor.Parse(plainPaintColor), rooms.Select(room => room.ToDressing(PropNamed, strewn)))
                    .WithDensity(passageMetres, litterPerWallMetre)
                    .WithWindowGlow(new WindowGlow(windowGlowNits, windowGlowRangeMetres, windowGlowTemperatureKelvin));

                PropSpec PropNamed(string id)
                {
                    return byId.TryGetValue(id, out PropSpec prop) ? prop : throw new ArgumentException($"There is no prop '{id}' in the props list.");
                }
            }
            catch (Exception exception) when (exception is ArgumentException || exception is FormatException)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
