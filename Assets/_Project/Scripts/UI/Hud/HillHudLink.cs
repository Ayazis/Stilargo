using System;
using Stilargo.Gameplay.Composition;
using Stilargo.Gameplay.Hill;
using UnityEngine;

namespace Stilargo.UI.Hud
{
    /// <summary>
    /// Hands a scenario's goal, or the match timer, the top bar's match lines and the AI switches to the HUD. Gameplay can't reference
    /// the UI assembly, so this lives here and runs between <see cref="HillRivalInstaller"/> and <see cref="HudInstaller"/>.
    /// </summary>
    public sealed class HillHudLink : Installer
    {
        [SerializeField] private HillRivalInstaller _hill;
        [SerializeField] private HudInstaller _hud;

        public override void Install(GameContext context)
        {
            if (_hill == null || _hud == null)
            {
                throw new InvalidOperationException($"{nameof(HillHudLink)} on '{name}' needs the hill installer and the HUD installer.");
            }

            if (_hill.Hill == null)
            {
                throw new InvalidOperationException($"List {nameof(HillRivalInstaller)} before {nameof(HillHudLink)}.");
            }

            // The scenario has its own goal and ending; the match timer and the AI switches mean nothing in it.
            if (_hill.Pharmacy != null)
            {
                _hud.UseMatchReport(_hill.Pharmacy.Report);
                _hud.UseGoalLine(_hill.Pharmacy.Report);
                _hud.UseScavengerTalk(_hill.Pharmacy.ScavengerTalk);
                return;
            }

            _hud.UseHillStatus(new HillStatus(_hill.Referee));
            _hud.UseMatchReport(_hill.MatchReport);
            _hud.UseAiVsAi(_hill.AiVsAi);
            _hud.UseAiProfiles(_hill.RivalProfile, _hill.PlayerAiProfile);
        }
    }
}
