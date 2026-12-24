using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Combat;
using Stilargo.Core.Hud;
using Stilargo.Core.Injuries;
using Stilargo.Core.Input;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Scenarios;
using Stilargo.Core.Scenarios.Tutorial;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Composition;
using Stilargo.Gameplay.Interiors;
using Stilargo.Gameplay.Units;
using Stilargo.Gameplay.World;
using UnityEngine;

namespace Stilargo.Gameplay.Scenarios
{
    /// <summary>Watches what the player does for the tutorial.</summary>
    public sealed class TutorialWatch : ITutorialFacts
    {
        // Further than a soldier gets nudged by someone passing.
        private const float WalkedMetres = 1f;
        private const float HuntedMetres = 12f;

        private readonly CombatInstaller _combat;
        private readonly WorldInstaller _world;
        private readonly IPlayerInput _input;
        private readonly ScavengerMeeting _meeting;
        private readonly Vector3 _start;
        private Vector3 _leader;

        public TutorialWatch(CombatInstaller combat, WorldInstaller world, IPlayerInput input, ScavengerMeeting meeting)
        {
            _combat = combat != null ? combat : throw new ArgumentNullException(nameof(combat));
            _world = world != null ? world : throw new ArgumentNullException(nameof(world));
            _input = input ?? throw new ArgumentNullException(nameof(input));
            _meeting = meeting ?? throw new ArgumentNullException(nameof(meeting));
            _start = Soldiers().First().transform.position;
            _leader = _start;

            // All of these last the whole match, so the subscriptions never need removing.
            combat.StealthOrders.Thrown += (point, isBottle) => HasThrown = true;
            combat.Doors.Happened += (door, happening) => HasBarricaded |= happening == DoorHappening.Barricaded;
            combat.Windows.Happened += (window, happening) => HasBarricaded |= happening == DoorHappening.Barricaded;
        }

        public bool HasWalked { get; private set; }

        public bool HasMovedCamera { get; private set; }

        public bool HasPeeked { get; private set; }

        public bool HasSneaked { get; private set; }

        public bool HasThrown { get; private set; }

        public bool HasDarkened { get; private set; }

        public bool IsHunted { get; private set; }

        public bool HasTakenDown { get; private set; }

        public bool HasPlanks { get; private set; }

        public bool HasBarricaded { get; private set; }

        public bool HasLeftHouse { get; private set; }

        public bool CanCarryBody => Carriers().Any(carrier => carrier.HandlesBody && carrier.CanPickUp);

        public bool IsCarryingBody => Carriers().Any(carrier => carrier.HandlesBody && carrier.IsCarrying);

        public bool IsTalking => _meeting.IsTalking;

        public string WayToPharmacy => WayTo(_world.Pharmacy);

        public string WayHome => WayTo(_world.StartHouse);

        /// <summary>Call every frame.</summary>
        public void Look()
        {
            HasMovedCamera |= _input.PanAxis != System.Numerics.Vector2.Zero || _input.TurnAxis != 0f || _input.ZoomDelta != 0f;
            bool isPeeking = _combat.PeekMenu.IsPeeking;
            HasPeeked |= isPeeking;
            HasTakenDown |= _combat.IsMutantFelled;
            CombatUnit leader = Soldiers().FirstOrDefault();
            if (leader == null)
            {
                return;
            }

            _leader = leader.transform.position;
            HasWalked |= Vector3.Distance(_leader, _start) > WalkedMetres;
            HasLeftHouse |= !_world.StartHouse.Frame.Contains(_leader);

            // Peeking kneels by itself, which teaches nobody the key.
            HasSneaked |= !isPeeking && Soldiers().Any(soldier => soldier.Combat.Movement.IsSneaking);
            HasDarkened |= Soldiers().Any(soldier => soldier.Combat.Gear.HasFlashlight && !soldier.Combat.Gear.IsLightOn);
            IsHunted = _combat.Mutants.IsAnyHuntingWithin(HuntedMetres, _leader);
            HasPlanks |= Soldiers().Any(soldier => soldier.Combat.Gear.Planks >= _combat.Doors.Settings.PlanksPerBarricade);
        }

        private string WayTo(StartHouse house)
        {
            float yaw = _combat.CameraRig.FlatFacing.eulerAngles.y;
            return ScreenDirection.Describe(_leader.ToNumerics(), house.Frame.Centre.ToNumerics(), yaw);
        }

        private IEnumerable<CombatUnit> Soldiers()
        {
            return _combat.LivePlayerUnits.OfType<CombatUnit>().Where(soldier => soldier.IsAlive);
        }

        // Only the selected soldier has the carry button.
        private IEnumerable<ICasualtyCarrier> Carriers()
        {
            return _combat.SelectionController.Selection.Selected
                .Where(_combat.CarrierByUnit.ContainsKey)
                .Select(unit => _combat.CarrierByUnit[unit]);
        }
    }
}
