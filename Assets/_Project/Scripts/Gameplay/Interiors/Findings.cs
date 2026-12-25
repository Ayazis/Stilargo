using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Capture;
using Stilargo.Core.Combat;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>What there is to see in an opened container.</summary>
    public readonly struct Findings
    {
        private readonly SmallFind[] _small;

        public Findings(bool hasCash, bool hasKey, bool hasRifle)
            : this(hasCash, hasKey, hasRifle, Array.Empty<SmallFind>())
        {
        }

        private Findings(bool hasCash, bool hasKey, bool hasRifle, SmallFind[] small)
        {
            HasCash = hasCash;
            HasKey = hasKey;
            HasRifle = hasRifle;
            _small = small;
        }

        public bool HasCash { get; }

        public bool HasKey { get; }

        public bool HasRifle { get; }

        public IReadOnlyList<SmallFind> Small => _small ?? Array.Empty<SmallFind>();

        /// <summary>What lies in <paramref name="item"/> as it opens, before the soldier takes it.</summary>
        public static Findings In(SearchContainer item)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            return new Findings(item.MoneyFound > 0, item.FoundKey, item.FoundRifle).With(SmallFindsIn(item.Supplies));
        }

        public Findings With(IEnumerable<SmallFind> small)
        {
            return new Findings(HasCash, HasKey, HasRifle, (small ?? throw new ArgumentNullException(nameof(small))).ToArray());
        }

        private static IEnumerable<SmallFind> SmallFindsIn(ContainerSupplies supplies)
        {
            if (supplies.Pocket == PackItem.Bandage)
            {
                yield return SmallFind.Bandage;
            }

            if (supplies.Knife)
            {
                yield return SmallFind.Knife;
            }

            if (supplies.Pistol)
            {
                yield return SmallFind.Pistol;
            }
        }
    }
}
