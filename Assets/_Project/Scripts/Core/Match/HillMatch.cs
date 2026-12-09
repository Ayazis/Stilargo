using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Hill;
using Stilargo.Core.Rival;

namespace Stilargo.Core.Match
{
    /// <summary>
    /// One frame of the territory match: the clock, the hill and its reward, the referee, then the rival and, in AI-versus-AI mode, the AI that
    /// commands the player's side. All stop once the referee has decided.
    /// </summary>
    public sealed class HillMatch
    {
        private readonly RivalBrain _rival;

        public HillMatch(HillControl hill, RivalBrain rival, MatchReferee referee)
        {
            Hill = hill ?? throw new ArgumentNullException(nameof(hill));
            _rival = rival ?? throw new ArgumentNullException(nameof(rival));
            Referee = referee ?? throw new ArgumentNullException(nameof(referee));
        }

        public HillControl Hill { get; }

        public MatchReferee Referee { get; }

        /// <summary>Hands the player's side to an AI while on; null when the match has no AI for that side.</summary>
        public AiVsAiSwitch PlayerCommander { get; private set; }

        /// <summary>Pays whoever holds the hill; null when the hill pays nothing.</summary>
        public HillReward HillReward { get; private set; }

        /// <summary>Pays the hill's holder each frame, right after the hill has worked out who holds it.</summary>
        public HillMatch WithHillReward(HillReward reward)
        {
            HillReward = reward ?? throw new ArgumentNullException(nameof(reward));
            return this;
        }

        /// <summary>Lets an AI command the player's side while the switch is on; it is ticked right after the rival.</summary>
        public HillMatch WithPlayerCommander(AiVsAiSwitch commander)
        {
            if (commander == null)
            {
                throw new ArgumentNullException(nameof(commander));
            }

            if (commander.Commander == _rival)
            {
                throw new ArgumentException("The player's side needs its own commander, not the rival's.", nameof(commander));
            }

            PlayerCommander = commander;
            return this;
        }

        public void Tick(float deltaSeconds, IReadOnlyList<ICombatTarget> playerUnits, IReadOnlyList<ICombatTarget> rivalUnits)
        {
            if (Referee.IsDecided)
            {
                return;
            }

            Referee.Clock.Tick(deltaSeconds);
            if (Hill.Settings.IsEnabled)
            {
                Hill.Tick(deltaSeconds, playerUnits, rivalUnits);
            }

            if (HillReward != null)
            {
                HillReward.Tick(deltaSeconds);
            }

            Referee.Review(playerUnits);
            if (Referee.IsDecided)
            {
                return;
            }

            _rival.Tick(deltaSeconds);
            if (PlayerCommander != null)
            {
                PlayerCommander.Tick(deltaSeconds);
            }
        }
    }
}
