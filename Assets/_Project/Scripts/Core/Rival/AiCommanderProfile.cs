using System;
using Stilargo.Core.Hud;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// The style and difficulty one side's AI plays with. Each change rebuilds that side's tuning from the base
    /// values it started with, so styles and difficulties never stack on top of each other.
    /// </summary>
    public sealed class AiCommanderProfile : IAiProfileToggle
    {
        private readonly RivalWorld _world;
        private readonly RivalSettings _baseSettings;
        private readonly AiProfiles _profiles;
        private int _styleIndex;
        private int _difficultyIndex;

        public AiCommanderProfile(RivalWorld world, AiProfiles profiles, AiProfileChoice start)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _profiles = profiles ?? throw new ArgumentNullException(nameof(profiles));
            if (start == null)
            {
                throw new ArgumentNullException(nameof(start));
            }

            _baseSettings = world.Settings;
            _styleIndex = profiles.IndexOfStyle(start.Style);
            _difficultyIndex = profiles.IndexOfDifficulty(start.Difficulty);
            Apply();
        }

        public AiStyle Style => _profiles.Styles[_styleIndex];

        public AiDifficulty Difficulty => _profiles.Difficulties[_difficultyIndex];

        public string StyleName => Style.Name;

        public string DifficultyName => Difficulty.Name;

        public void NextStyle()
        {
            _styleIndex = (_styleIndex + 1) % _profiles.Styles.Count;
            Apply();
        }

        public void NextDifficulty()
        {
            _difficultyIndex = (_difficultyIndex + 1) % _profiles.Difficulties.Count;
            Apply();
        }

        private void Apply()
        {
            RivalDecisionSettings decisions = Difficulty.Apply(_baseSettings.Decisions, Style);
            RivalScoreSettings scores = Style.Apply(_baseSettings.Scores);
            _world.UseSettings(_baseSettings.With(decisions, scores));
        }
    }
}
