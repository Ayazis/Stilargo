using System;

namespace Stilargo.Core.Fog
{
    /// <summary>
    /// Remembers which cells one vision source can see from its current cell and eye level, so a source that stays
    /// in its cell (a garrisoned soldier, a turret, a unit holding position) does not trace the same lines again on
    /// every refresh. Moving to another cell or changing eye level forgets everything.
    /// </summary>
    internal sealed class SightMemo
    {
        private const byte Unknown = 0;
        private const byte Clear = 1;
        private const byte Hidden = 2;

        private byte[] _answers = Array.Empty<byte>();
        private int _reach = -1;
        private int _span;

        public FogCell Origin { get; private set; }

        public int EyeLevel { get; private set; } = -1;

        /// <summary>
        /// Looks from <paramref name="origin"/> at <paramref name="eyeLevel"/> over cells at most
        /// <paramref name="reachCells"/> away along each axis; keeps what it knows when nothing changed.
        /// </summary>
        public void LookFrom(FogCell origin, int eyeLevel, int reachCells)
        {
            if (origin.Equals(Origin) && eyeLevel == EyeLevel && reachCells <= _reach)
            {
                return;
            }

            Origin = origin;
            EyeLevel = eyeLevel;
            _reach = reachCells;
            _span = (2 * reachCells) + 1;
            int size = _span * _span;
            if (_answers.Length < size)
            {
                _answers = new byte[size];
                return;
            }

            Array.Clear(_answers, 0, size);
        }

        /// <summary>Drops every answer, e.g. when the obstacles changed.</summary>
        public void Forget()
        {
            EyeLevel = -1;
        }

        public bool TryRecall(FogCell target, out bool isClear)
        {
            byte answer = _answers[IndexOf(target)];
            isClear = answer == Clear;
            return answer != Unknown;
        }

        public void Remember(FogCell target, bool isClear)
        {
            _answers[IndexOf(target)] = isClear ? Clear : Hidden;
        }

        private int IndexOf(FogCell target)
        {
            int column = target.X - Origin.X + _reach;
            int row = target.Y - Origin.Y + _reach;
            return (row * _span) + column;
        }
    }
}
