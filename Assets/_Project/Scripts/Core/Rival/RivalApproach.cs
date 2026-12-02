using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.Cover;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Sends units toward an objective the way a soldier would: each to its own free cover point near the objective
    /// when there is one, else straight to it. A strategy keeps one approach per objective so units keep their spots.
    /// </summary>
    public sealed class RivalApproach
    {
        private readonly Dictionary<IRivalUnit, Vector3> _spots = new Dictionary<IRivalUnit, Vector3>();
        private readonly HashSet<CoverPoint> _taken = new HashSet<CoverPoint>();

        public RivalApproach(Vector3 objective)
        {
            Objective = objective;
        }

        public Vector3 Objective { get; }

        /// <summary>Orders the unit to its spot, picking one the first time; does nothing when it is already there.</summary>
        public void Send(RivalWorld world, IRivalUnit unit)
        {
            if (!_spots.TryGetValue(unit, out Vector3 spot))
            {
                spot = PickSpot(world);
                _spots.Add(unit, spot);
            }

            RivalSquad.SendUnlessNear(unit, spot, world.Settings.ArrivalToleranceMetres);
        }

        private Vector3 PickSpot(RivalWorld world)
        {
            float radius = world.Settings.Tactics.CoverSearchRadiusMetres;
            IReadOnlyList<CoverPoint> near = world.Surroundings.Map.Cover.PointsNear(Objective, radius);
            CoverPoint free = near.FirstOrDefault(point => !_taken.Contains(point));
            if (free == null)
            {
                return Objective;
            }

            _taken.Add(free);
            return free.Position;
        }
    }
}
