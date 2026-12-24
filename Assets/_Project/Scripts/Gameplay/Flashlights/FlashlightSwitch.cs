using System;
using Stilargo.Core.Input;
using Stilargo.Gameplay.Orders;
using UnityEngine;

namespace Stilargo.Gameplay.Flashlights
{
    /// <summary>The light key: does the same as the light button.</summary>
    public sealed class FlashlightSwitch : MonoBehaviour
    {
        private IPlayerInput _input;
        private StealthOrders _orders;

        public void Construct(IPlayerInput input, StealthOrders orders)
        {
            _input = input ?? throw new ArgumentNullException(nameof(input));
            _orders = orders ?? throw new ArgumentNullException(nameof(orders));
        }

        private void Update()
        {
            if (_input != null && _input.WasLightTogglePressedThisFrame)
            {
                _orders.ToggleLight();
            }
        }
    }
}
