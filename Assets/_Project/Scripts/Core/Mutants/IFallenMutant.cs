using System.Numerics;

namespace Stilargo.Core.Mutants
{
    /// <summary>A mutant that was stabbed or knocked out, as something that can be moved about.</summary>
    public interface IFallenMutant
    {
        Vector3 Position { get; }

        /// <summary>False once it stands again or its corpse is being cleared away.</summary>
        bool IsDown { get; }

        /// <summary>Knocked out rather than dead.</summary>
        bool IsUnconscious { get; }

        /// <summary>While true time stands still for it: it neither wakes nor passes away.</summary>
        bool HoldsCondition { set; }

        void MoveTo(Vector3 position);

        void Wake();

        /// <summary>Takes it out of sight for good.</summary>
        void Vanish();
    }
}
