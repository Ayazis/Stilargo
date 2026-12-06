using System;
using System.Collections.Generic;
using Stilargo.Core.City;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>
    /// One entry of <c>BuildingVariation.json</c> → <c>slots</c>. JsonUtility cannot read nested arrays, so the tints
    /// are a flat list of linear r, g, b triples.
    /// </summary>
    [Serializable]
    public sealed class TintSlotEntry
    {
        private const int ChannelCount = 3;

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string materialPrefix = string.Empty;
        [SerializeField] private float[] tintsLinearRgb = Array.Empty<float>();

        public TintSlot ToSlot()
        {
            if (tintsLinearRgb == null || tintsLinearRgb.Length % ChannelCount != 0)
            {
                throw new ArgumentException($"Slot '{materialPrefix}': 'tintsLinearRgb' must hold r, g, b triples (a multiple of three numbers).");
            }

            var tints = new List<LinearColor>();
            for (int i = 0; i < tintsLinearRgb.Length; i += ChannelCount)
            {
                tints.Add(new LinearColor(tintsLinearRgb[i], tintsLinearRgb[i + 1], tintsLinearRgb[i + 2]));
            }

            return new TintSlot(materialPrefix, tints);
        }
    }
}
