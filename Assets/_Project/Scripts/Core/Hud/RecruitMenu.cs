using System;
using Stilargo.Core.Recruitment;

namespace Stilargo.Core.Hud
{
    /// <summary>What the recruit button shows and does: trains one soldier at the player's base.</summary>
    public sealed class RecruitMenu
    {
        private const string TitleText = "Recruits";
        private const string ReadyFormat = "Recruit soldier (${0})";
        private const string TrainingFormat = "Training... {0} s";
        private const string CannotAffordFormat = "Need ${0}";
        private const string AtCapacityText = "Barracks full";
        private const string StrengthFormat = "Soldiers: {0} / {1}";

        private readonly Barracks _barracks;

        public RecruitMenu(Barracks barracks)
        {
            _barracks = barracks ?? throw new ArgumentNullException(nameof(barracks));
        }

        public string Title => TitleText;

        public bool CanRecruit => _barracks.Check() == RecruitResult.Recruited;

        public string StrengthText => string.Format(StrengthFormat, _barracks.LivingUnits, _barracks.Settings.MaxLivingUnits);

        public string ButtonText
        {
            get
            {
                switch (_barracks.Check())
                {
                    case RecruitResult.CoolingDown:
                        return string.Format(TrainingFormat, (int)Math.Ceiling(_barracks.CooldownRemainingSeconds));
                    case RecruitResult.CannotAfford:
                        return string.Format(CannotAffordFormat, _barracks.Settings.CostMoney);
                    case RecruitResult.AtCapacity:
                        return AtCapacityText;
                    default:
                        return string.Format(ReadyFormat, _barracks.Settings.CostMoney);
                }
            }
        }

        public RecruitResult Recruit()
        {
            return _barracks.TryRecruit();
        }
    }
}
