using System;
using Stilargo.Core.Capture;
using UnityEngine;

namespace Stilargo.Gameplay.Capture
{
    /// <summary>Runs building searches on game time, so pausing the match pauses searching too.</summary>
    public sealed class CaptureTicker : MonoBehaviour
    {
        private BuildingCapture _capture;

        public void Construct(BuildingCapture capture)
        {
            if (_capture != null)
            {
                throw new InvalidOperationException($"{nameof(CaptureTicker)} is already constructed.");
            }

            _capture = capture ?? throw new ArgumentNullException(nameof(capture));
        }

        private void Update()
        {
            if (_capture == null)
            {
                return;
            }

            _capture.Tick(Time.deltaTime);
        }
    }
}
