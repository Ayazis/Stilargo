using System.Collections.Generic;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Takes badly hurt units out of the fight: they are withdrawn from the strategies for good and fall back home,
    /// into the base house when there is one, where they still shoot at anyone who comes close.
    /// </summary>
    public sealed class RivalWoundedRetreat
    {
        private readonly RivalFallBack _fallBack = new RivalFallBack();

        public void Tick(RivalWorld world)
        {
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

                if (world.Squad.IsWithdrawn(unit))
                {
                    _fallBack.Send(world, unit);
                }
            }
        }
    }
}
