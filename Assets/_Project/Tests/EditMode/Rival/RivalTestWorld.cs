using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Combat;
using Stilargo.Core.Economy;
using Stilargo.Core.Fog;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Hill;
using Stilargo.Core.Match;
using Stilargo.Core.Rival;
using Stilargo.Core.Scavenging;
using Stilargo.Core.Territory;
using Stilargo.Tests.EditMode.Combat;
using Stilargo.Tests.EditMode.Fortification;

namespace Stilargo.Tests.EditMode.Rival
{
    /// <summary>
    /// A rival with two units at its start (0, 0), one loot cache at (10, 0), the hill at (0, 40) and the player's
    /// entry at (-50, 0). One free building stands a few metres from the start. The rival sees everything unless a
    /// test hides a spot from <see cref="Sight"/>; player units are added to <see cref="PlayerUnits"/>.
    /// </summary>
    internal sealed class RivalTestWorld
    {
        public const float HillRadius = 4f;
        public const int CacheValue = 30;
        public const float MemorySeconds = 10f;
        public const float MinCommitSeconds = 3f;
        public const float ReconsiderSeconds = 1f;
        public const float MatchTimeLimitSeconds = 600f;
        public const int TownBuildings = 10;

        public static readonly Vector3 Start = Vector3.Zero;
        public static readonly Vector3 CachePosition = new Vector3(10f, 0f, 0f);
        public static readonly Vector3 HillCenter = new Vector3(0f, 0f, 40f);
        public static readonly Vector3 PlayerEntry = new Vector3(-50f, 0f, 0f);

        public RivalTestWorld()
        {
            Units = new[] { new FakeRivalUnit(Start), new FakeRivalUnit(Start) };
            Cache = new LootCache(new WorldPoint(CachePosition.X, CachePosition.Z), CacheValue);
            RivalWallet = new Wallet();
            var scavenging = new ScavengingArea(new[] { Cache }, new DropOff(new WorldPoint(Start.X, Start.Z), RivalWallet), 1f);
            Hill = new HillControl(new HillZone(HillCenter, HillRadius), new HillSettings(HillCenter.X, HillCenter.Z, HillRadius));
            Ledger = FortificationTestHouse.CreateLedger();
            Claim = new HouseClaim(Team.Blue, Ledger);
            RivalClaim = new HouseClaim(Team.Red, Ledger);
            FreeBuilding = FortificationTestHouse.CreateBuilding();
            Settings = new RivalSettings().WithArrivalTolerance(0.5f);
            Settings.Decisions
                .WithTiming(ReconsiderSeconds, MinCommitSeconds, 0.1f)
                .WithAwareness(MemorySeconds, 25f);
            Intel = new RivalIntel(PlayerUnits, Sight, MemorySeconds);
            RivalMap map = new RivalMap(Hill, scavenging, Cover).WithPlayerEntry(PlayerEntry);
            var houses = new RivalHouses(Claim, RivalClaim, new List<GarrisonBuilding> { FreeBuilding });
            Squad = new RivalSquad(Units, Start);
            World = new RivalWorld(Squad, new RivalSurroundings(map, houses, Intel), Settings);
        }

        public FakeRivalUnit[] Units { get; }

        public RivalSquad Squad { get; }

        public LootCache Cache { get; }

        public Wallet RivalWallet { get; }

        public HillControl Hill { get; }

        public HouseLedger Ledger { get; }

        /// <summary>The player's (Blue) houses.</summary>
        public HouseClaim Claim { get; }

        /// <summary>The rival's (Red) houses.</summary>
        public HouseClaim RivalClaim { get; }

        /// <summary>A building nobody has claimed yet, near the rival's start.</summary>
        public GarrisonBuilding FreeBuilding { get; }

        public List<ICombatTarget> PlayerUnits { get; } = new List<ICombatTarget>();

        public FakeVisibilityQuery Sight { get; } = new FakeVisibilityQuery();

        public FakeCoverFinder Cover { get; } = new FakeCoverFinder();

        public RivalIntel Intel { get; }

        public RivalSettings Settings { get; }

        public RivalWorld World { get; }

        public RivalStrategySet Strategies { get; } = new RivalStrategySet();

        /// <summary>A referee for a town of <see cref="TownBuildings"/> buildings and a <see cref="MatchTimeLimitSeconds"/> match.</summary>
        public MatchReferee CreateReferee()
        {
            var clock = new MatchClock(new MatchSettings().WithTimeLimit(MatchTimeLimitSeconds));
            return new MatchReferee(new TerritoryShare(Ledger, TownBuildings), clock, Claim);
        }

        /// <summary>Claims a fresh building for the player.</summary>
        public ClaimedHouse ClaimHouse()
        {
            Claim.TryClaim(FortificationTestHouse.CreateBuilding());
            return Claim.Houses[Claim.Houses.Count - 1];
        }

        /// <summary>Claims a fresh building for the rival.</summary>
        public ClaimedHouse ClaimRivalHouse()
        {
            RivalClaim.TryClaim(FortificationTestHouse.CreateBuilding());
            return RivalClaim.Houses[RivalClaim.Houses.Count - 1];
        }

        /// <summary>Claims a house for the player and destroys it, leaving an unoccupied ruin.</summary>
        public ClaimedHouse CreateRuin()
        {
            ClaimedHouse house = ClaimHouse();
            house.TakeDamage(house.MaxHealth);
            return house;
        }

        public FakeCombatTarget AddPlayerUnit(Vector3 position)
        {
            var unit = new FakeCombatTarget(position, 1f);
            PlayerUnits.Add(unit);
            return unit;
        }

        /// <summary>Lets the rival look around once, so it learns what it can see now.</summary>
        public void Observe()
        {
            Intel.Observe(0f, Ledger.Houses);
        }

        public void PutPlayerOnHill()
        {
            var player = new ICombatTarget[] { new FakeCombatTarget(HillCenter, 1f) };
            Hill.Tick(0f, player, Array.Empty<ICombatTarget>());
        }

        public void ArriveAll()
        {
            foreach (FakeRivalUnit unit in Units)
            {
                if (!unit.Orders.IsIdle)
                {
                    unit.FakeOrders.Arrive();
                }
            }
        }
    }
}
