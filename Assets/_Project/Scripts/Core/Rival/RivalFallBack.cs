using Stilargo.Core.Fortification;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Brings units home: into the rival's base house when it has one, else into cover where the squad started.
    /// Keeps its shelter between calls so units keep the spots they were given.
    /// </summary>
    public sealed class RivalFallBack
    {
        private RivalShelter _shelter;
        private RivalApproach _gathering;

        public void Send(RivalWorld world, IRivalUnit unit)
        {
            ClaimedHouse home = world.Surroundings.Houses.OwnBase;
            if (home != null)
            {
                ShelterIn(home).Take(world, unit);
                return;
            }

            if (_gathering == null)
            {
                _gathering = new RivalApproach(world.Squad.StartPosition);
            }

            if (unit.Orders.IsIdle)
            {
                _gathering.Send(world, unit);
            }
        }

        private RivalShelter ShelterIn(ClaimedHouse home)
        {
            if (_shelter == null || _shelter.House != home)
            {
                _shelter = new RivalShelter(home);
            }

            return _shelter;
        }
    }
}
