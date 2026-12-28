using System;
using Stilargo.Core.Economy;
using Stilargo.Core.Injuries;

namespace Stilargo.Core.Combat
{
    /// <summary>Two firearm slots, a blade, loose rounds and a shared pocket capacity for consumables.</summary>
    public sealed class SurvivorGear
    {
        private int _rifle;
        private int _pistol;

        public SurvivorGear(GearSettings settings)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public GearSettings Settings { get; }

        public event Action ReloadStarted;

        /// <summary>Raised when a bandage was used on the carrier.</summary>
        public event Action Bandaged;
        public Equipment Equipped { get; private set; }
        public bool HasRifle { get; private set; }
        public bool HasPistol { get; private set; }
        public bool HasKnife { get; private set; }

        /// <summary>A flashlight lights the way by itself; it takes no slot and no space in the pack.</summary>
        public bool HasFlashlight { get; private set; }

        /// <summary>Whether the flashlight is switched on; it only shines indoors.</summary>
        public bool IsLightOn { get; private set; }
        public bool HasFirearm => HasRifle || HasPistol;
        public int Bandages { get; private set; }
        public int Bottles { get; private set; }

        /// <summary>Planks for barricading outside doors; they share the pack with bandages and bottles.</summary>
        public int Planks { get; private set; }
        public int Reserve { get; private set; }
        public int Packed => Bandages + Bottles + Planks;
        public bool HasSpace => Packed < Settings.PackSlots;
        public int Loaded => Equipped == Equipment.Rifle ? _rifle : Equipped == Equipment.Pistol ? _pistol : 0;
        public int Capacity => Equipped == Equipment.Rifle ? Settings.Magazine : Settings.PistolRounds;
        public float ReloadLeft { get; private set; }
        public bool IsReloading => ReloadLeft > 0f;
        public bool CanShoot => !IsReloading && Loaded > 0;
        public bool CanReload => !IsReloading && Equipped != Equipment.Melee && Reserve > 0 && Loaded < Capacity;

        public void TakeRifle()
        {
            if (HasRifle)
            {
                return;
            }

            HasRifle = true;
            _rifle = Settings.Magazine;
            Equip(Equipment.Rifle);
        }

        public void TakePistol()
        {
            if (HasPistol)
            {
                return;
            }

            HasPistol = true;
            _pistol = Settings.PistolRounds;
            if (!HasRifle)
            {
                Equip(Equipment.Pistol);
            }
        }

        public void TakeKnife()
        {
            HasKnife = true;
        }

        public void TakeFlashlight()
        {
            HasFlashlight = true;
            IsLightOn = true;
        }

        public void SwitchLight(bool isOn)
        {
            IsLightOn = isOn && HasFlashlight;
        }

        public void Equip(Equipment weapon)
        {
            if (weapon == Equipped || weapon == Equipment.Rifle && !HasRifle || weapon == Equipment.Pistol && !HasPistol)
            {
                return;
            }

            ReloadLeft = 0f;
            Equipped = weapon;
        }

        /// <summary>Takes a gun with rounds in hand, rather one that is loaded; false when no gun has any left.</summary>
        public bool TryDrawGun()
        {
            if (HasRifle && _rifle > 0)
            {
                Equip(Equipment.Rifle);
                return true;
            }

            if (HasPistol && _pistol > 0)
            {
                Equip(Equipment.Pistol);
                return true;
            }

            if (!HasFirearm || Reserve == 0)
            {
                return false;
            }

            Equip(HasRifle ? Equipment.Rifle : Equipment.Pistol);
            return true;
        }

        public int StoreRounds(int count)
        {
            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            int stored = Math.Min(Settings.ReserveLimit - Reserve, count);
            Reserve += stored;
            return stored;
        }

        public bool TryBuyAmmo(Wallet wallet)
        {
            if (Settings.ReserveLimit - Reserve < Settings.Magazine || !wallet.TrySpend(Settings.AmmoPrice))
            {
                return false;
            }

            StoreRounds(Settings.Magazine);
            return true;
        }

        public void Reload()
        {
            if (CanReload)
            {
                ReloadLeft = Settings.ReloadSeconds;
                ReloadStarted?.Invoke();
            }
        }

        public void Tick(float seconds)
        {
            if (!(seconds >= 0f) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }

            if (!IsReloading)
            {
                return;
            }

            ReloadLeft = Math.Max(0f, ReloadLeft - seconds);
            if (!IsReloading)
            {
                int count = Math.Min(Capacity - Loaded, Reserve);
                Reserve -= count;
                SetLoaded(Loaded + count);
            }
        }

        internal void SpendShot()
        {
            if (!CanShoot)
            {
                throw new InvalidOperationException("No round ready.");
            }

            SetLoaded(Loaded - 1);
        }

        private void SetLoaded(int rounds)
        {
            if (Equipped == Equipment.Rifle)
            {
                _rifle = rounds;
            }
            else
            {
                _pistol = rounds;
            }
        }

        public bool TryPack(PackItem item)
        {
            if (!HasSpace)
            {
                return false;
            }

            switch (item)
            {
                case PackItem.Bandage:
                    Bandages++;
                    break;
                case PackItem.Bottle:
                    Bottles++;
                    break;
                case PackItem.Plank:
                    Planks++;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(item), item, "Unknown pack item.");
            }

            return true;
        }

        /// <summary>Hands over this many things from the pack: bottles first, then planks, bandages last.</summary>
        public void GiveAway(int count)
        {
            if (count < 0 || count > Packed)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, $"The pack holds {Packed} things.");
            }

            int bottles = Math.Min(Bottles, count);
            int planks = Math.Min(Planks, count - bottles);
            Bottles -= bottles;
            Planks -= planks;
            Bandages -= count - bottles - planks;
        }

        /// <summary>Uses <paramref name="count"/> planks at once, or none when there are too few.</summary>
        public bool TryUsePlanks(int count)
        {
            if (count <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "Must be positive.");
            }

            if (Planks < count)
            {
                return false;
            }

            Planks -= count;
            return true;
        }

        public bool TryBandage(SoldierVitals vitals)
        {
            if (Bandages == 0 || !vitals.NeedsTreatment)
            {
                return false;
            }

            Bandages--;
            vitals.Treat(Settings.BandageHeal);
            Bandaged?.Invoke();
            return true;
        }

        public bool TryThrowBottle()
        {
            if (Bottles == 0)
            {
                return false;
            }

            Bottles--;
            return true;
        }

        public int ShareRounds(SurvivorGear other)
        {
            if (other == this || IsReloading)
            {
                return 0;
            }

            int given = other.StoreRounds(Math.Min(Reserve, Settings.Magazine));
            Reserve -= given;
            return given;
        }

        public bool GiveBandage(SurvivorGear other)
        {
            if (other == this || Bandages == 0 || !other.TryPack(PackItem.Bandage))
            {
                return false;
            }

            Bandages--;
            return true;
        }

        public bool GivePistol(SurvivorGear other)
        {
            if (other.HasPistol || !HasPistol || IsReloading)
            {
                return false;
            }

            other.TakePistol();
            other._pistol = _pistol;
            _pistol = 0;
            HasPistol = false;
            if (Equipped == Equipment.Pistol)
            {
                Equip(HasRifle ? Equipment.Rifle : Equipment.Melee);
            }

            return true;
        }
    }
}
