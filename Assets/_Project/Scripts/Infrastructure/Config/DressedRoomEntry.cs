using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Hud;
using Stilargo.Core.Interiors.Dressing;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>One kind of room in <c>RoomDressing.json</c>.</summary>
    [Serializable]
    public sealed class DressedRoomEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string kind = string.Empty;
        [SerializeField] private string paintColor = RoomDressingSettings.DefaultPaintColor;
        [SerializeField] private string[] props = Array.Empty<string>();

        public RoomDressing ToDressing(Func<string, PropSpec> propNamed, IEnumerable<PropSpec> litter)
        {
            return new RoomDressing(kind, HudColor.Parse(paintColor))
                .WithProps(props.Select(propNamed))
                .WithLitter(litter);
        }
    }
}
