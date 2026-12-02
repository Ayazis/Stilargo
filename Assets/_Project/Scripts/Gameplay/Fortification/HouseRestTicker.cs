using System;
using Stilargo.Core.Healing;
using UnityEngine;

namespace Stilargo.Gameplay.Fortification
{
    /// <summary>Ticks Core's <see cref="HouseRest"/> every frame, so soldiers in their own houses recover.</summary>
    public sealed class HouseRestTicker : MonoBehaviour
    {
        private HouseRest _rest;

        public void Construct(HouseRest rest)
        {
            if (_rest != null)
            {
                throw new InvalidOperationException($"{nameof(HouseRestTicker)} is already constructed.");
            }

            _rest = rest ?? throw new ArgumentNullException(nameof(rest));
        }

        private void Update()
        {
            if (_rest == null)
            {
                return;
            }

            _rest.Tick(Time.deltaTime);
        }
    }
}
