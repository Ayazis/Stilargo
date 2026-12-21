using System;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Hud
{
    /// <summary>One line of advice about the selected soldier's weapon or thrown bottle.</summary>
    public static class GearHint
    {
        public static string For(SurvivorGear gear, bool isAimingBottle)
        {
            if (gear == null)
            {
                throw new ArgumentNullException(nameof(gear));
            }

            if (isAimingBottle)
            {
                return $"Right-click visible ground. Glass carries up to {gear.Settings.BottleNoise:0.#} m.";
            }

            if (gear.IsReloading)
            {
                return "Switch weapons to cancel the reload.";
            }

            if (gear.Equipped == Equipment.Melee)
            {
                return gear.HasKnife ? "Sneak behind a calm mutant for a silent takedown."
                    : "Stand to defend yourself. Sneak to strike on command.";
            }

            if (gear.Loaded == 0)
            {
                return gear.CanReload ? "Empty. Reload or switch weapons." : "Out of rounds. Search cupboards or resupply at a claimed house.";
            }

            return "Crouch or switch to melee to save ammunition.";
        }

        /// <summary>True when the hint is about what is happening now, not general advice.</summary>
        public static bool IsUrgent(SurvivorGear gear, bool isAimingBottle)
        {
            if (gear == null)
            {
                throw new ArgumentNullException(nameof(gear));
            }

            return isAimingBottle || gear.IsReloading || (gear.Equipped != Equipment.Melee && gear.Loaded == 0);
        }
    }
}
