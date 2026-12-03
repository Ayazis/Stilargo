using System.Numerics;
using Stilargo.Core.Garrison;
using Stilargo.Core.Injuries;
using Stilargo.Core.Orders;
using Stilargo.Core.Rival;
using Stilargo.Core.Scavenging;
using Stilargo.Core.Soldiers;

namespace Stilargo.Tests.EditMode.Rival
{
    public sealed class FakeRivalUnit : IRivalUnit
    {
        public FakeRivalUnit(Vector3 position)
        {
            Position = position;
            FakeOrders = new FakeRivalOrders(this);
        }

        public Vector3 Position { get; set; }

        public bool IsAlive { get; set; } = true;

        public float HealthFraction { get; set; } = 1f;

        public bool IsDown { get; set; }

        public bool IsSeriouslyInjured { get; set; }

        public FakeCasualtyCarrier FakeRescuer { get; } = new FakeCasualtyCarrier();

        public ICasualtyCarrier Rescuer => FakeRescuer;

        public FakeRivalOrders FakeOrders { get; }

        public IUnitOrders Orders => FakeOrders;

        public LootCarrier Carrier { get; } = new LootCarrier();

        /// <summary>The building the unit was last told to garrison; a move order clears it, like leaving.</summary>
        public GarrisonBuilding BoundFor { get; set; }

        public SkillSet Skills { get; set; }

        public bool IsGarrisoned => BoundFor != null;

        public bool IsBoundFor(GarrisonBuilding building)
        {
            return building != null && BoundFor == building;
        }

        public void Garrison(GarrisonBuilding building)
        {
            BoundFor = building;
        }
    }
}
