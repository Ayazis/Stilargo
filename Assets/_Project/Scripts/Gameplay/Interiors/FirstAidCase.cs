using Stilargo.Gameplay.Rendering;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>A white case with a green cross on its lid, big enough to spot from the high camera. A stand-in for a real model.</summary>
    internal static class FirstAidCase
    {
        private const float WidthMetres = 0.46f;
        private const float HeightMetres = 0.16f;
        private const float DepthMetres = 0.32f;
        private const float CrossLengthMetres = 0.24f;
        private const float CrossBarMetres = 0.08f;
        private const float CrossThicknessMetres = 0.01f;
        private const float Smoothness = 0.35f;
        private const float Half = 0.5f;

        private static readonly Color White = new Color(0.86f, 0.86f, 0.83f);
        private static readonly Color Green = new Color(0.05f, 0.42f, 0.16f);

        /// <summary>Stands on <paramref name="point"/>.</summary>
        public static GameObject Create(Transform parent, Vector3 point, Quaternion rotation)
        {
            var holder = new GameObject("First-aid case");
            holder.transform.SetParent(parent, false);
            holder.transform.SetPositionAndRotation(point, rotation);
            Material shell = LitMaterial.Create("First-aid case", White, Smoothness);
            Material cross = LitMaterial.Create("First-aid cross", Green, Smoothness);
            Vector3 lid = Vector3.up * (HeightMetres + (CrossThicknessMetres * Half));
            GreyBox.Create("Case", holder.transform, Vector3.up * (HeightMetres * Half), new Vector3(WidthMetres, HeightMetres, DepthMetres), shell);
            GreyBox.Create("Cross bar", holder.transform, lid, new Vector3(CrossLengthMetres, CrossThicknessMetres, CrossBarMetres), cross);
            GreyBox.Create("Cross post", holder.transform, lid, new Vector3(CrossBarMetres, CrossThicknessMetres, CrossLengthMetres), cross);
            return holder;
        }
    }
}
