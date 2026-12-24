using System.Collections.Generic;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Capture
{
    /// <summary>Lists what one visit to a container gave the soldier.</summary>
    internal static class ContainerFinds
    {
        /// <param name="item">The container just searched; its supplies hold what was taken this visit.</param>
        /// <param name="isFirstOpening">Only the first opening finds the key, rifle and cash.</param>
        public static List<FoundItem> Of(SearchContainer item, bool isFirstOpening)
        {
            var finds = new List<FoundItem>();
            if (isFirstOpening)
            {
                AddOpeningFinds(item, finds);
            }

            AddSupplies(item.Supplies, finds);
            if (finds.Count == 0 && isFirstOpening)
            {
                finds.Add(new FoundItem(FoundKind.Nothing, 0));
            }

            return finds;
        }

        private static void AddOpeningFinds(SearchContainer item, List<FoundItem> finds)
        {
            if (item.FoundKey)
            {
                finds.Add(new FoundItem(FoundKind.Key, 1));
            }

            if (item.FoundRifle)
            {
                finds.Add(new FoundItem(FoundKind.Rifle, 1));
            }

            if (item.MoneyFound > 0)
            {
                finds.Add(new FoundItem(FoundKind.Cash, item.MoneyFound));
            }
        }

        private static void AddSupplies(ContainerSupplies supplies, List<FoundItem> finds)
        {
            if (supplies.TookMedicine)
            {
                finds.Add(new FoundItem(FoundKind.Medicine, 1));
            }

            if (supplies.TookNote != null)
            {
                finds.Add(new FoundItem(FoundKind.Note, 1));
            }

            if (supplies.TookPistol)
            {
                finds.Add(new FoundItem(FoundKind.Pistol, 1));
            }

            if (supplies.TookRounds > 0)
            {
                finds.Add(new FoundItem(FoundKind.Rounds, supplies.TookRounds));
            }

            int planks = supplies.TookPlanks + (supplies.TookPocket == PackItem.Plank ? 1 : 0);
            if (planks > 0)
            {
                finds.Add(new FoundItem(FoundKind.Planks, planks));
            }

            if (supplies.TookPocket == PackItem.Bandage)
            {
                finds.Add(new FoundItem(FoundKind.Bandage, 1));
            }

            if (supplies.TookPocket == PackItem.Bottle)
            {
                finds.Add(new FoundItem(FoundKind.Bottle, 1));
            }
        }
    }
}
