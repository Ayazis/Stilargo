using System;
using Stilargo.Core.Hill;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// The hill as one side's commander sees it: how close it is to winning by the hill, how close the other side
    /// is, and who stands there now. The same hill reads the other way round for the other side.
    /// </summary>
    public sealed class HillStanding
    {
        private readonly HillControl _hill;
        private readonly bool _isPlayerSide;

        private HillStanding(HillControl hill, bool isPlayerSide)
        {
            _hill = hill ?? throw new ArgumentNullException(nameof(hill));
            _isPlayerSide = isPlayerSide;
        }

        /// <summary>The hill seen by the rival (Red), the side that normally plays against the player.</summary>
        public static HillStanding ForRival(HillControl hill)
        {
            return new HillStanding(hill, false);
        }

        /// <summary>The hill seen by an AI commanding the player's side (Blue).</summary>
        public static HillStanding ForPlayer(HillControl hill)
        {
            return new HillStanding(hill, true);
        }

        /// <summary>This side's hold progress, 0 to 1; 0 while its hold cannot win the match.</summary>
        public float OwnProgress => _isPlayerSide ? PlayerProgress : RivalProgress;

        /// <summary>The other side's hold progress, 0 to 1; 0 while its hold cannot win the match.</summary>
        public float EnemyProgress => _isPlayerSide ? RivalProgress : PlayerProgress;

        /// <summary>True while only this side stands on the hill.</summary>
        public bool IsHolding => _hill.State == (_isPlayerSide ? HillState.HeldByPlayer : HillState.HeldByRival);

        /// <summary>True while the other side stands on the hill, alone or contesting it.</summary>
        public bool IsEnemyThere =>
            _hill.State == HillState.Contested || _hill.State == (_isPlayerSide ? HillState.HeldByRival : HillState.HeldByPlayer);

        private float PlayerProgress => _hill.HeldSeconds / _hill.Settings.HoldDurationSeconds;

        private float RivalProgress => _hill.CountsRivalHold ? _hill.RivalHeldSeconds / _hill.Settings.HoldDurationSeconds : 0f;
    }
}
