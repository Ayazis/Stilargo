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

        public static CombatSettings Load()
        {
            return ConfigFile.Read<CombatConfig>(FileName).ToSettings();
        }

        public CombatSettings ToSettings()
        {
            try
            {
                CombatSettings settings = new CombatSettings()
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
