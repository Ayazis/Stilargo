using System;
using Stilargo.Core.Economy;

namespace Stilargo.Core.Recruitment
{
    /// <summary>
    /// Trains new soldiers for one side: each costs money, the next can only follow after a cooldown, and the side's
    /// living soldiers are capped. Money is only taken when a soldier is actually spawned.
    /// </summary>
    public sealed class Barracks
    {
        private readonly Wallet _wallet;
        private readonly IRecruitSpawner _spawner;
        private IRecruitCostModifier _costModifier;

        public Barracks(Wallet wallet, RecruitSettings settings, IRecruitSpawner spawner)
        {
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _spawner = spawner ?? throw new ArgumentNullException(nameof(spawner));
        }

        /// <summary>Raised after a soldier was recruited.</summary>
        public event Action Recruited;

        public RecruitSettings Settings { get; }

        /// <summary>What the next recruit costs: the configured price, scaled by the modifier if there is one.</summary>
        public int CostMoney => _costModifier == null
            ? Settings.CostMoney
            : (int)Math.Ceiling(Settings.CostMoney * _costModifier.CostMultiplier);

        /// <summary>Scales the recruit price, e.g. cheaper while the side holds a tavern.</summary>
        public Barracks WithCostModifier(IRecruitCostModifier modifier)
        {
            _costModifier = modifier ?? throw new ArgumentNullException(nameof(modifier));
            return this;
        }

        public float CooldownRemainingSeconds { get; private set; }

        public int LivingUnits => _spawner.LivingUnits;

        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be zero or more and finite.");
            }

            CooldownRemainingSeconds = Math.Max(0f, CooldownRemainingSeconds - deltaSeconds);
        }

        /// <summary>What <see cref="TryRecruit"/> would return, without recruiting.</summary>
        public RecruitResult Check()
        {
            if (_spawner.LivingUnits >= Settings.MaxLivingUnits)
            {
                return RecruitResult.AtCapacity;
            }

            if (CooldownRemainingSeconds > 0f)
            {
                return RecruitResult.CoolingDown;
            }

            return _wallet.CanAfford(CostMoney) ?RecruitResult.Recruited : RecruitResult.CannotAfford;
        }

        public RecruitResult TryRecruit()
        {
            RecruitResult result = Check();
            if (result != RecruitResult.Recruited)
            {
                return result;
            }

            _wallet.TrySpend(CostMoney);
            _spawner.Spawn();
            CooldownRemainingSeconds = Settings.CooldownSeconds;
            Recruited?.Invoke();
            return RecruitResult.Recruited;
        }
    }
}
