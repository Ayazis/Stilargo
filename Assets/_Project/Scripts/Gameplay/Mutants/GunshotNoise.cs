using System;
using Stilargo.Core.Combat;
using Stilargo.Gameplay.Combat;
using UnityEngine;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>Both sides' soldiers draw attention on hits and misses alike.</summary>
    public sealed class GunshotNoise : MonoBehaviour
    {
        private CombatUnit _unit;
        private Action<System.Numerics.Vector3> _report;
        private bool _subscribed;

        public void Construct(CombatUnit unit, Action<System.Numerics.Vector3> report)
        {
            _unit = unit != null ? unit : throw new ArgumentNullException(nameof(unit));
            _report = report ?? throw new ArgumentNullException(nameof(report));
            Subscribe();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void Subscribe()
        {
            if (_unit == null || _subscribed || !isActiveAndEnabled)
            {
                return;
            }

            _unit.Combat.Fired += Report;
            _unit.Combat.Missed += Report;
            _subscribed = true;
        }

        private void OnDisable()
        {
            if (!_subscribed || _unit == null)
            {
                return;
            }

            _unit.Combat.Fired -= Report;
            _unit.Combat.Missed -= Report;
            _subscribed = false;
        }

        private void Report(ICombatTarget target)
        {
            _report(_unit.Position);
        }
    }
}
