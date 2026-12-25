namespace Stilargo.Core.City.Remains
{
    /// <summary>One piece of remains: a model at a point on the ground in metres, turned to a compass yaw.</summary>
    public readonly struct RemainsSpot
    {
        public RemainsSpot(RemainsGroup group, string model, GroundPose pose)
        {
            Group = group;
            Model = model;
            Pose = pose;
        }

        public RemainsGroup Group { get; }

        public string Model { get; }

        public GroundPose Pose { get; }
    }
}
