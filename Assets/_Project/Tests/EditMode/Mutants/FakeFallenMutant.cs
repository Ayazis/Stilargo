using System.Numerics;
using Stilargo.Core.Mutants;

namespace Stilargo.Tests.EditMode.Mutants
{
    public sealed class FakeFallenMutant : IFallenMutant
    {
        public Vector3 Position { get; set; }

        public bool IsDown { get; set; } = true;

        public bool IsUnconscious { get; set; }

        public bool HoldsCondition { get; set; }

        public bool HasVanished { get; private set; }

        public void MoveTo(Vector3 position)
        {
            Position = position;
        }

        public void Wake()
        {
            IsDown = false;
            IsUnconscious = false;
        }

        public void Vanish()
        {
            HasVanished = true;
        }
    }
}
