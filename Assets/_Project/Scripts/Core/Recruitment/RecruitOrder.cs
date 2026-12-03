using System;
using Stilargo.Core.Soldiers;

namespace Stilargo.Core.Recruitment
{
    /// <summary>What to recruit: a tier and, for a specialist, the skill they specialise in.</summary>
    public readonly struct RecruitOrder : IEquatable<RecruitOrder>
    {
        private RecruitOrder(RecruitTier tier, Skill specialty)
        {
            Tier = tier;
            Specialty = specialty;
        }

        public static RecruitOrder Raw => new RecruitOrder(RecruitTier.Raw, default);

        public static RecruitOrder Trained => new RecruitOrder(RecruitTier.Trained, default);

        public RecruitTier Tier { get; }

        /// <summary>The specialist's skill; meaningless for other tiers.</summary>
        public Skill Specialty { get; }

        public bool IsSpecialist => Tier == RecruitTier.Specialist;

        public static RecruitOrder Specialist(Skill specialty)
        {
            return new RecruitOrder(RecruitTier.Specialist, specialty);
        }

        public bool Equals(RecruitOrder other)
        {
            return Tier == other.Tier && (!IsSpecialist || Specialty == other.Specialty);
        }

        public override bool Equals(object obj)
        {
            return obj is RecruitOrder other && Equals(other);
        }

        public override int GetHashCode()
        {
            return IsSpecialist ? ((int)Tier * 31) + (int)Specialty : (int)Tier;
        }

        public override string ToString()
        {
            return IsSpecialist ? $"{Tier} ({Specialty})" : Tier.ToString();
        }
    }
}
