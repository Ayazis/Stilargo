using System;
using Stilargo.Core.Economy;

namespace Stilargo.Core.Hill
{
    /// <summary>Pays the side that alone holds the hill its money per second; nobody earns while it is free or contested.</summary>
    public sealed class HillReward
    {
        private readonly HillControl _hill;
        private readonly Wallet _playerWallet;
        private readonly Wallet _rivalWallet;
        private float _unpaidMoney;

        public HillReward(HillControl hill, Wallet playerWallet, Wallet rivalWallet)
        {
            _hill = hill ?? throw new ArgumentNullException(nameof(hill));
            _playerWallet = playerWallet ?? throw new ArgumentNullException(nameof(playerWallet));
            _rivalWallet = rivalWallet ?? throw new ArgumentNullException(nameof(rivalWallet));
        }

        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be zero or more and finite.");
            }

            Wallet holder = HolderWallet();
            if (holder == null)
            {
                _unpaidMoney = 0f;
                return;
            }

            Pay(holder, _hill.Settings.HolderMoneyPerSecond * deltaSeconds);
        }

        private Wallet HolderWallet()
        {
            switch (_hill.State)
            {
                case HillState.HeldByPlayer:
                    return _playerWallet;
                case HillState.HeldByRival:
                    return _rivalWallet;
                default:
                    return null;
            }
        }

        // Wallets take whole amounts, so fractions carry over while the same side keeps holding.
        private void Pay(Wallet holder, float amount)
        {
            _unpaidMoney += amount;
            int payable = (int)Math.Floor(_unpaidMoney);
            if (payable <= 0)
            {
                return;
            }

            _unpaidMoney -= payable;
            holder.Deposit(payable);
        }
    }
}
