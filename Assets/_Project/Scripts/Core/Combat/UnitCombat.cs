using System;
using System.Collections.Generic;
using System.Numerics;
using Stilargo.Core.Combat.Stances;
using Stilargo.Core.Combat.Targeting;
using Stilargo.Core.Mutants;

namespace Stilargo.Core.Combat
{
    /// <summary>
    /// One unit's combat decisions: picks a target, consults its stance and fires its weapon.
    /// </summary>
    public sealed class UnitCombat
    {
        private readonly Weapon _weapon;
        private readonly WeaponSettings _rifle;
        private WeaponSettings _pistol;
        private bool _isArmed = true;
        private const float PistolRange = 8f;
        private const float PistolCooldown = 0.65f;
        private const float PistolDamage = 15f;
        private const float StrikeCooldown = 1f;
        private const float StrikeNoise = 4f;
        private float _strikeLeft;
        private readonly AttackWindup _windup = new AttackWindup();
        private Equipment _attackWeapon;
        private float _mutantSwing;
        private readonly ITargetPriority _priority;
        private readonly CombatAwareness _awareness;
        private readonly List<ICombatTarget> _visibleEnemies = new List<ICombatTarget>();
        private HashSet<ICombatTarget> _seenLastTick = new HashSet<ICombatTarget>();
        private HashSet<ICombatTarget> _seenThisTick = new HashSet<ICombatTarget>();
        private ITargetFilter _filter = new AllowAllTargets();

        public UnitCombat(Weapon weapon, ITargetPriority priority, CombatAwareness awareness)
        {
            _weapon = weapon ?? throw new ArgumentNullException(nameof(weapon));
            _rifle = weapon.Settings;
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

        public SurvivorGear Gear { get; private set; }
        public bool IsArmed => Gear == null ? _isArmed : Gear.Equipped != Equipment.Melee;
        public bool HasRifle => Gear == null ? _isArmed : Gear.HasRifle;
        public float StrikeLeft => _strikeLeft;
        public bool IsWindingUp => _windup.IsPending;
        public bool CanUseHands => Gear != null && !Gear.IsReloading && _strikeLeft <= 0f && !IsWindingUp;
        public HitReaction Reaction { get; private set; }
        public event Action<ICombatTarget> SwingStarted;
        public event Action<Vector3, float> StrikeNoiseMade;
        public event Action<Vector3> Struck;
        public event Action<HandAction, Vector3> HandsUsed;

        public void UseHands(HandAction action, Vector3 target)
        {
            if (action == HandAction.Throw)
            {
                _strikeLeft = ContactTiming.ThrowSeconds;
            }

            HandsUsed?.Invoke(action, target);
        }

        public void ReactToHits(HitReaction reaction)
        {
            Reaction = reaction ?? throw new ArgumentNullException(nameof(reaction));
        }

        public void UseMutantAttacks()
        {
            _mutantSwing = ContactTiming.MutantSwing(_weapon.Settings.CooldownSeconds);
        }

        /// <summary>
        /// Being hit blows a low posture's cover, which would otherwise hold fire, so an idle unit fights back. A unit
        /// following a move order keeps going: the player's instruction comes first.
        /// </summary>
        public void RespondToAttack(bool isFollowingMoveOrder)
        {
            if (!isFollowingMoveOrder)
            {
                Movement.Choose(Posture.Standing);
            }
        }

        public void Interrupt()
        {
            _windup.Cancel();
        }

        public bool CanAmbush => Gear != null && Gear.HasKnife && Gear.Equipped == Equipment.Melee && Movement.IsSneaking;

        public void Carry(SurvivorGear gear)
        {
            Gear = gear ?? throw new ArgumentNullException(nameof(gear));
            _pistol = new WeaponSettings(PistolDamage, Math.Min(_rifle.Range, PistolRange), PistolCooldown)
                .WithHitChance(_rifle.HitChance);
        }

        public void Disarm()
        {
            _isArmed = false;
            Gear?.Equip(Equipment.Melee);
        }

        public void Arm()
        {
            _isArmed = true;
            Gear?.TakeRifle();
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
            _strikeLeft = Math.Max(0f, _strikeLeft - deltaSeconds);
            Reaction?.Tick(deltaSeconds);
            if (Gear != null)
            {
                if (Gear.IsReloading || Gear.Equipped != _attackWeapon)
                {
                    Interrupt();
                }

                Gear.Tick(deltaSeconds);
                if (Gear.Equipped != Equipment.Melee && Gear.Loaded == 0)
                {
                    Gear.Reload();
                }

                _weapon.Settings = Gear.Equipped == Equipment.Pistol ? _pistol : _rifle;
            }

            _windup.Tick(deltaSeconds, situation.UnitPosition);
            ICombatTarget target = ChooseVisibleTarget(situation);
            if (IsWindingUp || Reaction != null && Reaction.IsActive)
            {
                return situation.IsFollowingMoveOrder ? CombatCommand.FollowOrders : CombatCommand.Idle;
            }

            if (Gear != null && !Movement.IsSneaking && !situation.IsFollowingMoveOrder && !Gear.IsReloading && !Gear.CanShoot)
            {
                DefendUpClose(situation.UnitPosition);
                return CombatCommand.Idle;
            }

            if (!IsArmed || Movement.IsSneaking || _strikeLeft > 0f || Gear != null && !Gear.CanShoot)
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

        // Fists and knives are the last resort: while any gun has rounds, the soldier draws it instead.
        private void DefendUpClose(Vector3 position)
        {
            ICombatTarget attacker = NearestInReach(position);
            if (attacker != null && !Gear.TryDrawGun())
            {
                TryStrike(position, attacker);
            }
        }

        public ICombatTarget NearestInReach(Vector3 origin)
        {
            if (!CanUseHands || !_weapon.IsReady)
            {
                return null;
            }

            float reach = Gear.Settings.Reach;
            ICombatTarget closest = null;
            foreach (ICombatTarget enemy in _visibleEnemies)
            {
                if (!(enemy is IStealthTarget) || !IsVisibleAndAlive(origin, enemy))
                {
                    continue;
                }

                float distance = Vector3.Distance(origin, enemy.Position);
                if (distance <= reach)
                {
                    reach = distance;
                    closest = enemy;
                }
            }

            return closest;
        }

        public bool TryStrike(Vector3 origin, ICombatTarget target)
        {
            if (target == null || target != NearestInReach(origin))
            {
                return false;
            }

            float damage = Gear.HasKnife ? Gear.Settings.KnifeDamage : Gear.Settings.PunchDamage;
            HandAction action = Gear.HasKnife ? HandAction.Slash : HandAction.Punch;
            Strike(action, target, point =>
            {
                if (!InReach(point, target))
                {
                    return;
                }

                Vector3 contact = target.Position;
                target.TakeDamage(damage);
                Struck?.Invoke(contact);
                StrikeNoiseMade?.Invoke(contact, StrikeNoise);
            });
            return true;
        }

        private bool InReach(Vector3 origin, ICombatTarget target)
        {
            return IsVisibleAndAlive(origin, target) && Vector3.Distance(origin, target.Position) <= Gear.Settings.Reach;
        }

        /// <summary>The order checks the original mutant's facing and awareness again at contact.</summary>
        public bool TryAmbush(Vector3 origin, ICombatTarget target, Func<float> exposedHealth)
        {
            if (!CanAmbush || target == null || target != NearestInReach(origin))
            {
                return false;
            }

            Strike(HandAction.Takedown, target, point =>
            {
                float damage = CanAmbush && InReach(point, target) ? exposedHealth() : 0f;
                if (damage > 0f)
                {
                    Vector3 contact = target.Position;
                    target.TakeDamage(damage);
                    Struck?.Invoke(contact);
                }
            });
            return true;
        }

        public bool TryKnockOut(ICombatTarget target, Action tryFinish)
        {
            if (!CanUseHands || target == null || !target.IsAlive)
            {
                return false;
            }

            Strike(HandAction.Punch, target, point => tryFinish());
            return true;
        }

        private void Strike(HandAction action, ICombatTarget target, Action<Vector3> finish)
        {
            float delay = ContactTiming.ContactSeconds(action);
            _attackWeapon = Gear.Equipped;
            _strikeLeft = action == HandAction.Takedown ? ContactTiming.TakedownSeconds : StrikeCooldown;
            _windup.Start(delay, finish);
            UseHands(action, target.Position);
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

            if (_mutantSwing > 0f)
            {
                StartLunge(unitPosition, target);
                return;
            }

            FireOutcome outcome = _weapon.TryFire(unitPosition, target);
            if (outcome != FireOutcome.NotFired)
            {
                Gear?.SpendShot();
            }

            ReportShot(target, outcome);
        }

        private void StartLunge(Vector3 origin, ICombatTarget target)
        {
            if (Vector3.Distance(origin, target.Position) > _weapon.EffectiveRange)
            {
                return;
            }

            _strikeLeft = Math.Max(_mutantSwing, _weapon.Settings.CooldownSeconds);
            _windup.Start(_mutantSwing * ContactTiming.MutantPhase, point =>
            {
                if (IsVisibleAndAlive(point, target) && Vector3.Distance(point, target.Position) <= _weapon.EffectiveRange)
                {
                    ReportShot(target, _weapon.ResolveContact(target));
                }
            });
            SwingStarted?.Invoke(target);
        }

        private void ReportShot(ICombatTarget target, FireOutcome outcome)
        {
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
