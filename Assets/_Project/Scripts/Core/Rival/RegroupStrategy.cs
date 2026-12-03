namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Pulls the squad back home when it is badly outnumbered by the player units it knows of: into its base house
    /// when it has one, else to where it started. There it waits for recruits instead of throwing units away.
    /// </summary>
    public sealed class RegroupStrategy : IRivalStrategy
    {
        private RivalFallBack _fallBack = new RivalFallBack();

        public string Name => "Regrouping";

        public float Score(RivalWorld world)
        {
            int known = world.Surroundings.Intel.KnownUnitCount + world.Surroundings.Intel.KnownMutantCount;
            if (known == 0)
            {
                return 0f;
            }

            float ratio = world.Squad.AvailableStrength / known;
            return ratio < world.Settings.Decisions.RegroupRatio ? world.Settings.Scores.Regroup : 0f;
        }

        public void Enter(RivalWorld world)
        {
            _fallBack = new RivalFallBack();
            foreach (IRivalUnit unit in world.Squad.Available)
            {
                // Turn round now, instead of finishing the walk the last strategy started.
                unit.Orders.Stop();
            }

            Tick(world, 0f);
        }

        public void Tick(RivalWorld world, float deltaSeconds)
        {
            foreach (IRivalUnit unit in world.Squad.Available)
            {
                _fallBack.Send(world, unit);
            }
        }
    }
}
