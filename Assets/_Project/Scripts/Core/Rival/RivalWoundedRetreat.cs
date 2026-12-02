using System;
using System.Collections.Generic;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Takes badly hurt units out of the fight: they are withdrawn from the strategies and fall back home, into the
    /// base house when there is one, where they still shoot at anyone who comes close and slowly heal. Once healed
    /// they rejoin. When the hill is about to decide the match they all rejoin at once for a last stand.
    /// </summary>
    public sealed class RivalWoundedRetreat
    {
        private readonly RivalFallBack _fallBack = new RivalFallBack();

        public void Tick(RivalWorld world)
        {
            if (IsLastStand(world))
            {
                RejoinAll(world);
                return;
            }

            float threshold = world.Settings.Tactics.RetreatBelowHealthFraction;
            IReadOnlyList<IRivalUnit> units = world.Squad.Units;
            for (int index = 0; index < units.Count; index++)
            {
                IRivalUnit unit = units[index];
                if (!unit.IsAlive)
                {
                    continue;
                }

                if (!world.Squad.IsWithdrawn(unit) && unit.HealthFraction < threshold)
                {
                    world.Squad.Withdraw(unit);

                    // Drop whatever the strategy asked for, so the unit turns round now instead of after arriving.
                    unit.Orders.Stop();
                }

                if (world.Squad.IsWithdrawn(unit) && unit.HealthFraction >= world.Settings.Tactics.RejoinAboveHealthFraction)
                {
                    Rejoin(world, unit);
                    continue;
                }

                if (world.Squad.IsWithdrawn(unit))
                {
                    _fallBack.Send(world, unit);
                }
            }
        }

        private static bool IsLastStand(RivalWorld world)
        {
            HillStanding standing = world.Surroundings.HillStanding;
            float stake = Math.Max(standing.OwnProgress, standing.EnemyProgress);
            return stake >= world.Settings.Tactics.LastStandHillProgress;
        }

        // A rejoining unit drops its way home, so the current strategy sees it idle and gives it a new order.
        private static void RejoinAll(RivalWorld world)
        {
            foreach (IRivalUnit unit in world.Squad.Units)
            {
                if (unit.IsAlive && world.Squad.IsWithdrawn(unit))
                {
                    Rejoin(world, unit);
                }
            }
        }

        private static void Rejoin(RivalWorld world, IRivalUnit unit)
        {
            world.Squad.Rejoin(unit);
            unit.Orders.Stop();
        }
    }
}
