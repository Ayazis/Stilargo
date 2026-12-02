using System;
using Stilargo.Core.Economy;
using Stilargo.Core.Fortification;
using Stilargo.Core.Income;

namespace Stilargo.Core.Rival
{
    /// <summary>The rival's money and the shops it spends it in, the same ones the player uses.</summary>
    public sealed class RivalPurse
    {
        public RivalPurse(Wallet wallet, FortificationShop shop, HouseRepair repair)
        {
            Wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            Shop = shop ?? throw new ArgumentNullException(nameof(shop));
            Repair = repair ?? throw new ArgumentNullException(nameof(repair));
        }

        public Wallet Wallet { get; }

        public FortificationShop Shop { get; }

        public HouseRepair Repair { get; }
    }
}
