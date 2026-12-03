using System;
using Stilargo.Core.Combat;

namespace Stilargo.Core.Capture
{
    /// <summary>Rolls what a searched room turns up: money with the configured chance, else nothing.</summary>
    public sealed class RoomLoot
    {
        private readonly CaptureSettings _settings;
        private readonly IRandomSource _random;

        public RoomLoot(CaptureSettings settings, IRandomSource random)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        /// <summary>The money found in one room; 0 when it was empty.</summary>
        public int Roll()
        {
            if (_random.NextFloat() >= _settings.LootChancePerRoom)
            {
                return 0;
            }

            int choices = _settings.LootMaxMoney - _settings.LootMinMoney + 1;
            return _settings.LootMinMoney + Math.Min(choices - 1, (int)(_random.NextFloat() * choices));
        }
    }
}
