using System;
using System.Numerics;
using Stilargo.Core.Interiors.BreakIns;

namespace Stilargo.Tests.EditMode.Interiors.BreakIns
{
    /// <summary>The way through a window of <see cref="WindowTestKit"/>, whose house lies north of z 0.</summary>
    public sealed class FakeWindowPassage : IWindowPassage
    {
        private readonly HouseWindow _window;
        private Func<bool> _isComing;

        public FakeWindowPassage(HouseWindow window)
        {
            _window = window;
        }

        public bool IsOpen => _isComing != null && _isComing();

        public bool IsInside(Vector3 point)
        {
            return point.Z > 0f;
        }

        public Vector3 Landing(bool isInside)
        {
            return _window.Spot.Centre + (Vector3.UnitZ * (isInside ? 1f : -1f));
        }

        public void OpenFor(Func<bool> isComing)
        {
            _isComing = isComing;
        }
    }
}
