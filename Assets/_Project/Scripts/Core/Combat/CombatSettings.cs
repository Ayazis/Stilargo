using System;

namespace Stilargo.Core.Combat
{
    /// <summary>
    /// Tunable values for unit combat, loaded from <c>Combat.json</c>. Defaults give fights that last long enough
    /// to react to: a lone enemy takes about half a minute to bring down, a lone soldier over a minute.
    /// </summary>
    public sealed class CombatSettings
    {
        public const float DefaultPlayerMaxHealth = 250f;
        public const float DefaultPlayerDamage = 10f;
        public const float DefaultPlayerCooldownSeconds = 1.1f;
        public const float DefaultPlayerHitChance = 0.6f;
        public const float DefaultEnemyMaxHealth = 160f;
        public const float DefaultEnemyDamage = 7f;
        public const float DefaultEnemyCooldownSeconds = 1.2f;
        public const float DefaultEnemyHitChance = 0.55f;
        public const float DefaultWeaponRangeMetres = 14f;
        public const float DefaultSightRangeMetres = 20f;
        public const float DefaultPlayerMoveSpeedMetresPerSecond = 1.4f;
        public const float DefaultPlayerJogSpeedMetresPerSecond = 3.8f;
        public const float DefaultCorpseSeconds = 6f;
        public const float DefaultSoldierTurnSpeedDegreesPerSecond = 720f;
        public const float DefaultSoldierAccelerationMetresPerSecondSquared = 8f;

        public StealthSettings Stealth { get; private set; } = new StealthSettings();

        public GearSettings Gear { get; private set; } = new GearSettings();

        public CombatSettings WithGear(GearSettings gear)
        {
            Gear = gear ?? throw new ArgumentNullException(nameof(gear));
            return this;
        }

        public CombatSettings WithStealth(StealthSettings stealth)
        {
            Stealth = stealth ?? throw new ArgumentNullException(nameof(stealth));
            return this;
        }

        public UnitSideSettings Player { get; private set; } = new UnitSideSettings(
            DefaultPlayerMaxHealth,
            new WeaponSettings(DefaultPlayerDamage, DefaultWeaponRangeMetres, DefaultPlayerCooldownSeconds).WithHitChance(DefaultPlayerHitChance),
            DefaultSightRangeMetres);

        public UnitSideSettings Enemy { get; private set; } = new UnitSideSettings(
            DefaultEnemyMaxHealth,
            new WeaponSettings(DefaultEnemyDamage, DefaultWeaponRangeMetres, DefaultEnemyCooldownSeconds).WithHitChance(DefaultEnemyHitChance),
            DefaultSightRangeMetres);

        /// <summary>Walking speed of the player's soldiers. The rival's speed comes from <c>Hill.json</c>.</summary>
        public float PlayerMoveSpeedMetresPerSecond { get; private set; } = DefaultPlayerMoveSpeedMetresPerSecond;

        /// <summary>Speed of the player's soldiers when ordered to jog.</summary>
        public float PlayerJogSpeedMetresPerSecond { get; private set; } = DefaultPlayerJogSpeedMetresPerSecond;

        /// <summary>How long a fallen soldier stays on the ground before it is cleared away.</summary>
        public float CorpseSeconds { get; private set; } = DefaultCorpseSeconds;

        /// <summary>False when the soldiers the match starts with carry no gun.</summary>
        public bool StartingSoldiersAreArmed { get; private set; } = true;

        /// <summary>How fast any soldier, of either side, turns to the way it walks.</summary>
        public float SoldierTurnSpeedDegreesPerSecond { get; private set; } = DefaultSoldierTurnSpeedDegreesPerSecond;

        public CombatSettings WithSoldierTurnSpeed(float degreesPerSecond)
        {
            SoldierTurnSpeedDegreesPerSecond = RequirePositive(degreesPerSecond, nameof(degreesPerSecond));
            return this;
        }

        /// <summary>How quickly any soldier gets up to speed and brakes again.</summary>
        public float SoldierAccelerationMetresPerSecondSquared { get; private set; } = DefaultSoldierAccelerationMetresPerSecondSquared;

        public CombatSettings WithSoldierAcceleration(float metresPerSecondSquared)
        {
            SoldierAccelerationMetresPerSecondSquared = RequirePositive(metresPerSecondSquared, nameof(metresPerSecondSquared));
            return this;
        }

        public CombatSettings WithUnarmedStart()
        {
            StartingSoldiersAreArmed = false;
            return this;
        }

        public CombatSettings WithSides(UnitSideSettings player, UnitSideSettings enemy)
        {
            Player = player ?? throw new ArgumentNullException(nameof(player));
            Enemy = enemy ?? throw new ArgumentNullException(nameof(enemy));
            return this;
        }

        public CombatSettings WithPlayerMoveSpeed(float metresPerSecond)
        {
            PlayerMoveSpeedMetresPerSecond = RequirePositive(metresPerSecond, nameof(metresPerSecond));
            return this;
        }

        /// <summary>Set the walking speed first: a jog may not be slower than it.</summary>
        public CombatSettings WithPlayerJogSpeed(float metresPerSecond)
        {
            if (metresPerSecond < PlayerMoveSpeedMetresPerSecond)
            {
                throw new ArgumentOutOfRangeException(nameof(metresPerSecond), metresPerSecond, "A jog cannot be slower than a walk.");
            }

            PlayerJogSpeedMetresPerSecond = RequirePositive(metresPerSecond, nameof(metresPerSecond));
            return this;
        }

        public CombatSettings WithCorpseTime(float seconds)
        {
            if (!(seconds >= 0f) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Must be a non-negative number.");
            }

            CorpseSeconds = seconds;
            return this;
        }

        private static float RequirePositive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be a positive number.");
            }

            return value;
        }
    }
}
