using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Fog;
using Stilargo.Core.Mutants;
using Stilargo.Core.Selection;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Mutants;
using Stilargo.Gameplay.Selection;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Orders
{
    /// <summary>Selection-based stance controls and a one-shot right-click order to distract nearby mutants.</summary>
    public sealed class StealthOrders : IPointerCommandHandler
    {
        private const float GroundTolerance = 0.75f;
        private const float FeedbackSeconds = 2f;

        private readonly UnitSelection _selection;
        private readonly IReadOnlyDictionary<ISelectable, UnitCombat> _soldiers;
        private readonly StealthSettings _settings;
        private readonly StealthActions _actions;
        private MutantDirector _director;
        private IReadOnlyList<ICombatTarget> _mutants;
        private VisibilityGrid _visibility;
        private ISelectable _thrower;
        private string _message;
        private float _messageTime;

        public StealthOrders(UnitSelection selection, IReadOnlyDictionary<ISelectable, UnitCombat> soldiers, StealthSettings settings)
        {
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _soldiers = soldiers ?? throw new ArgumentNullException(nameof(soldiers));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _actions = new StealthActions(settings);
        }

        public void Watch(MutantDirector director, IReadOnlyList<ICombatTarget> mutants, VisibilityGrid visibility)
        {
            _director = director != null ? director : throw new ArgumentNullException(nameof(director));
            _mutants = mutants ?? throw new ArgumentNullException(nameof(mutants));
            _visibility = visibility ?? throw new ArgumentNullException(nameof(visibility));
        }

        public bool HasSelection => _selection.Selected.Count > 0;
        public bool CanDistract => Single != null && _actions.RemainingSeconds <= 0f;
        public bool IsAiming => _thrower != null && Single == _thrower;
        public bool CanKnockOut => FindTarget() != null;
        public float Cooldown => _actions.RemainingSeconds;

        public float FootstepRadius
        {
            get
            {
                float radius = 0f;
                foreach (ISelectable unit in _selection.Selected)
                {
                    if (unit is Component body && body != null && body.TryGetComponent(out CombatUnit soldier))
                    {
                        radius = Mathf.Max(radius, soldier.NoiseRadiusMetres);
                    }
                }

                return radius;
            }
        }

        public string PatrolStatus
        {
            get
            {
                MutantMind mostAlert = null;
                foreach (ICombatTarget target in _mutants)
                {
                    if (!(target is CombatUnit body) || body == null || !body.IsAlive
                        || !_visibility.IsVisible(new WorldPoint(target.Position.X, target.Position.Y, target.Position.Z))
                        || !body.TryGetComponent(out MutantWanderer mutant))
                    {
                        continue;
                    }

                    MutantMind mind = mutant.Mind;
                    if (mind.IsChasing)
                    {
                        return "Mutant spotted a soldier";
                    }

                    if (mostAlert == null || mind.Suspicion > mostAlert.Suspicion)
                    {
                        mostAlert = mind;
                    }
                }

                if (mostAlert == null)
                {
                    return "No mutants in sight";
                }

                return mostAlert.IsSearching ? $"Mutant investigating · {mostAlert.Suspicion:P0} suspicion"
                    : "Mutant patrolling";
            }
        }

        private ISelectable Single => _selection.Selected.Count == 1 ? _selection.Selected[0] : null;

        public string Hint
        {
            get
            {
                if (_messageTime > 0f)
                {
                    return _message;
                }

                if (IsAiming)
                {
                    return $"Right-click visible ground within {_settings.ThrowRange:0.#} m.";
                }

                return IsActive(Posture.Standing)
                    ? "Crouch or go prone to sneak and hold fire."
                    : $"Holding fire. Knock out a calm mutant from behind within {_settings.KnockOutReach:0.#} m.";
            }
        }

        public void Tick(float seconds)
        {
            _actions.Tick(seconds);
            _messageTime -= seconds;
            if (!IsAiming)
            {
                _thrower = null;
            }
        }

        public bool IsActive(Posture posture)
        {
            foreach (ISelectable unit in _selection.Selected)
            {
                if (!_soldiers.TryGetValue(unit, out UnitCombat soldier) || soldier.Movement.Current != posture)
                {
                    return false;
                }
            }

            return HasSelection;
        }

        public void Choose(Posture posture)
        {
            foreach (ISelectable unit in _selection.Selected)
            {
                if (_soldiers.TryGetValue(unit, out UnitCombat soldier))
                {
                    soldier.Movement.Choose(posture);
                }
            }
        }

        public void AimDistraction()
        {
            _messageTime = 0f;
            _thrower = CanDistract && !IsAiming ? Single : null;
        }

        public bool TryHandle(Ray pointerRay, IReadOnlyList<ISelectable> selected)
        {
            if (!IsAiming)
            {
                return false;
            }

            ISelectable unit = _thrower;
            _thrower = null;
            if (!Physics.Raycast(pointerRay, out RaycastHit hit)
                || !NavMesh.SamplePosition(hit.point, out NavMeshHit ground, GroundTolerance, NavMesh.AllAreas)
                || !CanReach(unit, ground.position.ToNumerics())
                || !_actions.TryThrow(unit.Position, ground.position.ToNumerics()))
            {
                Report("Throw cancelled. Choose clear ground in reach.");
                return true;
            }

            _director.MakeNoise(ground.position.ToNumerics(), _settings.LureNoise);
            Report($"Pebble landed. Noise carries {_settings.LureNoise:0.#} m.");
            return true;
        }

        public void KnockOut()
        {
            MutantWanderer target = FindTarget();
            if (target != null && target.TryKnockOut())
            {
                Single.Orders.Stop();
                _thrower = null;
                Report("Mutant unconscious. It will wake up.");
            }
        }

        private MutantWanderer FindTarget()
        {
            ISelectable unit = Single;
            if (unit == null)
            {
                return null;
            }

            foreach (ICombatTarget target in _mutants)
            {
                if (!(target is CombatUnit body) || body == null || !body.IsAlive
                    || !_actions.CanReachFromBehind(unit.Position, body.Position, body.transform.forward.ToNumerics())
                    || !CanReach(unit, body.Position))
                {
                    continue;
                }

                if (body.TryGetComponent(out MutantWanderer mutant) && mutant.CanKnockOut)
                {
                    return mutant;
                }
            }

            return null;
        }

        private bool CanReach(ISelectable unit, System.Numerics.Vector3 point)
        {
            return _visibility.IsVisible(new WorldPoint(point.X, point.Y, point.Z))
                && _visibility.HasLineOfSight(unit.Position, point, VisionSettings.DefaultEyeHeightMetres);
        }

        private void Report(string message)
        {
            _message = message;
            _messageTime = FeedbackSeconds;
        }
    }
}
