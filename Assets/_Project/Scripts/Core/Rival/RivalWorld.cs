using System;
using System.Numerics;
using Stilargo.Core.Fortification;

namespace Stilargo.Core.Rival
{
    /// <summary>Everything a rival strategy acts on: its squad, the world around it and its tuning.</summary>
    public sealed class RivalWorld
    {
        public RivalWorld(RivalSquad squad, RivalSurroundings surroundings, RivalSettings settings)
        {
            Squad = squad ?? throw new ArgumentNullException(nameof(squad));
            Surroundings = surroundings ?? throw new ArgumentNullException(nameof(surroundings));
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public RivalSquad Squad { get; }

        public RivalSurroundings Surroundings { get; }

        /// <summary>How long the commander has been playing; the hill grows more pressing as the match drags on.</summary>
        public float ElapsedSeconds { get; private set; }

        public void AddTime(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be zero or more and finite.");
            }

            ElapsedSeconds += deltaSeconds;
        }

        /// <summary>The commander's tuning; a new style or difficulty replaces it mid-match.</summary>
        public RivalSettings Settings { get; private set; }

        /// <summary>Swaps in new tuning, e.g. after a style or difficulty change, and applies its enemy memory.</summary>
        public void UseSettings(RivalSettings settings)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Surroundings.Intel.UseMemory(settings.Decisions.EnemyMemorySeconds);
        }

        /// <summary>Where the squad falls back to and delivers loot: its base house's door, else where it started.</summary>
        public Vector3 Home
        {
            get
            {
                ClaimedHouse home = Surroundings.Houses.OwnBase;
                return home == null ? Squad.StartPosition : home.Position;
            }
        }
    }
}
