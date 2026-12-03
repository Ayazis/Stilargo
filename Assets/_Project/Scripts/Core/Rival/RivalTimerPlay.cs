using Stilargo.Core.Fortification;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Plays for the larger territory share against the match timer. In the last part of the match a side that is
    /// behind (by what it knows of the other side) wants raids and confiscations more, and a side that is ahead wants
    /// to defend more. Both grow towards the end.
    /// </summary>
    public static class RivalTimerPlay
    {
        /// <summary>Multiplier for raids and confiscations: 1, up to 1 + the behind boost at the very end.</summary>
        public static float AttackFactor(RivalWorld world)
        {
            return Lead(world) < 0 ? 1f + (world.Settings.Territory.BehindBoost * Lateness(world)) : 1f;
        }

        /// <summary>Multiplier for defending: 1, up to 1 + the ahead boost at the very end.</summary>
        public static float DefenceFactor(RivalWorld world)
        {
            return Lead(world) > 0 ? 1f + (world.Settings.Territory.AheadBoost * Lateness(world)) : 1f;
        }

        // How far into the late part of the match it is: 0 before it starts, 1 at the end. Without territory, never late.
        private static float Lateness(RivalWorld world)
        {
            RivalTerritory territory = world.Surroundings.Territory;
            return territory == null ? 0f : LateFactor(world.Settings.Territory.LateMatchShare, territory.MatchProgress);
        }

        // Own buildings minus the other side's as far as known; 0 without territory.
        private static int Lead(RivalWorld world)
        {
            RivalTerritory territory = world.Surroundings.Territory;
            if (territory == null)
            {
                return 0;
            }

            return territory.Share.OwnedBy(world.Surroundings.Houses.OwnHouses.Team) - OtherSideCount(world, territory);
        }

        private static float LateFactor(float lateMatchShare, float progress)
        {
            if (lateMatchShare >= 1f)
            {
                return 0f;
            }

            return RivalOdds.Clamp01((progress - lateMatchShare) / (1f - lateMatchShare));
        }

        // The other side's buildings as far as this side knows them.
        private static int OtherSideCount(RivalWorld world, RivalTerritory territory)
        {
            Team other = world.Surroundings.Houses.PlayerHouses.Team;
            return territory.Knowledge == null ? territory.Share.OwnedBy(other) : territory.Knowledge.CountKnownOwnedBy(other);
        }
    }
}
