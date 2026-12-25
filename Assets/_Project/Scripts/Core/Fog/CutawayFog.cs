using System;
using System.Numerics;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Fog
{
    /// <summary>
    /// The fog on screen for things that stand in the world: also hides whatever stands on a floor the house cutaway
    /// has taken away, or it would hover in mid-air. Only the picture changes; units still see and fight by the fog itself.
    /// </summary>
    public sealed class CutawayFog : IFogView, IVisibilityQuery
    {
        private readonly IFogView _fog;
        private readonly Func<WorldPoint, bool> _isCutAway;

        public CutawayFog(IFogView fog, Func<WorldPoint, bool> isCutAway)
        {
            _fog = fog ?? throw new ArgumentNullException(nameof(fog));
            _isCutAway = isCutAway ?? throw new ArgumentNullException(nameof(isCutAway));
            _fog.Refreshed += Recheck;
        }

        public event Action Refreshed;

        public int Width => _fog.Width;

        public int Height => _fog.Height;

        public float CellSize => _fog.CellSize;

        public bool IsFogEnabled => _fog.IsFogEnabled;

        public int Version => _fog.Version;

        public void CopyStatesTo(VisibilityState[] destination)
        {
            _fog.CopyStatesTo(destination);
        }

        public bool IsExploredAround(WorldPoint point)
        {
            return _fog.IsExploredAround(point);
        }

        public float FarthestExploredDepth(Vector3 eye, Vector3 forward)
        {
            return _fog.FarthestExploredDepth(eye, forward);
        }

        public bool IsVisible(WorldPoint position)
        {
            return !_isCutAway(position) && _fog.IsVisible(position);
        }

        public bool IsVisible(Vector3 position)
        {
            return IsVisible(new WorldPoint(position.X, position.Y, position.Z));
        }

        /// <summary>Call when the cutaway shows another floor, so nothing waits for the next fog refresh.</summary>
        public void Recheck()
        {
            Refreshed?.Invoke();
        }
    }
}
