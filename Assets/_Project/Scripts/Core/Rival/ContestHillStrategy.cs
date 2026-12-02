using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Hill;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Spreads the squad over the hill and sends back anyone who leaves it, e.g. after chasing a target. Always
    /// somewhat wanted, since holding the hill stops the player from winning; it gets more urgent the longer the
    /// player has held it, and the rival goes even against bad odds once the player is close to winning.
    /// </summary>
    public sealed class ContestHillStrategy : IRivalStrategy
    {
        private const float FullTurnRadians = 2f * (float)Math.PI;

        // The player standing on the hill right now counts as half the full urgency on top of their hold progress.
        private const float HeldNowUrgencyShare = 0.5f;

        public string Name => "Contesting the hill";

        public float Score(RivalWorld world)
        {
            HillControl hill = world.Surroundings.Hill;
            RivalScoreSettings scores = world.Settings.Scores;
            float progress = hill.HeldSeconds / hill.Settings.HoldDurationSeconds;
            bool isPlayerThere = hill.State == HillState.HeldByPlayer || hill.State == HillState.Contested;
            float urgency = progress + (isPlayerThere ? HeldNowUrgencyShare : 0f);
            float confidence = RivalOdds.ConfidenceAt(world, hill.Zone.Center);
            return (scores.ContestHill + (scores.ContestHillUrgency * urgency)) * Math.Max(confidence, progress);
        }

        public void Enter(RivalWorld world)
        {
            IReadOnlyList<IRivalUnit> units = world.Squad.Units;
            for (int index = 0; index < units.Count; index++)
            {
                if (world.Squad.IsAvailable(units[index]))
                {
                    SendToSpot(world, index);
                }
            }
        }

        public void Tick(RivalWorld world, float deltaSeconds)
        {
            IReadOnlyList<IRivalUnit> units = world.Squad.Units;
            for (int index = 0; index < units.Count; index++)
            {
                IRivalUnit unit = units[index];
                if (world.Squad.IsAvailable(unit) && unit.Orders.IsIdle && !world.Surroundings.Hill.Zone.Contains(unit.Position))
                {
                    SendToSpot(world, index);
                }
            }
        }

        private static void SendToSpot(RivalWorld world, int index)
        {
            IRivalUnit unit = world.Squad.Units[index];
            RivalSquad.SendUnlessNear(unit, SpotFor(world, index), world.Settings.ArrivalToleranceMetres);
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
