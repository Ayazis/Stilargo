using System;
using System.Linq;
using Stilargo.Core.Fog;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// The rival's commander. Every frame it updates what it has seen, picks up and delivers loot by proximity,
    /// pulls badly hurt units back and runs the current strategy. At a steady pace it weighs every strategy and
    /// switches to a clearly better one, and decides what to buy.
    /// </summary>
    public sealed class RivalBrain : IRivalPlan
    {
        private readonly RivalWorld _world;
        private readonly RivalStrategySet _strategies;
        private readonly IRivalSpender _spender;
        private readonly RivalWoundedRetreat _woundedRetreat = new RivalWoundedRetreat();
        private readonly RivalRescue _rescue = new RivalRescue();
        private float _secondsSinceSwitch;
        private float _secondsUntilReconsider;

        public RivalBrain(RivalWorld world, RivalStrategySet strategies, IRivalSpender spender)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _strategies = strategies ?? throw new ArgumentNullException(nameof(strategies));
            _spender = spender ?? throw new ArgumentNullException(nameof(spender));
        }

        public event Action<IRivalStrategy> StrategyChanged;

        /// <summary>Living soldiers held back from the strategies, e.g. too hurt to fight.</summary>
        public int WithdrawnCount => _world.Squad.WithdrawnCount;

        /// <summary>Soldiers lying downed right now.</summary>
        public int DownedCount => _world.Squad.Units.Count(unit => unit.IsDown);

        /// <summary>Downed soldiers a teammate is on the way to or carrying.</summary>
        public int RescueCount => _rescue.ActiveCount;

        /// <summary>Null until <see cref="Start"/>.</summary>
        public IRivalStrategy Current { get; private set; }

        /// <summary>True once every unit of the squad is dead; the brain then gives no more orders.</summary>
        public bool IsDefeated => !_world.Squad.HasAliveUnits;

        public string PlanName => Current == null ? string.Empty : Current.Name;

        /// <summary>Starts with whichever strategy scores best right away.</summary>
        public void Start()
        {
            if (Current != null)
            {
                throw new InvalidOperationException("The rival brain has already started.");
            }

            Observe(0f);
            SwitchTo(Best(out _));
            _secondsUntilReconsider = _world.Settings.Decisions.ReconsiderSeconds;
        }

        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be zero or more and finite.");
            }

            if (Current == null)
            {
                throw new InvalidOperationException("Start the rival brain before ticking it.");
            }

            if (IsDefeated)
            {
                return;
            }

            _world.AddTime(deltaSeconds);
            Observe(deltaSeconds);
            Scavenge();
            _rescue.Tick(_world);
            _woundedRetreat.Tick(_world);
            _secondsSinceSwitch += deltaSeconds;
            _secondsUntilReconsider -= deltaSeconds;
            if (_secondsUntilReconsider <= 0f)
            {
                _secondsUntilReconsider = _world.Settings.Decisions.ReconsiderSeconds;
                Reconsider();
                _spender.Spend(_world);
            }

            Current.Tick(_world, deltaSeconds);
        }

        private void Observe(float deltaSeconds)
        {
            _world.Surroundings.Intel.Observe(deltaSeconds, _world.Surroundings.Houses.Ledger);
        }

        // A strategy with nothing left to do gives way at once; otherwise the rival sticks with it for a while and
        // only swaps for one that is clearly better, so it does not flip-flop on small changes.
        private void Reconsider()
        {
            IRivalStrategy best = Best(out float bestScore);
            if (best == Current)
            {
                return;
            }

            RivalDecisionSettings decisions = _world.Settings.Decisions;
            float currentScore = Current.Score(_world);
            bool isCurrentPointless = currentScore <= 0f;
            bool isClearlyBetter = _secondsSinceSwitch >= decisions.MinCommitSeconds && bestScore > currentScore + decisions.SwitchMargin;
            if ((isCurrentPointless && bestScore > 0f) || isClearlyBetter)
            {
                SwitchTo(best);
            }
        }

        private IRivalStrategy Best(out float bestScore)
        {
            IRivalStrategy best = _strategies.All[0];
            bestScore = best.Score(_world);
            foreach (IRivalStrategy strategy in _strategies.All)
            {
                float score = strategy.Score(_world);
                if (score > bestScore)
                {
                    best = strategy;
                    bestScore = score;
                }
            }

            return best;
        }

        private void Scavenge()
        {
            foreach (IRivalUnit unit in _world.Squad.Units)
            {
                if (unit.IsAlive)
                {
                    _world.Surroundings.Scavenging.Visit(unit.Carrier, new WorldPoint(unit.Position.X, unit.Position.Z));
                }
            }
        }

        private void SwitchTo(IRivalStrategy strategy)
        {
            Current = strategy;
            _secondsSinceSwitch = 0f;
            Current.Enter(_world);
            StrategyChanged?.Invoke(Current);
        }
    }
}
