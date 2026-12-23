using System;
using Stilargo.Core.Interiors.Dressing;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>One prop in <c>RoomDressing.json</c>.</summary>
    [Serializable]
    public sealed class PropEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string id = string.Empty;
        [SerializeField] private float widthMetres;
        [SerializeField] private float depthMetres;
        [SerializeField] private float heightMetres;
        [SerializeField] private string place = nameof(PropPlace.Wall);
        [SerializeField] private bool isSolid;
        [SerializeField] private bool isStain;

        public PropSpec ToProp()
        {
            if (!Enum.TryParse(place, out PropPlace parsed) || !Enum.IsDefined(typeof(PropPlace), parsed))
            {
                throw new ArgumentException($"Prop '{id}' has place '{place}'; use one of {string.Join(", ", Enum.GetNames(typeof(PropPlace)))}.");
            }

            PropSpec prop = new PropSpec(id, widthMetres, depthMetres, heightMetres).At(parsed);
            prop = isSolid ? prop.Solid() : prop;
            return isStain ? prop.Stain() : prop;
        }
    }
}
