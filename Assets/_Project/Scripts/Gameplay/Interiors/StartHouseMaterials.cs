using System;
using Stilargo.Core.Hud;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Gameplay.Rendering;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// Plain placeholder materials (HDRP/Lit, one colour each) for the grey-box start house. Each part of the house
    /// asks for its material here, so authored PBR materials can replace them in one place later.
    /// </summary>
    public sealed class StartHouseMaterials
    {
        private const float Smoothness = 0.25f;

        public StartHouseMaterials(StartHouseLook look)
        {
            if (look == null)
            {
                throw new ArgumentNullException(nameof(look));
            }

            Wall = Create("StartHouseWall", look.WallColor);
            Floor = Create("StartHouseFloor", look.FloorColor);
            Roof = Create("StartHouseRoof", look.RoofColor);
            Stairs = Create("StartHouseStairs", look.StairColor);
            LowFurniture = Create("StartHouseLowFurniture", look.LowFurnitureColor);
            TallFurniture = Create("StartHouseTallFurniture", look.TallFurnitureColor);
        }

        public Material Wall { get; }

        public Material Floor { get; }

        public Material Roof { get; }

        public Material Stairs { get; }

        public Material LowFurniture { get; }

        public Material TallFurniture { get; }

        private static Material Create(string name, HudColor color)
        {
            return LitMaterial.Create(name, new Color(color.R, color.G, color.B, color.A), Smoothness);
        }
    }
}
