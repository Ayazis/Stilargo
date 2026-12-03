using System;
using Stilargo.Core.Economy;
using Stilargo.Core.Soldiers;

namespace Stilargo.Core.Recruitment
{
    /// <summary>
    /// Trains new soldiers for one side at one of three tiers: each costs money, the next can only follow after a
    /// shared cooldown, and the side's living soldiers are capped. Money is only taken when a soldier is actually spawned.
    /// </summary>
    public sealed class Barracks
    {
        private readonly Wallet _wallet;
        private readonly IRecruitSpawner _spawner;
        private readonly RecruitOutfitter _outfitter;
        private IRecruitCostModifier _costModifier;

        public Barracks(Wallet wallet, IRecruitSpawner spawner, RecruitOutfitter outfitter, RecruitSettings settings)
        {
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _spawner = spawner ?? throw new ArgumentNullException(nameof(spawner));
            _outfitter = outfitter ?? throw new ArgumentNullException(nameof(outfitter));
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>Raised after a soldier was recruited, with the new soldier.</summary>
        public event Action<Soldier> Recruited;

        public RecruitSettings Settings { get; }

        public float CooldownRemainingSeconds { get; private set; }

        public int LivingUnits => _spawner.LivingUnits;

        /// <summary>Scales every tier's price, e.g. cheaper while the side holds a tavern.</summary>
        public Barracks WithCostModifier(IRecruitCostModifier modifier)
        {
            _costModifier = modifier ?? throw new ArgumentNullException(nameof(modifier));
            return this;
        }

        /// <summary>What a recruit of this order costs: the tier's price, scaled by the modifier if there is one.</summary>
        public int CostOf(RecruitOrder order)
        {
            int price = Settings.Tier(order.Tier).CostMoney;
            return _costModifier == null ? price : (int)Math.Ceiling(price * _costModifier.CostMultiplier);
        }

        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be zero or more and finite.");
            }

            CooldownRemainingSeconds = Math.Max(0f, CooldownRemainingSeconds - deltaSeconds);
        }

        /// <summary>What <see cref="TryRecruit"/> would return for this order, without recruiting.</summary>
        public RecruitResult Check(RecruitOrder order)
        {
            if (_spawner.LivingUnits >= Settings.MaxLivingUnits)
            {
                return RecruitResult.AtCapacity;
            }

            if (CooldownRemainingSeconds > 0f)
            {
                return RecruitResult.CoolingDown;
            }

            return _wallet.CanAfford(CostOf(order)) ? RecruitResult.Recruited : RecruitResult.CannotAfford;
        }

        public RecruitResult TryRecruit(RecruitOrder order)
        {
            RecruitResult result = Check(order);
            if (result != RecruitResult.Recruited)
            {
                return result;
            }

            _wallet.TrySpend(CostOf(order));
            Soldier soldier = _spawner.Spawn();
            _outfitter.Outfit(soldier, order);
            CooldownRemainingSeconds = Settings.CooldownSeconds;
            Recruited?.Invoke(soldier);
            return RecruitResult.Recruited;
        }
    }
}
