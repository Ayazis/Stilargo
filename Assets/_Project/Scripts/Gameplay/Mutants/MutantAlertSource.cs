using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Mutants;
using Stilargo.Gameplay.Combat;
using UnityEngine;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>
    /// What the alert icon over one mutant shows: where it floats, how aware the mutant is and how much interest it has
    /// left. Only shown while the player can see the mutant and it is not calm.
    /// </summary>
    public sealed class MutantAlertSource
    {
        // The mutant's pivot sits about a metre up and its head is about 1.8 m up, so this floats just above the head.
        private const float AnchorAbovePivotMetres = 1.35f;

        private readonly CombatUnit _unit;
        private readonly MutantWanderer _wanderer;
        private readonly IVisibilityQuery _visibility;

        public MutantAlertSource(CombatUnit unit, MutantWanderer wanderer, IVisibilityQuery visibility)
        {
            _unit = unit != null ? unit : throw new ArgumentNullException(nameof(unit));
            _wanderer = wanderer != null ? wanderer : throw new ArgumentNullException(nameof(wanderer));
            _visibility = visibility ?? throw new ArgumentNullException(nameof(visibility));
        }

        public Vector3 Anchor => _unit.transform.position + (Vector3.up * AnchorAbovePivotMetres);

        public Vector3 Position => _unit.transform.position;

        /// <summary>The floor it stands on.</summary>
        public Vector3 Feet => _wanderer.Feet;

        public MutantSenses Senses => _wanderer.Mind.Senses;

        public MutantAlert Alert => _wanderer.Mind.Alert;

        public float InterestFraction => _wanderer.Mind.InterestFraction;

        public bool IsShown => IsAwakeInSight && Alert != MutantAlert.Calm;

        /// <summary>On its feet and visible to the player.</summary>
        public bool IsAwakeInSight => _unit != null && _unit.IsAlive && _visibility.IsVisible(_unit.Position);
    }
}
