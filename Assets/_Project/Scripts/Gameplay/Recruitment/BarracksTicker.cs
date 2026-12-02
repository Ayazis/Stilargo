using System;
using Stilargo.Core.Recruitment;
using UnityEngine;

namespace Stilargo.Gameplay.Recruitment
{
    /// <summary>Runs a barracks' cooldown on game time, so pausing the match pauses it too.</summary>
    public sealed class BarracksTicker : MonoBehaviour
    {
        private Barracks _barracks;

        public void Construct(Barracks barracks)
        {
            if (_barracks != null)
            {
                throw new InvalidOperationException($"{nameof(BarracksTicker)} is already constructed.");
            }

            _barracks = barracks ?? throw new ArgumentNullException(nameof(barracks));
        }

        private void Update()
        {
            if (_barracks == null)
            {
                return;
            }

            _barracks.Tick(Time.deltaTime);
        }
    }
}
