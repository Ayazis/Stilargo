using System.Numerics;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>One mutant against one kind of way in.</summary>
    public interface IBasher
    {
        bool IsBashing { get; }

        /// <summary>What is being bashed; only meaningful while <see cref="IsBashing"/>.</summary>
        DoorSpot TargetSpot { get; }

        /// <summary>Where the mutant was heading when it started bashing.</summary>
        Vector3 Goal { get; }

        void Tick(BasherState state, float seconds);
    }
}
