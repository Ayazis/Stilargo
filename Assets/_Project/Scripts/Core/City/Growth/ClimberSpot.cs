using Stilargo.Core.City.Remains;

namespace Stilargo.Core.City.Growth
{
    /// <summary>One climber on a wall: which model, where its foot is and its height relative to the model.</summary>
    public sealed class ClimberSpot
    {
        public ClimberSpot(ClimberPatch patch, GroundPose foot, float heightScale)
        {
            Patch = patch;
            Foot = foot;
            HeightScale = heightScale;
        }

        public ClimberPatch Patch { get; }

        /// <summary>On the wall's surface, on the ground or, for growth that hangs, at the eaves; the yaw is the way the wall faces.</summary>
        public GroundPose Foot { get; }

        public float HeightScale { get; }

        /// <summary>Whether it grows up from the ground instead of hanging from the eaves.</summary>
        public bool IsRooted => Foot.HeightMetres <= 0f;
    }
}
