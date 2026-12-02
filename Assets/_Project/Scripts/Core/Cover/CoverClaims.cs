using System;
using System.Collections.Generic;

namespace Stilargo.Core.Cover
{
    /// <summary>Which unit holds which cover point, so two units under fire don't run for the same spot.</summary>
    public sealed class CoverClaims
    {
        private readonly Dictionary<CoverPoint, object> _holderByPoint = new Dictionary<CoverPoint, object>();
        private readonly Dictionary<object, CoverPoint> _pointByHolder = new Dictionary<object, CoverPoint>();

        public bool IsFreeFor(CoverPoint point, object holder)
        {
            if (point == null)
            {
                throw new ArgumentNullException(nameof(point));
            }

            return !_holderByPoint.TryGetValue(point, out object current) || ReferenceEquals(current, holder);
        }

        /// <summary>Takes the point for the holder, giving up any point it held before; false when someone else holds it.</summary>
        public bool TryClaim(CoverPoint point, object holder)
        {
            if (holder == null)
            {
                throw new ArgumentNullException(nameof(holder));
            }

            if (!IsFreeFor(point, holder))
            {
                return false;
            }

            Release(holder);
            _holderByPoint[point] = holder;
            _pointByHolder[holder] = point;
            return true;
        }

        public void Release(object holder)
        {
            if (holder == null)
            {
                throw new ArgumentNullException(nameof(holder));
            }

            if (!_pointByHolder.TryGetValue(holder, out CoverPoint point))
            {
                return;
            }

            _pointByHolder.Remove(holder);
            _holderByPoint.Remove(point);
        }

        public bool TryGetClaim(object holder, out CoverPoint point)
        {
            return _pointByHolder.TryGetValue(holder, out point);
        }
    }
}
