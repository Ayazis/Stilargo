using System;
using Stilargo.Core.Fortification;
using Stilargo.Core.Soldiers;
using Stilargo.Core.Training;

namespace Stilargo.Core.Hud
{
    /// <summary>
    /// The training toggle on the selected house: each press moves it to the next skill, and past the last skill
    /// back to off. Soldiers garrisoned there drill that skill but keep less of their slots' cover.
    /// </summary>
    public sealed class TrainingMenu
    {
        private const string OffLabel = "Training: off";
        private const string SkillFormat = "Training: {0}";

        // The panel asks for the label every frame; it is formatted again only when the skill changes.
        private readonly TextMemo<int> _skillLabel = new TextMemo<int>(skill => string.Format(SkillFormat, (Skill)skill));

        private readonly ClaimTarget _target;
        private readonly TrainingGrounds _grounds;

        public TrainingMenu(ClaimTarget target, TrainingGrounds grounds)
        {
            _target = target ?? throw new ArgumentNullException(nameof(target));
            _grounds = grounds ?? throw new ArgumentNullException(nameof(grounds));
        }

        /// <summary>True while a standing house of the player's is selected.</summary>
        public bool HasHouse => _target.SelectedHouse != null && _target.SelectedHouse.IsAlive;

        public string ButtonText
        {
            get
            {
                if (!HasHouse || !_grounds.TryGetSkill(_target.SelectedHouse, out Skill skill))
                {
                    return OffLabel;
                }

                return _skillLabel.For((int)skill);
            }
        }

        public void Cycle()
        {
            if (!HasHouse)
            {
                return;
            }

            ClaimedHouse house = _target.SelectedHouse;
            if (!_grounds.TryGetSkill(house, out Skill current))
            {
                _grounds.Train(house, SkillSet.All[0]);
                return;
            }

            int next = IndexOf(current) + 1;
            if (next >= SkillSet.All.Count)
            {
                _grounds.Stop(house);
                return;
            }

            _grounds.Train(house, SkillSet.All[next]);
        }

        private static int IndexOf(Skill skill)
        {
            for (int index = 0; index < SkillSet.All.Count; index++)
            {
                if (SkillSet.All[index] == skill)
                {
                    return index;
                }
            }

            throw new ArgumentOutOfRangeException(nameof(skill), skill, "Unknown skill.");
        }
    }
}
