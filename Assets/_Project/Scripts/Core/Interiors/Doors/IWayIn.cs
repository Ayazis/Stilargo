namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>An opening in a wall that keeps mutants out until they bash it in: a shut door or a window.</summary>
    public interface IWayIn
    {
        DoorSpot Spot { get; }

        /// <summary>False once nothing is in the way any more.</summary>
        bool KeepsMutantsOut { get; }

        bool IsBarricaded { get; }

        /// <summary>True behind a barricade that mutants can't break.</summary>
        bool IsImpenetrable { get; }

        void Bash(float damage);
    }
}
