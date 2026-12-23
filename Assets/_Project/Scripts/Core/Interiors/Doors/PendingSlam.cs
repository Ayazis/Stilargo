namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>A slam waiting for the soldier to get through the door.</summary>
    internal readonly struct PendingSlam
    {
        public PendingSlam(Door door, float farSide, int ordersGiven)
        {
            Door = door;
            FarSide = farSide;
            OrdersGiven = ordersGiven;
        }

        public Door Door { get; }

        public float FarSide { get; }

        public int OrdersGiven { get; }
    }
}
