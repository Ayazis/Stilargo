using System;
using System.Collections.Generic;

namespace Stilargo.Core.Capture
{
    /// <summary>Holds back reports until their time has passed, then makes them in the order they were added.</summary>
    internal sealed class DelayedReports
    {
        private readonly List<(float DueSeconds, Action Report)> _waiting = new List<(float, Action)>();
        private float _nowSeconds;

        public void After(float seconds, Action report)
        {
            if (seconds <= 0f)
            {
                report();
                return;
            }

            _waiting.Add((_nowSeconds + seconds, report));
        }

        public void Tick(float deltaSeconds)
        {
            _nowSeconds += deltaSeconds;
            for (int index = 0; index < _waiting.Count;)
            {
                (float dueSeconds, Action report) = _waiting[index];
                if (dueSeconds > _nowSeconds)
                {
                    index++;
                    continue;
                }

                _waiting.RemoveAt(index);
                report();
            }
        }
    }
}
