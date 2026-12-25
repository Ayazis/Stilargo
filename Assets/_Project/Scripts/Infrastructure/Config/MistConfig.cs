using System;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Mist.json</c>; see <see cref="MistSettings"/>.</summary>
    [Serializable]
    public sealed class MistConfig
    {
        public const string FileName = "Mist.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool isEnabled = true;
        [SerializeField] private float canalMeanFreePathMetres = MistSettings.DefaultCanalMeanFreePathMetres;
        [SerializeField] private float canalHeightMetres = MistSettings.DefaultCanalHeightMetres;
        [SerializeField] private float canalBankReachMetres = MistSettings.DefaultCanalBankReachMetres;
        [SerializeField] private float patchMetres = MistSettings.DefaultPatchMetres;
        [SerializeField] private float driftMetresPerSecond = MistSettings.DefaultDriftMetresPerSecond;
        [SerializeField] private float roomMeanFreePathMetres = MistSettings.DefaultRoomMeanFreePathMetres;
        [SerializeField] private float[] colorLinear = { MistSettings.DefaultColor.R, MistSettings.DefaultColor.G, MistSettings.DefaultColor.B };

        public static MistSettings Load()
        {
            return ConfigFile.Read<MistConfig>(FileName).ToSettings();
        }

        public MistSettings ToSettings()
        {
            try
            {
                return new MistSettings()
                    .Enabled(isEnabled)
                    .OverCanal(canalMeanFreePathMetres, canalHeightMetres, canalBankReachMetres)
                    .InPatches(patchMetres, driftMetresPerSecond)
                    .InRooms(roomMeanFreePathMetres)
                    .Coloured(LinearColorArray.ToColor(colorLinear, nameof(colorLinear)));
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
