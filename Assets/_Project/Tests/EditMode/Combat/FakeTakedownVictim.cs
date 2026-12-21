using System.Numerics;
using Stilargo.Core.Combat;

namespace Stilargo.Tests.EditMode.Combat
{
    public sealed class FakeTakedownVictim : ITakedownVictim
    {
        public FakeCombatTarget Body { get; } = new FakeCombatTarget(Vector3.Zero, 100f);

        public ICombatTarget Target => Body;

        public Vector3 Facing { get; set; }

        public float Health => Body.CurrentHealth;

        public bool IsUnaware { get; set; } = true;

        public float HeldSeconds { get; private set; }

        public bool IsTakenDown { get; private set; }

        public void Hold(float seconds)
        {
            HeldSeconds = seconds;
        }

        public void TakeDown()
        {
            IsTakenDown = true;
        }
    }
}
