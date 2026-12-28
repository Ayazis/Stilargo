using System;
using System.Numerics;
using Stilargo.Core.City.CanalTown;

namespace Stilargo.Core.Boats
{
    /// <summary>A boat that rows people over the canal between two fixed landings. It stays where it was last used.</summary>
    public interface IBoat
    {
        /// <summary>Where the boat is now.</summary>
        Vector3 Place { get; }

        bool IsSailing { get; }

        CanalBank BankOf(Vector3 point);

        /// <summary>The bank the boat lies at, or the one it left while it is sailing.</summary>
        CanalBank Mooring { get; }

        /// <summary>Where people get in and out on that bank.</summary>
        Vector3 Landing(CanalBank bank);

        /// <summary>Where the numbered one of those taking the boat together waits, so that nobody stands in another's way.</summary>
        Vector3 WaitingPlace(CanalBank bank, int number);

        /// <summary>Takes someone along for as long as <paramref name="isComing"/> holds, and fetches them if it lies across.</summary>
        void OpenFor(Func<bool> isComing);
    }
}
