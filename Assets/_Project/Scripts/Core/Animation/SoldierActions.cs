using System;
using System.Numerics;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Animation
{
    /// <summary>Short gestures layer over movement. Reload follows the magazine clock, even when interrupted.</summary>
    public sealed class SoldierActions
    {
        public const string Rifle = "Rifle";
        public const string RifleReload = "RifleReload";
        public const string PistolReload = "Pistol_Reload";
        public const string PistolIdle = "Pistol_Idle_Loop";
        public const string PistolAim = "Pistol_Aim_Neutral";
        public const string PistolFire = "Pistol_Shoot";
        public const string Reach = "Interact";
        public const string PickUp = "PickUp_Table";
        public const string Force = "Push_Loop";
        public const string Punch = "Punch_Cross";
        public const string Hit = "Hit_Chest";
        public const string Slash = "Sword_Attack";
        public const string Treat = "Fixing_Kneeling";
        public const string Takedown = "Takedown";
        public const string CrouchWalk = "Crouch_Fwd_Loop";
        public const string ProgressParameter = "ActionProgress";

        private const float ShotSeconds = 0.32f;
        private readonly SurvivorGear _gear;
        private float _duration;
        private float _elapsed;
        private Equipment _startedWith;

        public SoldierActions(SurvivorGear gear)
        {
            _gear = gear ?? throw new ArgumentNullException(nameof(gear));
        }

        public HandAction Current { get; private set; }
        public Vector3 Target { get; private set; }
        public bool IsBusy => Current != HandAction.None || _gear.IsReloading;
        public bool IsPistol => _gear.Equipped == Equipment.Pistol;

        /// <summary>Holding something that isn't theirs, such as the oars of a boat, so nothing else shows in the hands.</summary>
        public bool AreHandsTaken { get; set; }

        public bool ShowsKnife => !AreHandsTaken && (Current == HandAction.Slash || Current == HandAction.Takedown
            || !IsBusy && _gear.Equipped == Equipment.Melee && _gear.HasKnife);
        public bool ShowsBandage => Current == HandAction.Bandage;
        public bool ShowsGun => !AreHandsTaken && Current == HandAction.None && _gear.Equipped != Equipment.Melee;
        public float Progress => Current != HandAction.None ? _elapsed / _duration
            : _gear.IsReloading ? 1f - _gear.ReloadLeft / _gear.Settings.ReloadSeconds : 0f;

        public void Begin(HandAction action, Vector3 target)
        {
            _duration = action switch
            {
                HandAction.Punch => ContactTiming.PunchSeconds,
                HandAction.Slash => ContactTiming.SlashSeconds,
                HandAction.Throw => ContactTiming.ThrowSeconds,
                HandAction.Takedown => ContactTiming.TakedownSeconds,
                HandAction.Bandage => 1.65f,
                HandAction.Force => 0.95f,
                HandAction.Reach or HandAction.PickUp => 0.8f,
                _ => throw new ArgumentOutOfRangeException(nameof(action))
            };
            _startedWith = _gear.Equipped;
            Current = action;
            Target = target;
            _elapsed = 0f;
        }

        public void Clear()
        {
            Current = HandAction.None;
        }

        public void Tick(float seconds)
        {
            if (Current == HandAction.None)
            {
                return;
            }

            _elapsed += seconds;
            if (_elapsed >= _duration || _gear.Equipped != _startedWith)
            {
                Clear();
            }
        }

        public string UpperBody(UnitPose pose, float secondsSinceShot)
        {
            // A takedown moves the whole body, so the locomotion layer plays it.
            if (Current == HandAction.Takedown)
            {
                return null;
            }

            if (Current != HandAction.None)
            {
                return Current switch
                {
                    HandAction.Punch => Punch,
                    HandAction.Slash => Slash,
                    HandAction.Bandage => Treat,
                    HandAction.Force => Force,
                    HandAction.PickUp => PickUp,
                    _ => Reach
                };
            }

            if (_gear.IsReloading)
            {
                return IsPistol ? PistolReload : RifleReload;
            }

            if (IsPistol)
            {
                return secondsSinceShot < ShotSeconds ? PistolFire
                    : pose == UnitPose.Aim || pose == UnitPose.Run ? PistolAim : PistolIdle;
            }

            return ShowsGun && pose == UnitPose.Run ? Rifle : null;
        }
    }
}
