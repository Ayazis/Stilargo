using System;
using Stilargo.Core.Interiors;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>One entry of <c>templates</c> in <c>Interiors.json</c>; <c>key</c> is a house style, a landmark or Default.</summary>
    [Serializable]
    public sealed class InteriorTemplateEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string key = string.Empty;
        [SerializeField] private string[] groundRooms = Array.Empty<string>();
        [SerializeField] private string groundFill = RoomKind.DefaultId;
        [SerializeField] private string[] upperRooms = Array.Empty<string>();
        [SerializeField] private string upperFill = RoomKind.DefaultId;
        [SerializeField] private bool hasAttic;

        public InteriorTemplate ToTemplate()
        {
            InteriorTemplate template = new InteriorTemplate(key)
                .WithGround(new FloorPlan(groundRooms, groundFill))
                .WithUpper(new FloorPlan(upperRooms, upperFill));
            return hasAttic ? template.WithAttic() : template;
        }
    }
}
