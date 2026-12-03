using System;
using System.Numerics;

namespace Stilargo.Core.Rival
{
    /// <summary>How the rival judges a fight: its available strength against the player units and mutants it knows of.</summary>
    public static class RivalOdds
    {
        /// <summary>
        /// 1 when the squad has at least the attack ratio times the known enemies near the place, falling to 0 as it
        /// gets outnumbered. With no known enemies there the squad is fully confident.
        /// </summary>
        public static float ConfidenceAt(RivalWorld world, Vector3 place)
        {
            float radius = world.Settings.Decisions.ThreatRadiusMetres;
            RivalIntel intel = world.Surroundings.Intel;
            int enemies = intel.CountNear(place, radius) + intel.CountMutantsNear(place, radius);
            return Confidence(world.Squad.AvailableStrength, enemies, world.Settings.Decisions.AttackRatio);
        }

        public static float Confidence(float ownStrength, float enemyStrength, float attackRatio)
        {
            if (enemyStrength <= 0f)
            {
                return 1f;
            }

            return Clamp01(ownStrength / (enemyStrength * attackRatio));
        }

        public static float Clamp01(float value)
        {
            return Math.Max(0f, Math.Min(1f, value));
        }
    }
}
