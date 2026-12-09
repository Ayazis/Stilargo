using System;

namespace Stilargo.Core.Interiors
{
    /// <summary>
    /// A kind of room (hall, stairs, attic...). Its search time and loot are multipliers on the base values in
    /// <c>Capture.json</c>, so the base values stay the one place to tune overall pacing.
    /// </summary>
    public sealed class RoomKind
    {
        public const string DefaultId = "Room";

        public RoomKind(string id, string displayName)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A room kind needs an id.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException($"Room kind '{id}' needs a display name.", nameof(displayName));
            }

            Id = id;
            DisplayName = displayName;
        }

        public string Id { get; }

        public string DisplayName { get; }

        /// <summary>Search time relative to <c>searchSecondsPerRoom</c>; 1 is a standard room.</summary>
        public float SearchTimeMultiplier { get; private set; } = 1f;

        /// <summary>Loot chance relative to <c>lootChancePerRoom</c>; the result is capped at 1.</summary>
        public float LootChanceMultiplier { get; private set; } = 1f;

        /// <summary>Loot amount relative to <c>lootMinMoney</c>..<c>lootMaxMoney</c>.</summary>
        public float LootMoneyMultiplier { get; private set; } = 1f;

        public RoomKind WithSearchTime(float multiplier)
        {
            if (!(multiplier > 0f) || float.IsInfinity(multiplier))
            {
                throw new ArgumentOutOfRangeException(nameof(multiplier), multiplier, $"Room kind '{Id}': search time multiplier must be positive and finite.");
            }

            SearchTimeMultiplier = multiplier;
            return this;
        }

        public RoomKind WithLoot(float chanceMultiplier, float moneyMultiplier)
        {
            RequireZeroOrMore(chanceMultiplier, nameof(chanceMultiplier));
            RequireZeroOrMore(moneyMultiplier, nameof(moneyMultiplier));
            LootChanceMultiplier = chanceMultiplier;
            LootMoneyMultiplier = moneyMultiplier;
            return this;
        }

        private void RequireZeroOrMore(float value, string name)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, $"Room kind '{Id}': loot multipliers must be zero or more and finite.");
            }
        }
    }
}
