namespace Stilargo.Core.Animation
{
    /// <summary>Counts foot plants crossed in the soldier's looping standing gait.</summary>
    public sealed class FootstepCycle
    {
        // The walk and jog plant their feet at the start and midpoint of each loop.
        private const int PlantsPerLoop = 2;
        private const int BeforeFirstPlant = -1;
        private int _lastPlant = BeforeFirstPlant;

        public int Advance(float normalizedTime)
        {
            int currentPlant = (int)(normalizedTime * PlantsPerLoop);
            if (currentPlant <= _lastPlant)
            {
                return 0;
            }

            int plantsCrossed = currentPlant - _lastPlant;
            _lastPlant = currentPlant;
            return plantsCrossed;
        }

        public void Reset()
        {
            _lastPlant = BeforeFirstPlant;
        }
    }
}
