using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Combat.Stances;
using Stilargo.Core.Injuries;
using Stilargo.Core.Soldiers;

namespace Stilargo.Gameplay.Composition
{
    /// <summary>The stances, per-side tuning and soldier rules a <see cref="CombatRoster"/> builds units from.</summary>
    internal sealed class CombatRosterSettings
    {
        public CombatRosterSettings(StanceSet stances, UnitSideSettings playerSide, UnitSideSettings enemySide)
        {
            Stances = stances ?? throw new ArgumentNullException(nameof(stances));
            PlayerSide = playerSide ?? throw new ArgumentNullException(nameof(playerSide));
            EnemySide = enemySide ?? throw new ArgumentNullException(nameof(enemySide));
        }

        public StanceSet Stances { get; }

        public UnitSideSettings PlayerSide { get; }

        public UnitSideSettings EnemySide { get; }

        /// <summary>Default soldier rules until <see cref="WithEnlistment"/> is called.</summary>
        public SoldierEnlistment Enlistment { get; private set; } = new SoldierEnlistment(new SoldierSettings(), new SystemRandomSource());

        /// <summary>Default suppression rules until <see cref="WithSuppression"/> is called.</summary>
        public SuppressionSettings Suppression { get; private set; } = new SuppressionSettings();

        public CombatRosterSettings WithSuppression(SuppressionSettings suppression)
        {
            Suppression = suppression ?? throw new ArgumentNullException(nameof(suppression));
            return this;
        }

        /// <summary>Default injury rules until <see cref="WithInjuries"/> is called.</summary>
        public InjurySettings Injuries { get; private set; } = new InjurySettings();

        public CombatRosterSettings WithInjuries(InjurySettings injuries)
        {
            Injuries = injuries ?? throw new ArgumentNullException(nameof(injuries));
            return this;
        }

        /// <summary>Default experience rules until <see cref="WithExperience"/> is called.</summary>
        public SoldierExperienceFeed Experience { get; private set; } = new SoldierExperienceFeed(new SoldierSettings(), new ExperienceSettings());

        public CombatRosterSettings WithExperience(SoldierExperienceFeed experience)
        {
            Experience = experience ?? throw new ArgumentNullException(nameof(experience));
            return this;
        }

        public CombatRosterSettings WithEnlistment(SoldierEnlistment enlistment)
        {
            Enlistment = enlistment ?? throw new ArgumentNullException(nameof(enlistment));
            return this;
        }
    }
}
