using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Sits the squad on the hill for the income and sight it gives. It no longer decides the match, so it is only
    /// wanted a little, only when the hill lies near home, and less the more enemies are known there.
    /// </summary>
    public sealed class HoldHillStrategy : IRivalStrategy
    {
        private const float FullTurnRadians = 2f * (float)Math.PI;

        public string Name => "Holding the hill";

        public float Score(RivalWorld world)
        {
            if (!world.Surroundings.Hill.Settings.IsEnabled)
            {
                return 0f;
            }

            Vector3 hill = world.Surroundings.Hill.Zone.Center;
            if (GroundDistance.Between(world.Home, hill) > world.Settings.Territory.HoldHillRadiusMetres)
            {
                return 0f;
            }

            return world.Settings.Scores.HoldHill * RivalOdds.ConfidenceAt(world, hill);
        }

        public void Enter(RivalWorld world)
        {
            Tick(world, 0f);
        }

        public void Tick(RivalWorld world, float deltaSeconds)
        {
            IReadOnlyList<IRivalUnit> units = world.Squad.Units;
            for (int index = 0; index < units.Count; index++)
            {
                IRivalUnit unit = units[index];
                if (world.Squad.IsAvailable(unit) && unit.Orders.IsIdle && !world.Surroundings.Hill.Zone.Contains(unit.Position))
                {
                    RivalSquad.SendUnlessNear(unit, SpotFor(world, index), world.Settings.ArrivalToleranceMetres);
                }
            }
        }

        /// <summary>Evenly spaced on a circle around the hill's centre, so units don't all queue for one point.</summary>
        private static Vector3 SpotFor(RivalWorld world, int index)
        {
            float angle = FullTurnRadians * index / world.Squad.Units.Count;
            float spread = world.Settings.HillSpreadMetres;
            Vector3 center = world.Surroundings.Hill.Zone.Center;
            return new Vector3(center.X + (spread * (float)Math.Cos(angle)), center.Y, center.Z + (spread * (float)Math.Sin(angle)));
        }
    }
}
