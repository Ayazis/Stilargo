using System;
using Stilargo.Core.Hud;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>worldLabels</c> section of <c>Hud.json</c>: how labels pinned to the world scale with camera distance.</summary>
    [Serializable]
    public sealed class HudWorldLabelsEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float fullSizeDistanceMetres = WorldLabelScale.DefaultReferenceDistanceMetres;
        [SerializeField] private float minScale = WorldLabelScale.DefaultMinScale;
        [SerializeField] private float maxScale = WorldLabelScale.DefaultMaxScale;

        public HudSettings ApplyTo(HudSettings settings)
        {
            return settings.WithWorldLabelScale(new WorldLabelScale(fullSizeDistanceMetres, minScale, maxScale));
        }
    }
}
