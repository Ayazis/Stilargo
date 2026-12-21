using System;
using Stilargo.Core.Hud;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// Where one interaction can be pointed at: the boxes around the visible parts of its model. Without a model it is
    /// a plain box and gets no outline.
    /// </summary>
    public sealed class InteractionSpot
    {
        private const float BothSides = 2f;

        private readonly Renderer[] _parts;
        private readonly Bounds _box;

        private InteractionSpot(IHouseInteraction interaction, GameObject look, Bounds box)
        {
            Interaction = interaction ?? throw new ArgumentNullException(nameof(interaction));
            Look = look;
            _box = box;
            _parts = look == null ? Array.Empty<Renderer>() : look.GetComponentsInChildren<Renderer>(true);
        }

        public IHouseInteraction Interaction { get; }

        /// <summary>What gets the outline; null without a model.</summary>
        public GameObject Look { get; }

        public static InteractionSpot OnModel(IHouseInteraction interaction, GameObject look)
        {
            return new InteractionSpot(interaction, look != null ? look : throw new ArgumentNullException(nameof(look)), default);
        }

        public static InteractionSpot InBox(IHouseInteraction interaction, Bounds box)
        {
            return new InteractionSpot(interaction, null, box);
        }

        /// <summary>Whether the ray meets the thing, or passes within <paramref name="paddingMetres"/> of it, and how far along.</summary>
        public bool TryHit(Ray ray, float paddingMetres, out float distance)
        {
            distance = float.PositiveInfinity;
            if (Look == null)
            {
                Measure(ray, _box, paddingMetres, ref distance);
            }

            foreach (Renderer part in _parts)
            {
                if (part != null && part.enabled && part.gameObject.activeInHierarchy)
                {
                    Measure(ray, part.bounds, paddingMetres, ref distance);
                }
            }

            return !float.IsPositiveInfinity(distance);
        }

        private static void Measure(Ray ray, Bounds bounds, float paddingMetres, ref float nearest)
        {
            bounds.Expand(paddingMetres * BothSides);
            if (bounds.IntersectRay(ray, out float distance))
            {
                nearest = Mathf.Min(nearest, distance);
            }
        }
    }
}
