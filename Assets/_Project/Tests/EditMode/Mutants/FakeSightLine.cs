using System.Numerics;
using Stilargo.Core.Mutants;

namespace Stilargo.Tests.EditMode.Mutants
{
    public sealed class FakeSightLine : ISightLine
    {
        public bool IsBlocked { get; set; }

        public bool IsClear(Vector3 from, Vector3 to)
        {
            return !IsBlocked;
        }

        public bool IsAudible(Vector3 from, Vector3 to)
        {
            return !IsBlocked;
        }
    }
}
