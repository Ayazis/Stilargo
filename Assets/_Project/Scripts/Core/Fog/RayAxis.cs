namespace Stilargo.Core.Fog
{
    /// <summary>
    /// One axis of a ray walked in equal steps: after step <c>s</c> of <c>steps</c> it is at
    /// <c>Math.Round(delta * s / steps)</c>, rounded half to even like <see cref="System.Math.Round(double)"/>, but
    /// with integers only, because a refresh walks hundreds of thousands of these steps.
    /// </summary>
    public struct RayAxis
    {
        private readonly int _delta;
        private readonly int _steps;

        // delta * step == _quotient * _steps + _remainder, with 0 <= _remainder < _steps.
        private int _quotient;
        private int _remainder;

        /// <param name="delta">Distance to cover along this axis; its size is at most <paramref name="steps"/>.</param>
        /// <param name="steps">Number of steps to the end of the ray; positive.</param>
        public RayAxis(int delta, int steps)
        {
            _delta = delta;
            _steps = steps;
            _quotient = 0;
            _remainder = 0;
        }

        /// <summary>Takes one step and returns the rounded offset from the start of the ray.</summary>
        public int Next()
        {
            _remainder += _delta;
            if (_remainder >= _steps)
            {
                _remainder -= _steps;
                _quotient++;
            }
            else if (_remainder < 0)
            {
                _remainder += _steps;
                _quotient--;
            }

            int twiceRemainder = 2 * _remainder;
            bool isPastHalf = twiceRemainder > _steps;
            bool isHalfWithOddQuotient = twiceRemainder == _steps && (_quotient & 1) != 0;
            return isPastHalf || isHalfWithOddQuotient ? _quotient + 1 : _quotient;
        }
    }
}
