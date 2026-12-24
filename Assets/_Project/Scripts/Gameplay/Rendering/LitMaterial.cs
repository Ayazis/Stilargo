using System;
using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>Plain one-colour HDRP materials for things built in code.</summary>
    internal static class LitMaterial
    {
        private const string ShaderName = "HDRP/Lit";
        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");
        private static readonly int Smoothness = Shader.PropertyToID("_Smoothness");

        public static Material Create(string name, Color colour, float smoothness)
        {
            Shader shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                throw new InvalidOperationException($"Shader '{ShaderName}' not found; add it to Always Included Shaders in Graphics settings.");
            }

            var material = new Material(shader) { name = name };
            material.SetColor(BaseColour, colour);
            material.SetFloat(Smoothness, smoothness);
            return material;
        }
    }
}
