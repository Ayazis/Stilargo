using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// Ends the sun's shadows just past the farthest ground the camera can see: cascades beyond it would only draw
    /// houses nobody sees. Looking towards the horizon keeps the full cascades.
    /// </summary>
    public sealed class ShadowFit
    {
        private readonly ShadowCascades _full;
        private readonly ShadowFitSettings _settings;
        private float _fittedDistance = float.NaN;
        private ShadowCascades _fitted;

        public ShadowFit(ShadowCascades full, ShadowFitSettings settings)
        {
            _full = full ?? throw new ArgumentNullException(nameof(full));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _fitted = full;
        }

        /// <summary>The cascades for this view; the same instance while the stepped distance stays the same.</summary>
        /// <param name="endOfViewMetres">Nothing further away is drawn at all.</param>
        public ShadowCascades CascadesFor(CameraView view, float endOfViewMetres = float.PositiveInfinity)
        {
            if (!_settings.IsViewFitted)
            {
                return _full;
            }

            float distance = SteppedDistance(Math.Min(endOfViewMetres, VisibleGround.FarthestDepth(view, _settings.LowestGroundMetres)));
            if (distance == _fittedDistance)
            {
                return _fitted;
            }

            _fittedDistance = distance;
            _fitted = float.IsPositiveInfinity(distance) ? _full : _full.CoveringUpTo(distance);
            return _fitted;
        }

        private float SteppedDistance(float depthMetres)
        {
            if (float.IsPositiveInfinity(depthMetres))
            {
                return depthMetres;
            }

            float step = _settings.DistanceStepMetres;
            return Math.Max(step, (float)Math.Ceiling(depthMetres / step) * step);
        }
    }
}
