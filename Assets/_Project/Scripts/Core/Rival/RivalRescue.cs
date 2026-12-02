using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Saves downed soldiers the way the player can: the nearest free, unhurt teammate runs over, picks the downed
    /// soldier up and carries them to the base house, where they are rescued. Without a house the rescuer stays at
    /// their side, which gives first aid and slows the bleeding. Rescuers are off the strategies' hands meanwhile.
    /// </summary>
    public sealed class RivalRescue
    {
        private readonly Dictionary<IRivalUnit, IRivalUnit> _rescuerByPatient = new Dictionary<IRivalUnit, IRivalUnit>();
        private readonly List<IRivalUnit> _finished = new List<IRivalUnit>();

        /// <summary>How many downed soldiers have a teammate on the way or carrying them.</summary>
        public int ActiveCount => _rescuerByPatient.Count;

        public void Tick(RivalWorld world)
        {
            AssignRescuers(world);
            SteerRescuers(world);
        }

        private void AssignRescuers(RivalWorld world)
        {
            foreach (IRivalUnit patient in world.Squad.Units)
            {
                if (!patient.IsDown || _rescuerByPatient.ContainsKey(patient))
                {
                    continue;
                }

                IRivalUnit rescuer = FindRescuer(world, patient);
                if (rescuer != null)
                {
                    world.Squad.AssignDuty(rescuer);
                    _rescuerByPatient.Add(patient, rescuer);
                }
            }
        }

        private static IRivalUnit FindRescuer(RivalWorld world, IRivalUnit patient)
        {
            float radius = world.Settings.Tactics.RescueSearchRadiusMetres;
            return world.Squad.Available
                .Where(unit => !unit.IsSeriouslyInjured && !unit.Rescuer.IsCarrying)
                .Select(unit => (Unit: unit, Distance: GroundDistance.Between(unit.Position, patient.Position)))
                .Where(entry => entry.Distance <= radius)
                .OrderBy(entry => entry.Distance)
                .Select(entry => entry.Unit)
                .FirstOrDefault();
        }

        private void SteerRescuers(RivalWorld world)
        {
            _finished.Clear();
            foreach (KeyValuePair<IRivalUnit, IRivalUnit> pair in _rescuerByPatient)
            {
                IRivalUnit patient = pair.Key;
                IRivalUnit rescuer = pair.Value;
                if (!patient.IsDown || !rescuer.IsAlive || !world.Squad.IsOnDuty(rescuer))
                {
                    _finished.Add(patient);
                    continue;
                }

                Steer(world, patient, rescuer);
            }

            foreach (IRivalUnit patient in _finished)
            {
                Release(world, _rescuerByPatient[patient]);
                _rescuerByPatient.Remove(patient);
            }
        }

        private static void Steer(RivalWorld world, IRivalUnit patient, IRivalUnit rescuer)
        {
            ClaimedHouse home = world.Surroundings.Houses.OwnBase;
            float tolerance = world.Settings.ArrivalToleranceMetres;
            if (rescuer.Rescuer.IsCarrying)
            {
                RivalSquad.SendUnlessNear(rescuer, home == null ? world.Home : home.Position, tolerance);
                return;
            }

            if (home != null && rescuer.Rescuer.CanPickUp)
            {
                rescuer.Rescuer.PickUp();
                return;
            }

            RivalSquad.SendUnlessNear(rescuer, patient.Position, tolerance);
        }

        // A rescuer that is still alive and on duty goes back to the strategies, idle so they give it a new order.
        private static void Release(RivalWorld world, IRivalUnit rescuer)
        {
            if (!world.Squad.IsOnDuty(rescuer))
            {
                return;
            }

            world.Squad.EndDuty(rescuer);
            if (rescuer.IsAlive)
            {
                rescuer.Orders.Stop();
            }
        }
    }
}
