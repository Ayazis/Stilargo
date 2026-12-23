namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>One frame's movement of a peek, in degrees.</summary>
    public readonly struct PeekLook
    {
        public PeekLook(float turnDegrees, float tiltUpDegrees, float swivelDegrees)
        {
            TurnDegrees = turnDegrees;
            TiltUpDegrees = tiltUpDegrees;
            SwivelDegrees = swivelDegrees;
        }

        /// <summary>Moves the peek to the right as the screen shows it; negative to the left.</summary>
        public float TurnDegrees { get; }

        /// <summary>Tilts the camera up, to look further.</summary>
        public float TiltUpDegrees { get; }

        /// <summary>Turns the camera around the door, clockwise seen from above.</summary>
        public float SwivelDegrees { get; }
    }
}
