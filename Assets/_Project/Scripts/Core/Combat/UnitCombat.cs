using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Combat.Stances;
using Stilargo.Core.Combat.Targeting;

namespace Stilargo.Core.Combat
{
    /// <summary>
    /// One unit's combat decisions: picks a target, consults its stance and fires its weapon.
    /// </summary>
    public sealed class UnitCombat
    {
        private readonly Weapon _weapon;
        private readonly ITargetPriority _priority;
        private readonly CombatAwareness _awareness;
        private readonly List<ICombatTarget> _visibleEnemies = new List<ICombatTarget>();
        private HashSet<ICombatTarget> _seenLastTick = new HashSet<ICombatTarget>();
        private HashSet<ICombatTarget> _seenThisTick = new HashSet<ICombatTarget>();
        private ITargetFilter _filter = new AllowAllTargets();

        public UnitCombat(Weapon weapon, ITargetPriority priority, CombatAwareness awareness)
        {
            _weapon = weapon ?? throw new ArgumentNullException(nameof(weapon));
            _priority = priority ?? throw new ArgumentNullException(nameof(priority));
            _awareness = awareness ?? throw new ArgumentNullException(nameof(awareness));

            if (weapon.Settings.Range > awareness.SightRange)
            {
                throw new ArgumentException("Weapon range must not exceed sight range.", nameof(weapon));
            }
        }

        public event Action<IStance> StanceChanged;

        /// <summary>Raised when the weapon actually hit a target.</summary>
        public event Action<ICombatTarget> Fired;

        /// <summary>Raised when the weapon fired at a target but missed.</summary>
        public event Action<ICombatTarget> Missed;

        /// <summary>Raised when an enemy comes into view that this unit did not see on its previous tick.</summary>
        public event Action<ICombatTarget> EnemySighted;

        /// <summary>Null until <see cref="SetStance"/> is called.</summary>
        public IStance Stance { get; private set; }

        /// <summary>What the unit gains from where it stands; <see cref="PositionBonus.None"/> until set.</summary>
        public PositionBonus Bonus { get; private set; } = PositionBonus.None;

        public CombatProtection Protection => Bonus.Protection;

        /// <summary>How far the unit notices enemies now, bonuses included.</summary>
        public float EffectiveSightRange => _awareness.EffectiveSightRange;

        public StealthMovement Movement { get; } = new StealthMovement();

        /// <summary>An unarmed soldier still sees enemies but never fires at or chases them.</summary>
        public bool IsArmed { get; private set; } = true;

        public void Disarm()
        {
            IsArmed = false;
        }

        public void Arm()
        {
            IsArmed = true;
        }

        /// <summary>Adds a check every enemy in sight range must also pass to be seen; without it all of them are.</summary>
        public void UseTargetFilter(ITargetFilter filter)
        {
            _filter = filter ?? throw new ArgumentNullException(nameof(filter));
        }

        public void SetPositionBonus(PositionBonus bonus)
        {
            _weapon.SetRangeBonus(bonus.RangeMetres);
            _awareness.SetSightBonus(bonus.SightMetres);
            Bonus = bonus;
        }

        public void SetSkillBonus(SkillCombatBonus bonus)
        {
            _weapon.SetHitChanceBonus(bonus.HitChance);
            _awareness.SetSkillSightBonus(bonus.SightMetres);
        }

        /// <summary>What impairments (injury, suppression) do to this unit's aim; 1 means no effect.</summary>
        public void SetHitChanceMultiplier(float multiplier)
        {
            _weapon.SetHitChanceMultiplier(multiplier);
        }

        public void SetStance(IStance stance)
        {
            Stance = stance ?? throw new ArgumentNullException(nameof(stance));
            StanceChanged?.Invoke(stance);
        }

        public CombatCommand Tick(float deltaSeconds, CombatSituation situation)
        {
            if (Stance == null)
            {
                throw new InvalidOperationException("Set a stance before ticking combat.");
            }

            _weapon.Tick(deltaSeconds);
            ICombatTarget target = ChooseVisibleTarget(situation);

            if (!IsArmed || Movement.IsSneaking)
            {
                return situation.IsFollowingMoveOrder ? CombatCommand.FollowOrders : CombatCommand.Idle;
            }

            if (situation.IsFollowingMoveOrder)
            {
                TryFireAt(situation.UnitPosition, target);
                return CombatCommand.FollowOrders;
            }

            return ApplyStance(situation, target);
        }

        private CombatCommand ApplyStance(CombatSituation situation, ICombatTarget target)
        {
            StanceTarget stanceTarget = ToStanceTarget(situation.UnitPosition, target);
            StanceContext context = new StanceContext(situation.UnitPosition, situation.Anchor, stanceTarget);

            switch (Stance.Decide(context))
            {
                case StanceAction.Fire:
                    return FireCommand(situation.UnitPosition, target);
                case StanceAction.Chase:
                    return ChaseCommand(target);
                case StanceAction.ReturnToAnchor:
                    return CombatCommand.MoveTo(situation.Anchor);
                default:
                    return CombatCommand.Idle;
            }
        }

        private CombatCommand FireCommand(Vector3 unitPosition, ICombatTarget target)
        {
            if (target == null)
            {
                return CombatCommand.Idle;
            }

            TryFireAt(unitPosition, target);
            return CombatCommand.Fire;
        }

        private static CombatCommand ChaseCommand(ICombatTarget target)
        {
            if (target == null)
            {
                return CombatCommand.Idle;
            }

            return CombatCommand.MoveTo(target.Position);
        }

        private void TryFireAt(Vector3 unitPosition, ICombatTarget target)
        {
            if (target == null)
            {
                return;
            }

            FireOutcome outcome = _weapon.TryFire(unitPosition, target);

            if (outcome == FireOutcome.Hit)
            {
                Fired?.Invoke(target);
            }
            else if (outcome == FireOutcome.Missed)
            {
                Missed?.Invoke(target);
            }
        }

        private StanceTarget ToStanceTarget(Vector3 unitPosition, ICombatTarget target)
        {
            if (target == null)
            {
                return StanceTarget.None;
            }

            return StanceTarget.At(target.Position, _weapon.IsInRange(unitPosition, target.Position));
        }

        private ICombatTarget ChooseVisibleTarget(CombatSituation situation)
        {
            _visibleEnemies.Clear();

            for (int i = 0; i < situation.Enemies.Count; i++)
            {
                ICombatTarget enemy = situation.Enemies[i];
                if (IsVisibleAndAlive(situation.UnitPosition, enemy))
                {
                    _visibleEnemies.Add(enemy);
                }
            }

            ReportNewSightings();
            return _priority.Choose(situation.UnitPosition, _visibleEnemies);
        }

        private void ReportNewSightings()
        {
            _seenThisTick.Clear();
            foreach (ICombatTarget enemy in _visibleEnemies)
            {
                _seenThisTick.Add(enemy);
                if (!_seenLastTick.Contains(enemy))
                {
                    EnemySighted?.Invoke(enemy);
                }
            }

            HashSet<ICombatTarget> previous = _seenLastTick;
            _seenLastTick = _seenThisTick;
            _seenThisTick = previous;
        }

        private bool IsVisibleAndAlive(Vector3 unitPosition, ICombatTarget enemy)
        {
            if (enemy == null || !enemy.IsAlive)
            {
                return false;
            }

            return _awareness.CanSee(unitPosition, enemy.Position) && _filter.Allows(unitPosition, enemy);
        }
    }
}
