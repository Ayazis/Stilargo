using System;
using System.Collections.Generic;
using System.Globalization;
using Stilargo.Core.Fortification;
using Stilargo.Core.Hill;
using Stilargo.Core.Intel;
using Stilargo.Core.Match;
using Stilargo.Core.Rival;
using Stilargo.Core.Territory;

namespace Stilargo.Core.Hud
{
    /// <summary>
    /// The top bar's match lines: each side's territory (the rival's only as far as the player knows it until the
    /// match is decided), who stands on the hill, both AI plans while the player's side is under AI command, and why
    /// the match ended.
    /// </summary>
    public sealed class MatchReport : IMatchReport
    {
        public const string DefeatedPlan = "wiped out";
        private const string TerritoryFormat = "Territory: you {0} ({1}) · rival {2} ({3}) · of {4}";
        private const string KnownTerritoryFormat = "Territory: you {0} ({1}) · rival {2}+ known · of {3}";
        private const string HillFormat = "Hill: {0}";
        private const string PlansFormat = "Plans: you {0} · rival {1}";
        private const string PercentFormat = "0%";

        private static readonly IReadOnlyDictionary<HillState, string> HillTexts = new Dictionary<HillState, string>
        {
            { HillState.Empty, "free" },
            { HillState.HeldByPlayer, "held by you" },
            { HillState.HeldByRival, "held by the rival" },
            { HillState.Contested, "contested" },
        };

        private static readonly IReadOnlyDictionary<MatchEnding, string> EndingTexts = new Dictionary<MatchEnding, string>
        {
            { MatchEnding.PlayerTookEveryBuilding, "You own the whole town. You win!" },
            { MatchEnding.RivalTookEveryBuilding, "The rival owns the whole town. You lose." },
            { MatchEnding.PlayerHadMoreTerritory, "Time's up: most territory. You win!" },
            { MatchEnding.RivalHadAtLeastAsMuchTerritory, "Time's up: not enough territory. You lose." },
            { MatchEnding.PlayerWipedOut, "No buildings, no soldiers. You lose." },
        };

        private readonly MatchReferee _referee;
        private readonly HillControl _hill;
        private readonly IRivalPlan _rival;
        private OwnershipIntel _playerIntel;
        private IAiVsAiToggle _aiVsAi;
        private IRivalPlan _playerCommander;

        public MatchReport(MatchReferee referee, HillControl hill, IRivalPlan rival)
        {
            _referee = referee ?? throw new ArgumentNullException(nameof(referee));
            _hill = hill ?? throw new ArgumentNullException(nameof(hill));
            _rival = rival ?? throw new ArgumentNullException(nameof(rival));
        }

        public bool IsActive => true;

        public bool IsDecided => _referee.IsDecided;

        /// <summary>While the match runs, the rival's territory shows only as far as the player knows its buildings.</summary>
        public MatchReport WithOwnershipIntel(OwnershipIntel playerIntel)
        {
            _playerIntel = playerIntel ?? throw new ArgumentNullException(nameof(playerIntel));
            return this;
        }

        /// <summary>Shows both sides' plans while the AI commands the player's side.</summary>
        public MatchReport WithAiVsAi(IAiVsAiToggle aiVsAi, IRivalPlan playerCommander)
        {
            _aiVsAi = aiVsAi ?? throw new ArgumentNullException(nameof(aiVsAi));
            _playerCommander = playerCommander ?? throw new ArgumentNullException(nameof(playerCommander));
            return this;
        }

        public string TerritoryText()
        {
            TerritoryShare territory = _referee.Territory;
            string ownCount = territory.OwnedBy(Team.Blue).ToString(CultureInfo.InvariantCulture);
            string ownShare = Percent(territory.ShareOf(Team.Blue));
            if (_playerIntel != null && !_referee.IsDecided)
            {
                return string.Format(CultureInfo.InvariantCulture, KnownTerritoryFormat, ownCount, ownShare, _playerIntel.CountKnownOwnedBy(Team.Red), territory.BuildingCount);
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                TerritoryFormat,
                ownCount,
                ownShare,
                territory.OwnedBy(Team.Red),
                Percent(territory.ShareOf(Team.Red)),
                territory.BuildingCount);
        }

        public string HillText()
        {
            if (!_hill.Settings.IsEnabled)
            {
                return string.Empty;
            }

            return string.Format(HillFormat, HillTexts[_hill.State]);
        }

        public string PlanText()
        {
            if (_aiVsAi == null || !_aiVsAi.IsOn)
            {
                return string.Empty;
            }

            return string.Format(PlansFormat, PlanOf(_playerCommander), PlanOf(_rival));
        }

        public string ResultText()
        {
            return _referee.IsDecided ? EndingTexts[_referee.Ending] : string.Empty;
        }

        private static string PlanOf(IRivalPlan plan)
        {
            return plan.IsDefeated ? DefeatedPlan : plan.PlanName;
        }

        private static string Percent(float share)
        {
            return share.ToString(PercentFormat, CultureInfo.InvariantCulture);
        }
    }
}
