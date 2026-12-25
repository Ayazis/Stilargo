using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Injuries;
using Stilargo.Core.Match;

namespace Stilargo.Core.Scenarios
{
    /// <summary>
    /// One go at the Pharmacy scenario: how far the player got, how the companion and the siege stand, and whether it is
    /// won or lost. Won once the companion is treated and the attack on the house is over. Lost when the companion dies or
    /// nobody the player controls is left standing. The first result is final.
    /// </summary>
    public sealed class PharmacyRun : IMatchDecision
    {
        private readonly HashSet<PharmacyMilestone> _reached = new HashSet<PharmacyMilestone>();
        private readonly bool _isCompanionStable;

        public PharmacyRun(PharmacySettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            _isCompanionStable = settings.IsCompanionStable;
            Companion = new CompanionCondition(settings.CompanionSecondsPerStage);
            Siege = new HouseSiege(settings.Siege);
            Siege.Ended += () => Reach(PharmacyMilestone.SiegeOver);
        }

        public event Action<MatchOutcome> Decided;

        /// <summary>Raised the first time each milestone is reached.</summary>
        public event Action<PharmacyMilestone> MilestoneReached;

        public CompanionCondition Companion { get; }

        public HouseSiege Siege { get; }

        public PharmacyEnding Ending { get; private set; } = PharmacyEnding.None;

        public bool IsDecided => Ending != PharmacyEnding.None;

        /// <summary>
        /// The first thing still to do after the furthest point reached, so a step the player skipped is not asked for
        /// again; null once nothing is left.
        /// </summary>
        public PharmacyMilestone? Goal
        {
            get
            {
                for (PharmacyMilestone step = Furthest(); step <= PharmacyMilestone.SiegeOver; step++)
                {
                    if (!HasReached(step))
                    {
                        return step;
                    }
                }

                return HasReached(PharmacyMilestone.CompanionTreated) ? (PharmacyMilestone?)null : PharmacyMilestone.CompanionTreated;
            }
        }

        public bool HasReached(PharmacyMilestone milestone)
        {
            return _reached.Contains(milestone);
        }

        public void Reach(PharmacyMilestone milestone)
        {
            if (IsDecided || !_reached.Add(milestone))
            {
                return;
            }

            if (milestone == PharmacyMilestone.CompanionFound && !_isCompanionStable)
            {
                Companion.StartWorsening();
            }
            else if (milestone == PharmacyMilestone.HomeReached)
            {
                Siege.Begin();
            }

            MilestoneReached?.Invoke(milestone);
        }

        /// <summary>Notices what a soldier has found or had treated.</summary>
        public void Notice(SurvivorGear gear, SoldierVitals vitals)
        {
            ReachWhen(gear.HasFlashlight, PharmacyMilestone.LightFound);
            ReachWhen(gear.Bandages > 0, PharmacyMilestone.BandageFound);
            ReachWhen(!vitals.IsWounded, PharmacyMilestone.WoundTreated);
            ReachWhen(gear.HasKnife, PharmacyMilestone.KnifeFound);
        }

        /// <summary>Gives the companion the medicine; without it, or too late, nothing happens.</summary>
        public void TreatCompanion()
        {
            if (IsDecided || !HasReached(PharmacyMilestone.MedicineTaken) || Companion.IsTreated)
            {
                return;
            }

            Companion.Treat();
            Reach(PharmacyMilestone.CompanionTreated);
        }

        /// <param name="deltaSeconds">Time since the last call.</param>
        /// <param name="soldiersStanding">How many soldiers the player still controls.</param>
        /// <param name="attackersAlive">How many of the mutants sent at the house are still standing.</param>
        public void Tick(float deltaSeconds, int soldiersStanding, int attackersAlive)
        {
            if (IsDecided)
            {
                return;
            }

            Companion.Tick(deltaSeconds);
            Siege.Tick(deltaSeconds, attackersAlive);
            if (soldiersStanding == 0)
            {
                Decide(PharmacyEnding.EveryoneDown);
            }
            else if (Companion.IsDead)
            {
                Decide(PharmacyEnding.CompanionDied);
            }
            else if (Companion.IsTreated && Siege.IsOver)
            {
                Decide(PharmacyEnding.CompanionSaved);
            }
        }

        private void ReachWhen(bool isDone, PharmacyMilestone milestone)
        {
            if (isDone)
            {
                Reach(milestone);
            }
        }

        private PharmacyMilestone Furthest()
        {
            PharmacyMilestone furthest = PharmacyMilestone.LightFound;
            foreach (PharmacyMilestone milestone in _reached)
            {
                // The siege can end before the companion is treated, but treating them is still the goal then.
                if (milestone > furthest && milestone != PharmacyMilestone.SiegeOver)
                {
                    furthest = milestone;
                }
            }

            return furthest;
        }

        private void Decide(PharmacyEnding ending)
        {
            Ending = ending;
            Decided?.Invoke(ending == PharmacyEnding.CompanionSaved ? MatchOutcome.Won : MatchOutcome.Lost);
        }
    }
}
