using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Interiors;

namespace Stilargo.Core.Capture
{
    /// <summary>
    /// Rolls what a searched room turns up: money with the configured chance, else nothing. The room's kind scales
    /// the chance (capped at 1) and the amount.
    /// </summary>
    public sealed class RoomLoot
    {
        private readonly CaptureSettings _settings;
        private readonly IRandomSource _random;

        public RoomLoot(CaptureSettings settings, IRandomSource random)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        /// <summary>The money found in one room of this kind; 0 when it was empty.</summary>
        public int Roll(RoomKind kind)
        {
            if (kind == null)
            {
                throw new ArgumentNullException(nameof(kind));
            }

            float chance = Math.Min(1f, _settings.LootChancePerRoom * kind.LootChanceMultiplier);
            if (_random.NextFloat() >= chance)
            {
                return 0;
            }

            int choices = _settings.LootMaxMoney - _settings.LootMinMoney + 1;
            int money = _settings.LootMinMoney + Math.Min(choices - 1, (int)(_random.NextFloat() * choices));
            return (int)Math.Round(money * kind.LootMoneyMultiplier, MidpointRounding.AwayFromZero);
        }
    }
}
