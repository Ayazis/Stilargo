using System;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>
    /// The rules for looking into a house from the RTS camera: which floor someone is on, and which outer walls face
    /// the camera (those are cut down so the floor can be seen, like a doll's house with its front taken off).
    /// </summary>
    public static class CutawayView
    {
        private const float DegreesToRadians = MathF.PI / 180f;

        // People stand a little above a floor's surface; this keeps rounding from putting them on the floor below.
        private const float StandingToleranceMetres = 0.25f;

        /// <summary>The floor index for a height above the house's ground floor, clamped to the house's floors.</summary>
        public static int FloorAt(float heightAboveGroundFloor, float storeyHeightMetres, int floorCount)
        {
            if (!(storeyHeightMetres > 0f) || floorCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(storeyHeightMetres), "Storey height must be positive and the house must have a floor.");
            }

            int floor = (int)MathF.Floor((heightAboveGroundFloor + StandingToleranceMetres) / storeyHeightMetres);
            return Math.Clamp(floor, 0, floorCount - 1);
        }

        /// <summary>
        /// True when <paramref name="floor"/> is hidden because a lower one is viewed. A negative
        /// <paramref name="viewedFloor"/> means the house is shown whole.
        /// </summary>
        public static bool IsCutAway(int floor, int viewedFloor)
        {
            return viewedFloor >= 0 && floor > viewedFloor;
        }

        /// <summary>
        /// True when an outer wall facing <paramref name="outward"/> is turned towards a camera with the given yaw
        /// (0 looks north, 90 east), so it would hide the room behind it.
        /// </summary>
        public static bool FacesCamera(Facing outward, float cameraYawDegrees)
        {
            float yaw = cameraYawDegrees * DegreesToRadians;
            float lookX = MathF.Sin(yaw);
            float lookY = MathF.Cos(yaw);
            (float x, float y) = outward switch
            {
                Facing.North => (0f, 1f),
                Facing.East => (1f, 0f),
                Facing.South => (0f, -1f),
                _ => (-1f, 0f),
            };
            return (x * lookX) + (y * lookY) < 0f;
        }
    }
}
