using System.Numerics;

namespace Stilargo.Core.Combat
{
    /// <summary>Something a soldier can creep up on and kill silently while it hasn't noticed anyone.</summary>
    public interface ITakedownVictim
    {
        ICombatTarget Target { get; }

        /// <summary>The way it looks; only the half plane behind that is a blind spot.</summary>
        Vector3 Facing { get; }

        float Health { get; }

        bool IsUnaware { get; }

        /// <summary>Stands still while the blade comes in.</summary>
        void Hold(float seconds);

        /// <summary>The blade found its mark: it falls as one taken from behind.</summary>
        void TakeDown();
    }
}
