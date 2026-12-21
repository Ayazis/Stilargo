using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Stances;
using Stilargo.Core.Input;
using Stilargo.Core.Selection;
using Stilargo.Gameplay.Orders;
using UnityEngine;

namespace Stilargo.Gameplay.Stances
{
    /// <summary>
    /// Applies the stance whose key was pressed this frame to the selected units.
    /// </summary>
    public sealed class StanceController : MonoBehaviour
    {
        private IPlayerInput _input;
        private UnitSelection _selection;
        private SelectionStance _selectionStance;
        private StealthOrders _postures;

        public void Construct(IPlayerInput input, UnitSelection selection, SelectionStance selectionStance)
        {
            _input = input ?? throw new ArgumentNullException(nameof(input));
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _selectionStance = selectionStance ?? throw new ArgumentNullException(nameof(selectionStance));
        }

        /// <summary>Lets the posture keys (Ctrl crouches, Z goes prone) toggle the selection's posture.</summary>
        public void UsePostures(StealthOrders postures)
        {
            _postures = postures ?? throw new ArgumentNullException(nameof(postures));
        }

        private void Update()
        {
            if (_input == null)
            {
                return;
            }

            TogglePostures();

            IStance pressed = PressedStance();
            if (pressed == null)
            {
                return;
            }

            _selectionStance.Apply(_selection, pressed);
        }

        private void TogglePostures()
        {
            if (_postures == null)
            {
                return;
            }

            if (_input.WasCrouchTogglePressedThisFrame)
            {
                _postures.Toggle(Posture.Crouched);
            }

            if (_input.WasProneTogglePressedThisFrame)
            {
                _postures.Toggle(Posture.Prone);
            }
        }

        private IStance PressedStance()
        {
            StanceSet stances = _selectionStance.Stances;

            if (_input.WasAggressiveStancePressedThisFrame)
            {
                return stances.Aggressive;
            }

            if (_input.WasDefensiveStancePressedThisFrame)
            {
                return stances.Defensive;
            }

            if (_input.WasHoldStancePressedThisFrame)
            {
                return stances.Hold;
            }

            return null;
        }
    }
}
