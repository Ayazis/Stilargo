using System;
using System.Numerics;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Combat
{
    /// <summary>
    /// One soldier's standing order to kill a calm victim: crouch, walk into its blind spot and stab at the first
    /// opening. Any other order, a change of weapon or standing up calls it off.
    /// </summary>
    public sealed class TakedownPursuit
    {
        private const float RepathMetres = 0.2f;

        private readonly ISelectable _soldier;
        private readonly UnitCombat _combat;
        private readonly ITakedownVictim _victim;
        private readonly StealthSettings _settings;
        private readonly StealthActions _actions;
        private Vector3? _destination;
        private int _ordersGiven;
        private float _stalledSeconds;

        public TakedownPursuit(ISelectable soldier, UnitCombat combat, ITakedownVictim victim, StealthSettings settings)
        {
            _soldier = soldier ?? throw new ArgumentNullException(nameof(soldier));
            _combat = combat ?? throw new ArgumentNullException(nameof(combat));
            _victim = victim ?? throw new ArgumentNullException(nameof(victim));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _actions = new StealthActions(settings);
            if (!_combat.Movement.IsSneaking)
            {
                _combat.Movement.Choose(Posture.Crouched);
            }

            _ordersGiven = soldier.Orders.OrdersGiven;
        }

        /// <summary>Raised when the victim turned or heard something while the blade was swinging.</summary>
        public event Action Missed;

        private bool HasOpening => _victim.IsUnaware
            && _actions.CanReachFromBehind(_soldier.Position, _victim.Target.Position, _victim.Facing);

        private bool IsAtArmsLength =>
            Vector3.Distance(_soldier.Position, _victim.Target.Position) <= _settings.TakedownStrikeMetres;

        public TakedownState Tick(float seconds)
        {
            if (_soldier.Orders.OrdersGiven != _ordersGiven || !_combat.CanAmbush || !_victim.Target.IsAlive)
            {
                return TakedownState.CalledOff;
            }

            if (!_victim.IsUnaware)
            {
                Halt();
                return TakedownState.Noticed;
            }

            if (HasOpening && IsAtArmsLength && _combat.TryAmbush(_soldier.Position, _victim.Target, ExposedHealth))
            {
                _victim.Hold(ContactTiming.ContactSeconds(HandAction.Takedown));
                Halt();
                return TakedownState.Struck;
            }

            Approach();
            _stalledSeconds = _soldier.Orders.IsIdle ? _stalledSeconds + seconds : 0f;
            return _stalledSeconds > _settings.TakedownGiveUpSeconds ? TakedownState.Unreachable : TakedownState.Closing;
        }

        // Checked again when the blade lands: the victim may have turned or heard something during the swing.
        private float ExposedHealth()
        {
            if (HasOpening)
            {
                _victim.TakeDown();
                return _victim.Health;
            }

            Missed?.Invoke();
            return 0f;
        }

        private void Approach()
        {
            Vector3 facing = _victim.Facing;
            var flat = new Vector3(facing.X, 0f, facing.Z);
            Vector3 behind = _victim.Target.Position - flat * _settings.TakedownStandOff;
            if (_destination.HasValue && Vector3.Distance(_destination.Value, behind) <= RepathMetres)
            {
                return;
            }

            _destination = behind;
            _soldier.Orders.MoveTo(behind);
            _ordersGiven = _soldier.Orders.OrdersGiven;
        }

        private void Halt()
        {
            _soldier.Orders.Stop();
        }
    }
}
