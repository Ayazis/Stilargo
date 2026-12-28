using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Capture;

namespace Stilargo.Core.Hud
{
    /// <summary>Opens when a soldier finds something the player must not miss: what it is and what to do with it.</summary>
    public sealed class ImportantFindNotice
    {
        public const string DismissLabel = "Got it";

        private ImportantFindNotice(ImportantFind kind, string title, string description)
        {
            Kind = kind;
            Title = title;
            Description = description;
        }

        public event Action<bool> OpenChanged;

        public ImportantFind Kind { get; }

        public string Title { get; }

        public string Description { get; }

        public string StepsTitle { get; private set; }

        /// <summary>What to do with it, in the order the player does it.</summary>
        public IReadOnlyList<string> Steps { get; private set; }

        public string Warning { get; private set; }

        public bool IsOpen { get; private set; }

        /// <summary>The knife, with how the silent takedown works.</summary>
        public static ImportantFindNotice OfKnife(HouseSearch search)
        {
            var notice = new ImportantFindNotice(
                ImportantFind.Knife,
                "Field knife",
                "A worn blade with a leather grip. It cuts deeper than bare fists and never runs out of ammunition.")
            {
                StepsTitle = "Silent takedown from behind",
                Steps = new[]
                {
                    "Select the Knife.",
                    "Point at a mutant that hasn't noticed you and click the mutant.",
                    "The soldier crouches, sneaks behind it and kills it without a sound."
                },
                Warning = "If the mutant turns round or becomes alert, the chance is lost."
            };
            Require(search).KnifeFound += () => notice.SetOpen(true);
            return notice;
        }

        /// <summary>The medicine the Pharmacy scenario is about, with the way back.</summary>
        public static ImportantFindNotice OfMedicine(HouseSearch search)
        {
            var notice = new ImportantFindNotice(
                ImportantFind.Medicine,
                "You found the medicine",
                "The pills your companion needs. They take no space in your pack.")
            {
                StepsTitle = "Bring it home",
                Steps = new[]
                {
                    "Get back to the rowing boat and cross the canal.",
                    "Climb into the safe house and go upstairs.",
                    "Left-click your companion to give the medicine."
                },
                Warning = "The noise has drawn mutants to the pharmacy. Leave quickly."
            };
            Require(search).ItemsFound += items =>
            {
                if (items.Any(item => item.Kind == FoundKind.Medicine))
                {
                    notice.SetOpen(true);
                }
            };
            return notice;
        }

        public void Dismiss()
        {
            SetOpen(false);
        }

        private static HouseSearch Require(HouseSearch search)
        {
            return search ?? throw new ArgumentNullException(nameof(search));
        }

        private void SetOpen(bool isOpen)
        {
            if (IsOpen == isOpen)
            {
                return;
            }

            IsOpen = isOpen;
            OpenChanged?.Invoke(isOpen);
        }
    }
}
