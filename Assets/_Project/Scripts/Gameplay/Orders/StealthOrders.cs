using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Combat;
using Stilargo.Core.Fog;
using Stilargo.Core.Mutants;
using Stilargo.Core.Selection;
using Stilargo.Core.Water;
using Stilargo.Gameplay.Animation;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Mutants;
using Stilargo.Gameplay.Selection;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Orders
{
    /// <summary>Selection-based stance controls and a one-shot right-click order to distract nearby mutants.</summary>
    public sealed class StealthOrders : IPointerCommandHandler, IWorldClickHandler
    {
        private const float GroundTolerance = 0.75f;
        private const float FeedbackSeconds = 2f;
        private const float StreetLevelMetres = 0f;

        // Half the canal, so a splash anywhere in it draws mutants to its bank.
        private const float FurthestBankMetres = 15f;
        private const string NoMutantsText = "No mutants in sight";

        private readonly UnitSelection _selection;
        private readonly IReadOnlyDictionary<ISelectable, UnitCombat> _soldiers;
        private readonly StealthSettings _settings;
        private readonly StealthActions _actions;
        private readonly Dictionary<ISelectable, TakedownPursuit> _pursuits = new Dictionary<ISelectable, TakedownPursuit>();
        private IReadOnlyList<ICombatTarget> _mutants;
        private VisibilityGrid _visibility;
        private IOpenWater _water;
        private bool _isAiming;
        private bool _isAimingBottle;
        private string _message;
        private float _messageTime;
        private bool _needsKnifeToKnockOut;

        public StealthOrders(UnitSelection selection, IReadOnlyDictionary<ISelectable, UnitCombat> soldiers, StealthSettings settings)
        {
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _soldiers = soldiers ?? throw new ArgumentNullException(nameof(soldiers));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _actions = new StealthActions(settings);

            // Both live as long as the match, so this subscription never needs removing.
            _selection.Changed += StopAiming;
        }

        /// <summary>A lure landed, on the ground or in water; the flag says whether it was a bottle rather than a pebble.</summary>
        public event Action<System.Numerics.Vector3, bool> Thrown;

        public event Action<System.Numerics.Vector3> KnockedOut;

        /// <summary>A thrown lure landed: where, and how far it carries.</summary>
        public event Action<System.Numerics.Vector3, float> NoiseMade;

        public void Watch(IReadOnlyList<ICombatTarget> mutants, VisibilityGrid visibility)
        {
            _mutants = mutants ?? throw new ArgumentNullException(nameof(mutants));
            _visibility = visibility ?? throw new ArgumentNullException(nameof(visibility));
        }

        /// <summary>From now on lures can be thrown into the water too.</summary>
        public void UseWater(IOpenWater water)
        {
            _water = water ?? throw new ArgumentNullException(nameof(water));
        }

        /// <summary>From now on bare hands can't knock a mutant out.</summary>
        public void RequireKnifeToKnockOut()
        {
            _needsKnifeToKnockOut = true;
        }

        public bool HasSelection => _selection.Selected.Count > 0;
        public bool CanDistract => _actions.RemainingSeconds <= 0f && _selection.Selected.Any(unit => HasFreeHands(unit));

        public bool CanThrowBottle => _actions.RemainingSeconds <= 0f && _selection.Selected.Any(HasBottleInHand);

        /// <summary>Whether any selected soldier carries a flashlight.</summary>
        public bool HasFlashlight => Bearers().Any();

        /// <summary>Whether any selected soldier's flashlight is switched on, also outdoors, where it doesn't shine.</summary>
        public bool IsLightSwitchedOn => Bearers().Any(gear => gear.IsLightOn);

        /// <summary>Switches the selected soldiers' flashlights off when any is on, otherwise on.</summary>
        public void ToggleLight()
        {
            bool isOn = IsLightSwitchedOn;
            foreach (SurvivorGear gear in Bearers())
            {
                gear.SwitchLight(!isOn);
            }
        }

        private IEnumerable<SurvivorGear> Bearers()
        {
            return _selection.Selected
                .Select(unit => _soldiers.TryGetValue(unit, out UnitCombat soldier) ? soldier.Gear : null)
                .Where(gear => gear != null && gear.HasFlashlight);
        }

        /// <summary>Whether any selected soldier's flashlight shines; outdoors it never does.</summary>
        public bool IsLightOn => _selection.Selected
            .Any(selected => selected is Component bearer && bearer != null && bearer.TryGetComponent(out CombatUnit unit) && unit.IsShining);
        public bool IsAiming => _isAiming;
        public bool IsAimingBottle => _isAimingBottle;
        public bool CanKnockOut => _selection.Selected.Any(unit => FindTarget(unit) != null);
        public bool CanAmbush => _selection.Selected.Any(unit => AmbushTarget(unit) != null);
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
                    return NoMutantsText;
                }

                return mostAlert.IsSearching ? $"Mutant investigating · {mostAlert.Suspicion:P0} suspicion"
                    : "Mutant patrolling";
            }
        }

        /// <summary>True when <see cref="PatrolStatus"/> tells about a mutant.</summary>
        public bool IsMutantInSight => PatrolStatus != NoMutantsText;

        /// <summary>True when <see cref="Hint"/> is about what just happened or is being aimed, not general advice.</summary>
        public bool IsHintNews => _messageTime > 0f || IsAiming;

        private bool IsKnifeCarried => _selection.Selected
            .Any(unit => _soldiers.TryGetValue(unit, out UnitCombat soldier) && soldier.Gear != null && soldier.Gear.HasKnife);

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
                    return $"Right-click visible ground or water within {_settings.ThrowRange:0.#} m.";
                }

                if (IsActive(Posture.Standing))
                {
                    return "Crouch or go prone to sneak and hold fire.";
                }

                return _needsKnifeToKnockOut && !IsKnifeCarried
                    ? "Holding fire. Without a knife you can't take a mutant out: sneak past or lure it away."
                    : $"Holding fire. Knock out a calm mutant from behind within {_settings.KnockOutReach:0.#} m.";
            }
        }

        public void Tick(float seconds)
        {
            _actions.Tick(seconds);
            TickPursuits(seconds);
            _messageTime -= seconds;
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

        /// <summary>Stands the selection up when every unit already holds the posture, otherwise puts them all in it.</summary>
        public void Toggle(Posture posture)
        {
            Choose(IsActive(posture) ? Posture.Standing : posture);
        }

        public void AimDistraction()
        {
            _messageTime = 0f;
            _isAiming = CanDistract && !_isAiming;
            _isAimingBottle = false;
        }

        public void AimBottle()
        {
            if (IsAimingBottle)
            {
                AimDistraction();
                return;
            }

            if (CanThrowBottle)
            {
                _messageTime = 0f;
                _isAiming = true;
                _isAimingBottle = true;
            }
        }

        private void StopAiming()
        {
            _isAiming = false;
            _isAimingBottle = false;
        }

        private bool HasFreeHands(ISelectable unit)
        {
            return _soldiers.TryGetValue(unit, out UnitCombat soldier) && soldier.CanUseHands;
        }

        private bool HasBottleInHand(ISelectable unit)
        {
            return HasFreeHands(unit) && _soldiers[unit].Gear.Bottles > 0;
        }

        // The nearest of the selected soldiers who can throw it there; null when nobody can.
        private ISelectable ThrowerFor(System.Numerics.Vector3 landing, bool isBottle)
        {
            return _selection.Selected
                .Where(isBottle ? HasBottleInHand : (Func<ISelectable, bool>)HasFreeHands)
                .Where(unit => HandOf(unit) != null && HandOf(unit).CanThrow && CanReach(unit, AtStreetLevel(landing)))
                .OrderBy(unit => System.Numerics.Vector3.DistanceSquared(unit.Position, landing))
                .FirstOrDefault();
        }

        private static StrikeView HandOf(ISelectable unit)
        {
            return unit is Component body && body != null ? body.GetComponent<StrikeView>() : null;
        }

        public bool TryHandle(Ray pointerRay, IReadOnlyList<ISelectable> selected)
        {
            if (!IsAiming)
            {
                return false;
            }

            bool isBottle = _isAimingBottle;
            StopAiming();
            ISelectable unit = TryFindLanding(pointerRay, out System.Numerics.Vector3 landing) ? ThrowerFor(landing, isBottle) : null;
            if (unit == null || !_actions.TryThrow(unit.Position, landing))
            {
                Report("Throw cancelled. Choose clear ground or water in reach.");
                return true;
            }

            LureFlight flight = new LureFlight(landing, isBottle ? _soldiers[unit].Gear : null).Over(_water);
            flight.Landed += OnLanded;
            _soldiers[unit].UseHands(HandAction.Throw, flight.Target);
            HandOf(unit).HoldLure(flight);
            Report(flight.IsBottle ? "Throwing bottle…" : "Throwing pebble…");
            return true;
        }

        private void OnLanded(LureFlight flight)
        {
            flight.Landed -= OnLanded;
            float radius = flight.NoiseRadius(_settings);
            if (flight.IsInWater)
            {
                _water.Splash(flight.Position, flight.IsBottle ? SplashKind.Bottle : SplashKind.Pebble);
            }

            NoiseMade?.Invoke(flight.IsInWater ? BankNear(flight.Position) : flight.Position, radius);
            Report($"{WhatHappenedTo(flight)} Noise carries {radius:0.#} m.");
            Thrown?.Invoke(flight.Position, flight.IsBottle);
        }

        private static string WhatHappenedTo(LureFlight flight)
        {
            if (flight.IsInWater)
            {
                return flight.IsBottle ? "Bottle splashed down." : "Pebble splashed down.";
            }

            return flight.IsBottle ? "Bottle shattered." : "Pebble landed.";
        }

        // Water in front of whatever solid thing the pointer is on, else the ground there.
        private bool TryFindLanding(Ray pointerRay, out System.Numerics.Vector3 landing)
        {
            bool isOnSolid = Physics.Raycast(pointerRay, out RaycastHit hit);
            if (_water != null && _water.TryHit(pointerRay.origin.ToNumerics(), pointerRay.direction.ToNumerics(), out landing)
                && (!isOnSolid || Vector3.Distance(pointerRay.origin, landing.ToUnity()) < hit.distance))
            {
                return true;
            }

            landing = default;
            if (!isOnSolid || !NavMesh.SamplePosition(hit.point, out NavMeshHit ground, GroundTolerance, NavMesh.AllAreas))
            {
                return false;
            }

            landing = ground.position.ToNumerics();
            return true;
        }

        // Mutants can't walk into the water, so a splash draws them to where they can stand nearest to it.
        private static System.Numerics.Vector3 BankNear(System.Numerics.Vector3 splash)
        {
            return NavMesh.SamplePosition(splash.ToUnity(), out NavMeshHit bank, FurthestBankMetres, NavMesh.AllAreas)
                ? bank.position.ToNumerics()
                : AtStreetLevel(splash);
        }

        private static System.Numerics.Vector3 AtStreetLevel(System.Numerics.Vector3 point)
        {
            return new System.Numerics.Vector3(point.X, Mathf.Max(StreetLevelMetres, point.Y), point.Z);
        }

        /// <summary>The calm mutant in sight under the pointer that a selected knife wielder could be sent after; null for none.</summary>
        public MutantWanderer TakedownCandidate(Ray pointerRay)
        {
            if (!_selection.Selected.Any(HoldsKnife))
            {
                return null;
            }

            MutantWanderer nearest = null;
            float best = float.PositiveInfinity;
            foreach (RaycastHit hit in Physics.RaycastAll(pointerRay))
            {
                MutantWanderer mutant = hit.collider.GetComponentInParent<MutantWanderer>();
                if (mutant != null && hit.distance < best && IsTakedownCandidate(mutant))
                {
                    nearest = mutant;
                    best = hit.distance;
                }
            }

            return nearest;
        }

        public bool IsTakedownCandidate(MutantWanderer mutant)
        {
            if (mutant == null || !_selection.Selected.Any(HoldsKnife) || !mutant.CanKnockOut)
            {
                return false;
            }

            System.Numerics.Vector3 position = mutant.Target.Position;
            return _visibility.IsVisible(new WorldPoint(position.X, position.Y, position.Z));
        }

        /// <summary>A left click on a mutant that can be taken down orders it, and leaves the selection alone.</summary>
        public bool TryHandleClick(Ray pointerRay)
        {
            MutantWanderer mutant = TakedownCandidate(pointerRay);
            if (mutant == null)
            {
                return false;
            }

            OrderTakedown(mutant);
            return true;
        }

        /// <summary>Crouches the nearest selected soldier with a knife and sends them behind the mutant to stab it at the first opening.</summary>
        public void OrderTakedown(MutantWanderer mutant)
        {
            if (!IsTakedownCandidate(mutant))
            {
                return;
            }

            ISelectable unit = _selection.NearestTo(mutant.Target.Position, HoldsKnife);
            StopAiming();
            // A light in its back would give the soldier away.
            _soldiers[unit].Gear.SwitchLight(false);
            var pursuit = new TakedownPursuit(unit, _soldiers[unit], mutant, _settings);
            pursuit.Missed += () => ReportEnd(TakedownState.Noticed);
            _pursuits[unit] = pursuit;
            Report("Closing in for a takedown…");
        }

        private bool HoldsKnife(ISelectable unit)
        {
            return _soldiers.TryGetValue(unit, out UnitCombat soldier)
                && soldier.Gear != null && soldier.Gear.HasKnife && soldier.Gear.Equipped == Equipment.Melee;
        }

        private void TickPursuits(float seconds)
        {
            if (_pursuits.Count == 0)
            {
                return;
            }

            foreach (KeyValuePair<ISelectable, TakedownPursuit> pursuit in new List<KeyValuePair<ISelectable, TakedownPursuit>>(_pursuits))
            {
                TakedownState state = pursuit.Value.Tick(seconds);
                if (state == TakedownState.Closing)
                {
                    continue;
                }

                _pursuits.Remove(pursuit.Key);
                ReportEnd(state);
            }
        }

        private void ReportEnd(TakedownState state)
        {
            switch (state)
            {
                case TakedownState.Struck:
                    Report("Silent takedown.");
                    break;
                case TakedownState.Noticed:
                    Report("Opening lost. The mutant became alert.");
                    break;
                case TakedownState.Unreachable:
                    Report("No way behind that mutant.");
                    break;
            }
        }

        public void KnockOut()
        {
            ISelectable unit = _selection.Selected.FirstOrDefault(selected => FindTarget(selected) != null);
            CombatUnit target = unit == null ? null : FindTarget(unit);
            if (target != null && _soldiers[unit].TryKnockOut(target, () => FinishKnockOut(unit, target)))
            {
                unit.Orders.Stop();
                StopAiming();
            }
        }

        private void FinishKnockOut(ISelectable unit, CombatUnit target)
        {
            if (!HasOpening(unit, target) || !target.GetComponent<MutantWanderer>().TryKnockOut())
            {
                Report("Knockout missed. Approach from behind.");
                return;
            }

            KnockedOut?.Invoke(target.Position);
            Report("Mutant unconscious. It will wake up.");
        }

        public void Ambush()
        {
            ISelectable unit = _selection.Selected.FirstOrDefault(selected => AmbushTarget(selected) != null);
            CombatUnit target = unit == null ? null : AmbushTarget(unit);
            if (target == null)
            {
                Report("No silent opening. Stay behind a calm mutant.");
                return;
            }

            if (System.Numerics.Vector3.Distance(unit.Position, target.Position) > _settings.TakedownStrikeMetres
                && target.TryGetComponent(out MutantWanderer distant))
            {
                OrderTakedown(distant);
                return;
            }

            if (_soldiers[unit].TryAmbush(unit.Position, target, () => AmbushHealth(unit, target)))
            {
                if (target.TryGetComponent(out MutantWanderer mutant))
                {
                    mutant.Hold(ContactTiming.ContactSeconds(HandAction.Takedown));
                }

                unit.Orders.Stop();
                StopAiming();
            }
        }

        private float AmbushHealth(ISelectable unit, CombatUnit target)
        {
            if (!HasOpening(unit, target))
            {
                Report("Opening lost. The mutant turned or became alert.");
                return 0f;
            }

            if (target.TryGetComponent(out MutantWanderer mutant))
            {
                mutant.TakeDown();
            }

            Report("Silent takedown.");
            return target.Vitals.Current;
        }

        private CombatUnit AmbushTarget(ISelectable unit)
        {
            if (!_soldiers.TryGetValue(unit, out UnitCombat combat) || !combat.CanAmbush)
            {
                return null;
            }

            CombatUnit mutant = FindTarget(unit);
            return mutant != null && ReferenceEquals(combat.NearestInReach(unit.Position), mutant) ? mutant : null;
        }

        private CombatUnit FindTarget(ISelectable unit)
        {
            if (!_soldiers.TryGetValue(unit, out UnitCombat soldier) || !soldier.CanUseHands
                || _needsKnifeToKnockOut && !soldier.Gear.HasKnife)
            {
                return null;
            }

            foreach (ICombatTarget target in _mutants)
            {
                if (target is CombatUnit body && HasOpening(unit, body))
                {
                    return body;
                }
            }

            return null;
        }

        private bool HasOpening(ISelectable unit, CombatUnit body)
        {
            return body != null && body.IsAlive
                && _actions.CanReachFromBehind(unit.Position, body.Position, body.transform.forward.ToNumerics())
                && CanReach(unit, body.Position)
                && body.TryGetComponent(out MutantWanderer mutant) && mutant.CanKnockOut;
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
