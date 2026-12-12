using System;
using Stilargo.Core.Hud;
using Stilargo.Core.Interiors.Layout;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// Plain placeholder materials (HDRP/Lit, one colour each) for the grey-box start house. Each part of the house
    /// asks for its material here, so authored PBR materials can replace them in one place later.
    /// </summary>
    public sealed class StartHouseMaterials
    {
        private const string LitShaderName = "HDRP/Lit";
        private const string BaseColorProperty = "_BaseColor";
        private const string SmoothnessProperty = "_Smoothness";
        private const float Smoothness = 0.25f;

        public StartHouseMaterials(StartHouseLook look)
        {
            if (look == null)
            {
                throw new ArgumentNullException(nameof(look));
            }

            Shader shader = Shader.Find(LitShaderName);
            if (shader == null)
            {
                throw new InvalidOperationException($"Shader '{LitShaderName}' not found; add it to Always Included Shaders in Graphics settings.");
            }

            Wall = Create(shader, "StartHouseWall", look.WallColor);
            Floor = Create(shader, "StartHouseFloor", look.FloorColor);
            Roof = Create(shader, "StartHouseRoof", look.RoofColor);
            Stairs = Create(shader, "StartHouseStairs", look.StairColor);
            LowFurniture = Create(shader, "StartHouseLowFurniture", look.LowFurnitureColor);
            TallFurniture = Create(shader, "StartHouseTallFurniture", look.TallFurnitureColor);
        }

        public Material Wall { get; }

        public Material Floor { get; }

        public Material Roof { get; }

        public Material Stairs { get; }

        public Material LowFurniture { get; }

        public Material TallFurniture { get; }

        private static Material Create(Shader shader, string name, HudColor color)
        {
            var material = new Material(shader) { name = name };
            material.SetColor(BaseColorProperty, new Color(color.R, color.G, color.B, color.A));
            material.SetFloat(SmoothnessProperty, Smoothness);
            return material;
        }
    }
}
