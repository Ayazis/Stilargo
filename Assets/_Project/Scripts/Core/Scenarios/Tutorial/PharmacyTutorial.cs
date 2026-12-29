using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.Scenarios.Tutorial
{
    /// <summary>
    /// Teaches the game during the Pharmacy scenario: one hint at a time below the goal, which goes once the player has
    /// done what it says. It never stops the game.
    /// </summary>
    public sealed class PharmacyTutorial
    {
        private readonly IReadOnlyList<Lesson> _lessons;
        private Lesson _shown;

        public PharmacyTutorial(ITutorialFacts facts, TutorialSettings settings)
        {
            if (facts == null || settings == null)
            {
                throw new ArgumentNullException(facts == null ? nameof(facts) : nameof(settings));
            }

            // What comes up by itself goes before the lessons of the goal, which can wait.
            _lessons = AnyTime(facts, settings.OptionalHintSeconds)
                .Concat(DarkHouse(facts, settings.OptionalHintSeconds))
                .Concat(SafeHouse(facts, settings.OptionalHintSeconds))
                .Concat(PharmacyAndBack(facts))
                .ToList();
        }

        /// <summary>The hint to show now; empty when there is nothing to explain.</summary>
        public string Text => _shown == null ? string.Empty : _shown.Text;

        /// <param name="goal">What the player is after; null once nothing is left.</param>
        public void Tick(PharmacyMilestone? goal, float seconds)
        {
            foreach (Lesson lesson in _lessons)
            {
                lesson.Review();
            }

            _shown = goal.HasValue ? _lessons.FirstOrDefault(lesson => lesson.Suits(goal.Value)) : null;
            _shown?.Show(seconds);
        }

        private static IEnumerable<Lesson> AnyTime(ITutorialFacts facts, float optionalSeconds)
        {
            yield return new Lesson(null, () => "Trust them and they fight for you. Trade and they leave. Taking them down needs the knife.", () => false)
                .While(() => facts.IsTalking);
            yield return new Lesson(null, () => "A mutant is on to you, and that is a fight you can't win. Double right-click to run, get out of its sight and crouch.", () => false)
                .While(() => facts.IsHunted)
                .ForAtMost(optionalSeconds);
            yield return new Lesson(null, () => "Other mutants raise the alarm when they find a body. Press Carry body to pick it up.", () => facts.IsCarryingBody)
                .While(() => facts.CanCarryBody)
                .ForAtMost(optionalSeconds);
            yield return new Lesson(null, () => "Walk to a cupboard and press Hide in cupboard, or press Put down.", () => false)
                .While(() => facts.IsCarryingBody)
                .ForAtMost(optionalSeconds);
        }

        private static IEnumerable<Lesson> DarkHouse(ITutorialFacts facts, float optionalSeconds)
        {
            yield return For(PharmacyMilestone.LightFound, "Right-click the floor to walk there. Double right-click to run, but running is loud.", () => facts.HasWalked);
            yield return For(PharmacyMilestone.LightFound, "Move the camera with W A S D, turn it with Q and E, zoom with the mouse wheel.", () => facts.HasMovedCamera).ForAtMost(optionalSeconds);
            yield return For(PharmacyMilestone.LightFound, "Left-click the shining flashlight on the floor to pick it up.");
            yield return For(PharmacyMilestone.BandageFound, "A mutant guards the bandages. Go to a shut door and press V to peek past it.", () => facts.HasPeeked).ForAtMost(optionalSeconds);
            yield return For(PharmacyMilestone.BandageFound, "Mutants notice your light, also in their back. Press L to switch it off and on.", () => facts.HasDarkened).ForAtMost(optionalSeconds);
            yield return For(PharmacyMilestone.BandageFound, "Press Ctrl to crouch: mutants see and hear you less. Stay out of the cone on the floor, that is what they see.", () => facts.HasSneaked).ForAtMost(optionalSeconds);
            yield return For(PharmacyMilestone.BandageFound, "Lure the mutant away: press Distract, then right-click the far end of the room, away from the bandages.", () => facts.HasThrown).ForAtMost(optionalSeconds);
            yield return For(PharmacyMilestone.BandageFound, "Sneak to the white first-aid case and left-click it.");
            yield return For(PharmacyMilestone.WoundTreated, "Sneak out before the mutant comes back and left-click the door to shut it. Once it has lost you, press Bandage at the bottom of the screen.");
            yield return For(PharmacyMilestone.KnifeFound, "The key fits a cupboard in another room. Left-click cupboards and drawers to open them.");
        }

        private static IEnumerable<Lesson> SafeHouse(ITutorialFacts facts, float optionalSeconds)
        {
            yield return For(PharmacyMilestone.CompanionFound, "With the knife you can take out a mutant that hasn't noticed you: left-click it and you sneak up from behind.", () => facts.HasTakenDown).ForAtMost(optionalSeconds);
            yield return For(PharmacyMilestone.CompanionFound, "Go to the room with the stairs and press Take stairs up.");
            yield return For(PharmacyMilestone.CanalCrossed, "Your companion needs medicine. First make the house safe: left-click the pile of planks and search drawers for more.", () => facts.HasPlanks || facts.HasBarricaded || facts.HasLeftHouse);
            yield return For(PharmacyMilestone.CanalCrossed, "Right-click an outside door from inside to nail planks over it. Mutants can't climb through windows, but you can: that is your way out and back in.", () => facts.HasBarricaded || facts.HasLeftHouse);
            yield return For(PharmacyMilestone.CanalCrossed, "Left-click a window to climb out, or leave by a door. Press V at a window to look outside first.", () => facts.HasLeftHouse)
                .ForAtMost(optionalSeconds);
            yield return For(PharmacyMilestone.CanalCrossed, "Mutants patrol on the way: crouch behind the thickets until they turn their backs.").ForAtMost(optionalSeconds);
            yield return For(PharmacyMilestone.CanalCrossed, "The pharmacy is across the canal. Select everyone who comes along and left-click the rowing boat: it leaves when they are all there.");
        }

        private static IEnumerable<Lesson> PharmacyAndBack(ITutorialFacts facts)
        {
            yield return For(PharmacyMilestone.PharmacyReached, "More mutants patrol this bank. The boat stays here for the way back, so remember where it lies.");
            yield return For(PharmacyMilestone.MedicineTaken, "The storeroom is locked: point at a door to see which one it is. Search the rooms near it for the key, or left-click the door to force it, which is loud.", () => facts.IsStoreroomOpen);
            yield return For(PharmacyMilestone.MedicineTaken, "The storeroom is open. The medicine stands under a light, on top of the furniture. Left-click it; it takes no space in your pack.");
            yield return For(PharmacyMilestone.CanalCrossedBack, "The noise draws mutants. Left-click the boat to row back: they can't follow you over the water.");
            yield return For(PharmacyMilestone.HomeReached, "If you barricaded the door at home, climb in through a window without planks.");
            yield return For(PharmacyMilestone.CompanionTreated, "Your companion is upstairs. Left-click them to give the medicine.");
            yield return For(PharmacyMilestone.SiegeOver, "Mutants bash the doors. Right-click one from inside to nail planks over it again, and keep away from what gets in.");
        }

        // Without a way to tell that it was learned, a lesson lasts until its goal is reached.
        private static Lesson For(PharmacyMilestone goal, string text, Func<bool> isLearned = null)
        {
            return new Lesson(goal, () => text, isLearned ?? (() => false));
        }
    }
}
