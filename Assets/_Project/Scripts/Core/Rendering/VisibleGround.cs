using System.Numerics;

namespace Stilargo.Core.Rendering
{
    /// <summary>How far into the view (along the camera's forward axis) the camera can see the ground.</summary>
    public static class VisibleGround
    {
        /// <summary>
        /// The deepest point where a screen-corner ray meets the ground plane at <paramref name="groundHeightMetres"/>;
        /// the visible ground is the area between those four points, so its deepest point is one of them. Infinite
        /// when a corner looks at or above the horizon, or the camera is not above the ground.
        /// </summary>
        public static float FarthestDepth(CameraView view, float groundHeightMetres)
        {
            float heightAboveGround = view.Position.Y - groundHeightMetres;
            if (!(heightAboveGround > 0f))
            {
                return float.PositiveInfinity;
            }

            float farthest = 0f;
            for (int i = 0; i < CameraView.CornerCount; i++)
            {
                Vector3 direction = view.CornerDirection(i);
                if (!(direction.Y < 0f))
                {
                    return float.PositiveInfinity;
                }

                Vector3 hit = view.Position + (direction * (heightAboveGround / -direction.Y));
                float depth = Vector3.Dot(hit - view.Position, view.Forward);
                if (depth > farthest)
                {
                    farthest = depth;
                }
            }

            return farthest;
        }
    }
}
