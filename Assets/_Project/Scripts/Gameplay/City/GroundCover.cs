using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>The thin slab of lawn, gravel, paving or earth that open ground is surfaced with.</summary>
    internal static class GroundCover
    {
        /// <summary>How tall the lawn of a meadow or orchard stands on the ground.</summary>
        public const float GrassHeightMetres = 0.04f;

        private const float Half = 0.5f;

        public static GameObject Lay(PropFactory props, PlotFrame frame, float height, Material material)
        {
            var ground = new GroundRect(frame.West, frame.South, frame.West + frame.Width, frame.South + frame.Depth);
            return Lay(props, ground, height, material);
        }

        public static GameObject Lay(PropFactory props, GroundRect ground, float height, Material material)
        {
            var centre = new Vector3(ground.CentreX, height * Half, ground.CentreZ);
            return PropFactory.IgnoredByNavigation(props.Box(centre, new Vector3(ground.Width, height, ground.Depth), material));
        }
    }
}
