namespace Stilargo.Core.Garrison
{
    /// <summary>Where a unit sits in a building; no slot while it is outside.</summary>
    public interface IGarrisonSeat
    {
        /// <summary>Null while the unit is not garrisoned.</summary>
        GarrisonSlot CurrentSlot { get; }
    }
}
