using System;
using Stilargo.Core.Combat;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Combat.json</c>. Defaults match a new <see cref="CombatSettings"/>.</summary>
    [Serializable]
    public sealed class CombatConfig
    {
        public const string FileName = "Combat.json";

        private const string PlayerSection = "player";
        private const string EnemySection = "enemy";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private UnitSideEntry player = UnitSideEntry.DefaultsFor(new CombatSettings().Player);
        [SerializeField] private UnitSideEntry enemy = UnitSideEntry.DefaultsFor(new CombatSettings().Enemy);
        [SerializeField] private float playerMoveSpeedMetresPerSecond = CombatSettings.DefaultPlayerMoveSpeedMetresPerSecond;
        [SerializeField] private float playerJogSpeedMetresPerSecond = CombatSettings.DefaultPlayerJogSpeedMetresPerSecond;
        [SerializeField] private float soldierTurnSpeedDegreesPerSecond = CombatSettings.DefaultSoldierTurnSpeedDegreesPerSecond;
        [SerializeField] private float soldierAccelerationMetresPerSecondSquared = CombatSettings.DefaultSoldierAccelerationMetresPerSecondSquared;
        [SerializeField] private float corpseSeconds = CombatSettings.DefaultCorpseSeconds;
        [SerializeField] private bool startingSoldiersAreArmed = true;
        [SerializeField] private int rifleMagazine = GearSettings.DefaultMagazine;
        [SerializeField] private int pistolMagazine = GearSettings.DefaultPistolRounds;
        [SerializeField] private int reserveLimit = GearSettings.DefaultReserve;
        [SerializeField] private float reloadSeconds = GearSettings.DefaultReloadSeconds;
        [SerializeField] private int packSlots = GearSettings.DefaultPackSlots;
        [SerializeField] private int ammoPrice = GearSettings.DefaultAmmoPrice;
        [SerializeField] private float meleeReachMetres = GearSettings.DefaultReach;
        [SerializeField] private float punchDamage = GearSettings.DefaultPunch;
        [SerializeField] private float knifeDamage = GearSettings.DefaultKnife;
        [SerializeField] private float bottleNoiseMetres = GearSettings.DefaultBottleNoise;
        [SerializeField] private float bandageHeal = GearSettings.DefaultHeal;

        [SerializeField] private float walkNoiseMetres = StealthSettings.DefaultWalkNoise;
        [SerializeField] private float jogNoiseMetres = StealthSettings.DefaultJogNoise;
        [SerializeField] private float crouchNoiseMetres = StealthSettings.DefaultCrouchNoise;
        [SerializeField] private float crouchSpeedMultiplier = StealthSettings.DefaultCrouchSpeed;
        [SerializeField] private float crouchVisibilityMultiplier = StealthSettings.DefaultCrouchVisibility;
        [SerializeField] private float proneNoiseMetres = StealthSettings.DefaultProneNoise;
        [SerializeField] private float proneSpeedMultiplier = StealthSettings.DefaultProneSpeed;
        [SerializeField] private float proneVisibilityMultiplier = StealthSettings.DefaultProneVisibility;
        [SerializeField] private float knockOutReachMetres = StealthSettings.DefaultKnockOutReach;
        [SerializeField] private float takedownStandOffMetres = StealthSettings.DefaultTakedownStandOff;
        [SerializeField] private float takedownGiveUpSeconds = StealthSettings.DefaultTakedownGiveUpSeconds;
        [SerializeField] private float throwRangeMetres = StealthSettings.DefaultThrowRange;
        [SerializeField] private float lureNoiseMetres = StealthSettings.DefaultLureNoise;
        [SerializeField] private float lureCooldownSeconds = StealthSettings.DefaultLureCooldown;

        public static CombatSettings Load()
        {
            return ConfigFile.Read<CombatConfig>(FileName).ToSettings();
        }

        public CombatSettings ToSettings()
        {
            try
            {
                var stealth = new StealthSettings()
                    .WithFootsteps(walkNoiseMetres, jogNoiseMetres)
                    .WithCrouch(crouchSpeedMultiplier, crouchVisibilityMultiplier, crouchNoiseMetres)
                    .WithProne(proneSpeedMultiplier, proneVisibilityMultiplier, proneNoiseMetres)
                    .WithKnockOutReach(knockOutReachMetres)
                    .WithTakedown(takedownStandOffMetres, takedownGiveUpSeconds)
                    .WithDistraction(throwRangeMetres, lureNoiseMetres, lureCooldownSeconds);
                var gear = new GearSettings()
                    .WithRifle(rifleMagazine, reserveLimit, reloadSeconds)
                    .WithEquipment(packSlots, pistolMagazine, ammoPrice)
                    .WithMelee(meleeReachMetres, punchDamage, knifeDamage)
                    .WithSupplies(bottleNoiseMetres, bandageHeal);
                CombatSettings settings = new CombatSettings()
                    .WithGear(gear)
                    .WithStealth(stealth)
                    .WithSides(player.ToSettings(PlayerSection), enemy.ToSettings(EnemySection))
                    .WithPlayerMoveSpeed(playerMoveSpeedMetresPerSecond)
                    .WithPlayerJogSpeed(playerJogSpeedMetresPerSecond)
                    .WithSoldierTurnSpeed(soldierTurnSpeedDegreesPerSecond)
                    .WithSoldierAcceleration(soldierAccelerationMetresPerSecondSquared)
                    .WithCorpseTime(corpseSeconds);
                return startingSoldiersAreArmed ? settings : settings.WithUnarmedStart();
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
