using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>The thin slab of bare earth a farmed field is surfaced with; other ground is drawn by <see cref="WornGround"/>.</summary>
    internal static class GroundCover
    {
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
