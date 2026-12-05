using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Soldiers;

namespace Stilargo.Core.Training
{
    /// <summary>
    /// Houses set up as training buildings, for both teams. Soldiers stationed in one slowly gain experience in its
    /// skill, up to the training cap, but keep less of their slots' bonus while they drill. A house stops training
    /// when it changes owner or falls.
    /// </summary>
    public sealed class TrainingGrounds : ISlotBonusScale
    {
        private const float FullShare = 1f;

        private readonly TrainingSettings _settings;
        private readonly SkillProgression _progression;
        private readonly IStationedSoldiers _stationed;
        private readonly Dictionary<ClaimedHouse, TrainingPost> _posts = new Dictionary<ClaimedHouse, TrainingPost>();
        private readonly List<ClaimedHouse> _lostPosts = new List<ClaimedHouse>();
        private readonly Dictionary<Soldier, float> _unawardedExperience = new Dictionary<Soldier, float>();

        public TrainingGrounds(TrainingSettings settings, SkillProgression progression, IStationedSoldiers stationed)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _progression = progression ?? throw new ArgumentNullException(nameof(progression));
            _stationed = stationed ?? throw new ArgumentNullException(nameof(stationed));
        }

        public TrainingSettings Settings => _settings;

        /// <summary>Starts (or switches) training in a house its owner holds.</summary>
        public void Train(ClaimedHouse house, Skill skill)
        {
            if (house == null)
            {
                throw new ArgumentNullException(nameof(house));
            }

            if (house.Owner == null || !house.IsAlive)
            {
                throw new InvalidOperationException("Only a standing house with an owner can train soldiers.");
            }

            _posts[house] = new TrainingPost(house.Owner.Value, skill);
        }

        public void Stop(ClaimedHouse house)
        {
            if (house == null)
            {
                throw new ArgumentNullException(nameof(house));
            }

            _posts.Remove(house);
        }

        /// <summary>The house's training skill; false when it does not train.</summary>
        public bool TryGetSkill(ClaimedHouse house, out Skill skill)
        {
            if (house == null)
            {
                throw new ArgumentNullException(nameof(house));
            }

            bool isTraining = IsActive(house);
            skill = isTraining ? _posts[house].Skill : default;
            return isTraining;
        }

        public float SlotBonusShareFor(GarrisonBuilding building)
        {
            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            return IsTrainingIn(building) ? _settings.SlotBonusShareWhileTraining : FullShare;
        }

        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be zero or more and finite.");
            }

            DropLostPosts();
            foreach (KeyValuePair<ClaimedHouse, TrainingPost> post in _posts)
            {
                Drill(post.Key, post.Value, deltaSeconds);
            }
        }

        private void Drill(ClaimedHouse house, TrainingPost post, float deltaSeconds)
        {
            foreach (Soldier soldier in _stationed.In(house.Building).Where(soldier => soldier.Team == post.Team))
            {
                if (soldier.Skills.LevelOf(post.Skill) >= _settings.MaxTrainingLevel)
                {
                    continue;
                }

                Award(soldier, post.Skill, deltaSeconds * _settings.ExperiencePerSecond);
            }
        }

        // Experience comes in whole points, so fractions are kept per soldier until they add up to one.
        private void Award(Soldier soldier, Skill skill, float points)
        {
            _unawardedExperience.TryGetValue(soldier, out float pending);
            pending += points;
            int whole = (int)pending;
            _unawardedExperience[soldier] = pending - whole;
            for (int point = 0; point < whole && soldier.Skills.LevelOf(skill) < _settings.MaxTrainingLevel; point++)
            {
                _progression.Award(soldier, skill, 1);
            }
        }

        private void DropLostPosts()
        {
            _lostPosts.Clear();
            foreach (ClaimedHouse house in _posts.Keys)
            {
                if (!IsActive(house))
                {
                    _lostPosts.Add(house);
                }
            }

            foreach (ClaimedHouse house in _lostPosts)
            {
                _posts.Remove(house);
            }
        }

        // A loop rather than LINQ: every garrisoned soldier asks this every frame.
        private bool IsTrainingIn(GarrisonBuilding building)
        {
            foreach (ClaimedHouse house in _posts.Keys)
            {
                if (house.Building == building && IsActive(house))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsActive(ClaimedHouse house)
        {
            return _posts.TryGetValue(house, out TrainingPost post) && house.IsAlive && house.Owner == post.Team;
        }
    }
}
