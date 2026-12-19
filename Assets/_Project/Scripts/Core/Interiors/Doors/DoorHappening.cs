namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>Something that happened to a door worth hearing; steady battering is reported by the basher instead.</summary>
    public enum DoorHappening
    {
        Opened,
        Closed,
        Barricaded,
        BarricadeTornDown,
        BarricadeBattered,
        Broke
    }
}
