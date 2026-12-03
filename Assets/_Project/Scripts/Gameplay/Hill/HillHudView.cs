using System;
using System.Collections.Generic;
using Stilargo.Core.Fortification;
using Stilargo.Core.Hill;
using Stilargo.Core.Intel;
using Stilargo.Core.Match;
using Stilargo.Core.Rival;
using Stilargo.Core.Territory;
using UnityEngine;

namespace Stilargo.Gameplay.Hill
{
    /// <summary>
    /// Placeholder match HUD in the top-right corner, clear of FL's HUD column on the left: who holds the hill, what
    /// the rival is doing, each side's territory and the final result. FL's HUD shows the match timer through
    /// <see cref="HillStatus"/>.
    /// </summary>
    public sealed class HillHudView : MonoBehaviour
    {
        private const string HillFormat = "Hill: {0}";
        private const string RivalFormat = "Rival: {0}";
        private const string DefeatedRivalText = "wiped out";
        private const string TerritoryFormat = "Territory: you {0} ({1:0%}), rival {2} ({3:0%}) of {4}";
        private const string KnownTerritoryFormat = "Territory: you {0} ({1:0%}), rival {2}+ known of {3}";
        private const int ResultFontSize = 22;

        private static readonly IReadOnlyDictionary<MatchEnding, string> EndingTexts = new Dictionary<MatchEnding, string>
        {
            { MatchEnding.PlayerTookEveryBuilding, "You own the whole town. You win!" },
            { MatchEnding.RivalTookEveryBuilding, "The rival owns the whole town. You lose." },
            { MatchEnding.PlayerHadMoreTerritory, "Time's up: most territory. You win!" },
            { MatchEnding.RivalHadAtLeastAsMuchTerritory, "Time's up: not enough territory. You lose." },
            { MatchEnding.PlayerWipedOut, "No buildings, no soldiers. You lose." },
        };

        [SerializeField] private float _width = 360f;
        [SerializeField] private float _lineHeight = 24f;
        [SerializeField] private float _margin = 10f;
        [SerializeField] private Vector2 _resultSize = new Vector2(420f, 40f);

        private HillControl _hill;
        private RivalBrain _rival;
        private MatchReferee _referee;
        private GUIStyle _resultStyle;
        private OwnershipIntel _playerIntel;

        public void Construct(HillControl hill, RivalBrain rival, MatchReferee referee)
        {
            if (_hill != null)
            {
                throw new InvalidOperationException($"{nameof(HillHudView)} is already constructed.");
            }

            _hill = hill ?? throw new ArgumentNullException(nameof(hill));
            _rival = rival ?? throw new ArgumentNullException(nameof(rival));
            _referee = referee ?? throw new ArgumentNullException(nameof(referee));
        }

        /// <summary>While the match runs, the rival's territory shows only as far as the player knows its buildings.</summary>
        public void UseOwnershipIntel(OwnershipIntel playerIntel)
        {
            _playerIntel = playerIntel ?? throw new ArgumentNullException(nameof(playerIntel));
        }

        private void OnGUI()
        {
            if (_hill == null)
            {
                return;
            }

            float left = Screen.width - _width - _margin;
            GUI.Label(new Rect(left, _margin, _width, _lineHeight), HillLine());
            GUI.Label(new Rect(left, _margin + _lineHeight, _width, _lineHeight), string.Format(RivalFormat, RivalLine()));
            GUI.Label(new Rect(left, _margin + (2f * _lineHeight), _width, _lineHeight), TerritoryLine());
            if (_referee.IsDecided)
            {
                DrawResult();
            }
        }

        private string HillLine()
        {
            return string.Format(HillFormat, StateText(_hill.State));
        }

        private string TerritoryLine()
        {
            TerritoryShare territory = _referee.Territory;
            if (_playerIntel != null && !_referee.IsDecided)
            {
                return string.Format(
                    KnownTerritoryFormat,
                    territory.OwnedBy(Team.Blue),
                    territory.ShareOf(Team.Blue),
                    _playerIntel.CountKnownOwnedBy(Team.Red),
                    territory.BuildingCount);
            }

            return string.Format(
                TerritoryFormat,
                territory.OwnedBy(Team.Blue),
                territory.ShareOf(Team.Blue),
                territory.OwnedBy(Team.Red),
                territory.ShareOf(Team.Red),
                territory.BuildingCount);
        }

        private string RivalLine()
        {
            if (_rival.IsDefeated)
            {
                return DefeatedRivalText;
            }

            return _rival.Current == null ? string.Empty : _rival.Current.Name;
        }

        private void DrawResult()
        {
            if (_resultStyle == null)
            {
                _resultStyle = new GUIStyle(GUI.skin.box) { fontSize = ResultFontSize, alignment = TextAnchor.MiddleCenter };
            }

            var area = new Rect((Screen.width - _resultSize.x) / 2f, (Screen.height - _resultSize.y) / 2f, _resultSize.x, _resultSize.y);
            GUI.Box(area, EndingTexts[_referee.Ending], _resultStyle);
        }

        private static string StateText(HillState state)
        {
            switch (state)
            {
                case HillState.HeldByPlayer:
                    return "held by you";
                case HillState.HeldByRival:
                    return "held by the rival";
                case HillState.Contested:
                    return "contested";
                default:
                    return "free";
            }
        }
    }
}
