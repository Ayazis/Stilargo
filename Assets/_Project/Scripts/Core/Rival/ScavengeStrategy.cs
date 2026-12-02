using System.Linq;
using System.Numerics;
using Stilargo.Core.Combat;
using Stilargo.Core.Fog;
using Stilargo.Core.Scavenging;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Sends every idle unit to the loot cache nearest the rival's home, within its scavenge radius, or home when it
    /// carries loot. Wanted while there is loot to fetch, and less the more money the rival already has.
    /// </summary>
    public sealed class ScavengeStrategy : IRivalStrategy
    {
        public string Name => "Scavenging";

        public float Score(RivalWorld world)
        {
            if (!HasWorkLeft(world))
            {
                return 0f;
            }

            float wealth = world.Surroundings.Scavenging.DropOff.Wallet.Balance / (float)world.Settings.Economy.ComfortMoney;
            return world.Settings.Scores.Scavenge * RivalOdds.Clamp01(1f - wealth);
        }

        public void Enter(RivalWorld world)
        {
            foreach (IRivalUnit unit in world.Squad.Available)
            {
                Direct(world, unit);
            }
        }

        public void Tick(RivalWorld world, float deltaSeconds)
        {
            foreach (IRivalUnit unit in world.Squad.Available)
            {
                if (unit.Orders.IsIdle)
                {
                    Direct(world, unit);
                }
            }
        }

        private static bool HasWorkLeft(RivalWorld world)
        {
            return NearestCacheInRange(world) != null || world.Squad.Available.Any(unit => unit.Carrier.IsCarrying);
        }

        private static void Direct(RivalWorld world, IRivalUnit unit)
        {
            Vector3 destination = DestinationFor(world, unit);
            RivalSquad.SendUnlessNear(unit, destination, world.Settings.ArrivalToleranceMetres);
        }

        private static Vector3 DestinationFor(RivalWorld world, IRivalUnit unit)
        {
            LootCache cache = NearestCacheInRange(world);
            if (unit.Carrier.IsCarrying || cache == null)
            {
                return world.Home;
            }

            return ToGround(cache.Position);
        }

        private static LootCache NearestCacheInRange(RivalWorld world)
        {
            Vector3 home = world.Home;
            LootCache cache = world.Surroundings.Scavenging.FindNearestAvailable(new WorldPoint(home.X, home.Z));
            if (cache == null || GroundDistance.Between(home, ToGround(cache.Position)) > world.Settings.ScavengeRadiusMetres)
            {
                return null;
            }

            return cache;
        }

        private static Vector3 ToGround(WorldPoint point)
        {
            return new Vector3(point.X, 0f, point.Z);
        }
    }
}
