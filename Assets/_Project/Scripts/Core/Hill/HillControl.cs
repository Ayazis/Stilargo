using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Hill
{
    /// <summary>
    /// King-of-the-hill rules: whoever alone has living units in the zone holds it. While the player holds it,
    /// hold time adds up toward the win; while the rival holds it, the rival's own hold time adds up; a contested
    /// hill counts for nobody. The hill pays no money:
    /// income comes from claimed houses.
    /// </summary>
    public sealed class HillControl
    {
        public HillControl(HillZone zone, HillSettings settings)
        {
            Zone = zone ?? throw new ArgumentNullException(nameof(zone));
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public event Action<HillState> StateChanged;

        /// <summary>Raised once, the moment the player's total hold time reaches the hold duration.</summary>
        public event Action HoldCompleted;

        public HillZone Zone { get; }

        public HillSettings Settings { get; }

        public HillState State { get; private set; } = HillState.Empty;

        /// <summary>Total seconds the player has held the hill, capped at the hold duration.</summary>
        public float HeldSeconds { get; private set; }

        public float RemainingHoldSeconds => Settings.HoldDurationSeconds - HeldSeconds;

        public bool IsHoldComplete => HeldSeconds >= Settings.HoldDurationSeconds;

        /// <summary>Raised once, the moment the rival's total hold time reaches the hold duration.</summary>
        public event Action RivalHoldCompleted;

        /// <summary>
        /// Total seconds the rival has held the hill, capped at the hold duration. Only AI-versus-AI matches let it
        /// decide the match; see <see cref="Match.MatchReferee"/>.
        /// </summary>
        public float RivalHeldSeconds { get; private set; }

        public bool IsRivalHoldComplete => RivalHeldSeconds >= Settings.HoldDurationSeconds;

        /// <summary>True once the rival's hold time can win the match, so the rival has a reason to build it up.</summary>
        public bool CountsRivalHold { get; private set; }

        public void CountRivalHold()
        {
            CountsRivalHold = true;
        }

        /// <param name="playerUnits">Live list; dead units are skipped before their position is read.</param>
        /// <param name="rivalUnits">Live list; dead units are skipped before their position is read.</param>
        public void Tick(float deltaSeconds, IReadOnlyList<ICombatTarget> playerUnits, IReadOnlyList<ICombatTarget> rivalUnits)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be zero or more and finite.");
            }

            if (playerUnits == null)
            {
                throw new ArgumentNullException(nameof(playerUnits));
            }

            if (rivalUnits == null)
            {
                throw new ArgumentNullException(nameof(rivalUnits));
            }

            SetState(StateFor(HasUnitInZone(playerUnits), HasUnitInZone(rivalUnits)));
            if (State == HillState.HeldByPlayer)
            {
                Hold(deltaSeconds);
            }

            if (State == HillState.HeldByRival)
            {
                RivalHold(deltaSeconds);
            }
        }

        private static HillState StateFor(bool isPlayerPresent, bool isRivalPresent)
        {
            if (isPlayerPresent && isRivalPresent)
            {
                return HillState.Contested;
            }

            if (isPlayerPresent)
            {
                return HillState.HeldByPlayer;
            }

            return isRivalPresent ? HillState.HeldByRival : HillState.Empty;
        }

        private bool HasUnitInZone(IReadOnlyList<ICombatTarget> units)
        {
            for (int i = 0; i < units.Count; i++)
            {
                ICombatTarget unit = units[i];
                // IsAlive first: a destroyed Unity unit can no longer report its position.
                if (unit != null && unit.IsAlive && Zone.Contains(unit.Position))
                {
                    return true;
                }
            }

            return false;
        }

        private void SetState(HillState state)
        {
            if (state == State)
            {
                return;
            }

            State = state;
            StateChanged?.Invoke(state);
        }

        private void RivalHold(float deltaSeconds)
        {
            if (IsRivalHoldComplete)
            {
                return;
            }

            RivalHeldSeconds = Math.Min(Settings.HoldDurationSeconds, RivalHeldSeconds + deltaSeconds);
            if (IsRivalHoldComplete)
            {
                RivalHoldCompleted?.Invoke();
            }
        }

        private void Hold(float deltaSeconds)
        {
            if (IsHoldComplete)
            {
                return;
            }

            HeldSeconds = Math.Min(Settings.HoldDurationSeconds, HeldSeconds + deltaSeconds);
            if (IsHoldComplete)
            {
                HoldCompleted?.Invoke();
            }
        }
    }
}
