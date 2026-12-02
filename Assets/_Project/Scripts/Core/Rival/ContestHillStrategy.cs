using System;
using System.Collections.Generic;
using System.Numerics;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Spreads the squad over the hill and sends back anyone who leaves it, e.g. after chasing a target. Always
    /// somewhat wanted. It gets more urgent the closer either side is to winning by the hill: the other side must be
    /// stopped, and this side's own hold should be finished. While its soldiers hold the hill alone it is wanted
    /// more, so the commander stays instead of drifting off. Every minute of the match adds a little, so a stalemate
    /// elsewhere ends at the hill. Near the end it goes even against bad odds.
    /// </summary>
    public sealed class ContestHillStrategy : IRivalStrategy
    {
        private const float FullTurnRadians = 2f * (float)Math.PI;

        // The other side standing on the hill right now counts as half the full urgency on top of the hold progress.
        private const float EnemyThereUrgencyShare = 0.5f;
        private const float SecondsPerMinute = 60f;

        public string Name => "Contesting the hill";

        public float Score(RivalWorld world)
        {
            HillStanding standing = world.Surroundings.HillStanding;
            RivalScoreSettings scores = world.Settings.Scores;
            float urgency = standing.EnemyProgress + standing.OwnProgress + (standing.IsEnemyThere ? EnemyThereUrgencyShare : 0f);
            float holding = standing.IsHolding ? scores.ContestHillHolding : 0f;
            float pressure = scores.ContestHillPerMinute * (world.ElapsedSeconds / SecondsPerMinute);
            float stake = Math.Max(standing.EnemyProgress, standing.OwnProgress);
            float confidence = RivalOdds.ConfidenceAt(world, world.Surroundings.Hill.Zone.Center);
            float wanted = scores.ContestHill + (scores.ContestHillUrgency * urgency) + holding + pressure;
            return wanted * Math.Max(confidence, stake);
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
