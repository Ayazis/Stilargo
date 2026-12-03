using System;
using System.Collections.Generic;
using Stilargo.Core.Recruitment;
using Stilargo.Core.Soldiers;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Picks which tier the rival recruits: a specialist when it can afford one, else a trained soldier, else a raw
    /// recruit. Specialists rotate through a fixed skill order so the squad gets a mix.
    /// </summary>
    public sealed class RivalRecruitChoice
    {
        private static readonly IReadOnlyList<Skill> SpecialtyRotation = new[] { Skill.Marksmanship, Skill.Medical, Skill.Assault };

        private readonly Barracks _barracks;
        private int _nextSpecialty;

        public RivalRecruitChoice(Barracks barracks)
        {
            _barracks = barracks ?? throw new ArgumentNullException(nameof(barracks));
        }

        public Barracks Barracks => _barracks;

        public RecruitResult TryRecruit()
        {
            RecruitOrder specialist = RecruitOrder.Specialist(SpecialtyRotation[_nextSpecialty]);
            if (_barracks.Check(specialist) == RecruitResult.Recruited)
            {
                _barracks.TryRecruit(specialist);
                _nextSpecialty = (_nextSpecialty + 1) % SpecialtyRotation.Count;
                return RecruitResult.Recruited;
            }

            return _barracks.Check(RecruitOrder.Trained) == RecruitResult.Recruited
                ? _barracks.TryRecruit(RecruitOrder.Trained)
                : _barracks.TryRecruit(RecruitOrder.Raw);
        }
    }
}
