using System;

namespace Stilargo.Core.Combat
{
    public sealed class GearSettings
    {
        public const int DefaultMagazine = 8;
        public const int DefaultReserve = 24;
        public const float DefaultReloadSeconds = 2.4f;
        public const int DefaultPackSlots = 3;
        public const int DefaultPistolRounds = 3;
        public const float DefaultReach = 2.1f;
        public const float DefaultPunch = 9f;
        public const float DefaultKnife = 24f;
        public const float DefaultBottleNoise = 24f;
        public const float DefaultHeal = 60f;
        public const int DefaultAmmoPrice = 12;

        public int Magazine { get; private set; } = DefaultMagazine;
        public int ReserveLimit { get; private set; } = DefaultReserve;
        public float ReloadSeconds { get; private set; } = DefaultReloadSeconds;
        public int PackSlots { get; private set; } = DefaultPackSlots;
        public int PistolRounds { get; private set; } = DefaultPistolRounds;
        public float Reach { get; private set; } = DefaultReach;
        public float PunchDamage { get; private set; } = DefaultPunch;
        public float KnifeDamage { get; private set; } = DefaultKnife;
        public float BottleNoise { get; private set; } = DefaultBottleNoise;
        public float BandageHeal { get; private set; } = DefaultHeal;
        public int AmmoPrice { get; private set; } = DefaultAmmoPrice;

        public GearSettings WithRifle(int magazine, int reserve, float reload)
        {
            Magazine = Positive(magazine, nameof(magazine));
            ReserveLimit = Positive(reserve, nameof(reserve));
            ReloadSeconds = Positive(reload, nameof(reload));
            return this;
        }

        public GearSettings WithEquipment(int slots, int pistolRounds, int ammoPrice)
        {
            PackSlots = Positive(slots, nameof(slots));
            PistolRounds = Positive(pistolRounds, nameof(pistolRounds));
            AmmoPrice = Positive(ammoPrice, nameof(ammoPrice));
            return this;
        }

        public GearSettings WithMelee(float reach, float punch, float knife)
        {
            Reach = Positive(reach, nameof(reach));
            PunchDamage = Positive(punch, nameof(punch));
            KnifeDamage = Positive(knife, nameof(knife));
            return this;
        }

        public GearSettings WithSupplies(float bottleNoise, float bandageHeal)
        {
            BottleNoise = Positive(bottleNoise, nameof(bottleNoise));
            BandageHeal = Positive(bandageHeal, nameof(bandageHeal));
            return this;
        }

        private static int Positive(int value, string name)
        {
            return value > 0 ? value : throw new ArgumentOutOfRangeException(name);
        }

        private static float Positive(float value, string name)
        {
            return value > 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(name);
        }
    }
}
