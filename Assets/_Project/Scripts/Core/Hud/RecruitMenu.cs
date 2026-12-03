using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Recruitment;
using Stilargo.Core.Soldiers;

namespace Stilargo.Core.Hud
{
    /// <summary>
    /// What the recruit panel shows and does: one offer per tier, and one specialist offer per skill. All offers
    /// share the barracks' cooldown and cap, so one status line tells why none can be bought.
    /// </summary>
    public sealed class RecruitMenu
    {
        private const string TitleText = "Recruits";
        private const string RawFormat = "Raw recruit (${0})";
        private const string TrainedFormat = "Trained soldier (${0})";
        private const string SpecialistHeaderFormat = "Specialist (${0}):";
        private const string ReadyText = "Ready";
        private const string TrainingFormat = "Training... {0} s";
        private const string AtCapacityText = "Barracks full";
        private const string StrengthFormat = "Soldiers: {0} / {1}";

        private readonly Barracks _barracks;

        public RecruitMenu(Barracks barracks)
        {
            _barracks = barracks ?? throw new ArgumentNullException(nameof(barracks));
            SpecialistOffers = SkillSet.All.Select(RecruitOrder.Specialist).ToArray();
        }

        public string Title => TitleText;

        public IReadOnlyList<RecruitOrder> TierOffers { get; } = new[] { RecruitOrder.Raw, RecruitOrder.Trained };

        /// <summary>One specialist offer per skill, in skill display order.</summary>
        public IReadOnlyList<RecruitOrder> SpecialistOffers { get; }

        public string StrengthText => string.Format(StrengthFormat, _barracks.LivingUnits, _barracks.Settings.MaxLivingUnits);

        public string SpecialistHeader => string.Format(SpecialistHeaderFormat, _barracks.CostOf(RecruitOrder.Specialist(default)));

        /// <summary>Why nothing can be recruited right now, or that the barracks is ready.</summary>
        public string StatusText
        {
            get
            {
                switch (_barracks.Check(RecruitOrder.Raw))
                {
                    case RecruitResult.CoolingDown:
                        return string.Format(TrainingFormat, (int)Math.Ceiling(_barracks.CooldownRemainingSeconds));
                    case RecruitResult.AtCapacity:
                        return AtCapacityText;
                    default:
                        return ReadyText;
                }
            }
        }

        public string OfferLabel(RecruitOrder order)
        {
            if (order.IsSpecialist)
            {
                return order.Specialty.ToString();
            }

            return string.Format(order.Tier == RecruitTier.Raw ? RawFormat : TrainedFormat, _barracks.CostOf(order));
        }

        public bool CanRecruit(RecruitOrder order)
        {
            return _barracks.Check(order) == RecruitResult.Recruited;
        }

        public RecruitResult Recruit(RecruitOrder order)
        {
            return _barracks.TryRecruit(order);
        }
    }
}
