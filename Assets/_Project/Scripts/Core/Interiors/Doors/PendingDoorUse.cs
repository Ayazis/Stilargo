namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>Opening or closing a door, waiting for the soldier to walk up to it.</summary>
    internal readonly struct PendingDoorUse
    {
        public PendingDoorUse(Door door, bool isOpening, int ordersGiven)
        {
            Door = door;
            IsOpening = isOpening;
            OrdersGiven = ordersGiven;
        }

        public Door Door { get; }

        public bool IsOpening { get; }

        public int OrdersGiven { get; }
    }
}
