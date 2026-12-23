namespace Stilargo.Core.Sound
{
    /// <summary>A sound at one point: how far it travelled to get there and how much further it could still go.</summary>
    public readonly struct SoundSample
    {
        public SoundSample(float travelledMetres, float rangeLeftMetres)
        {
            TravelledMetres = travelledMetres;
            RangeLeftMetres = rangeLeftMetres;
        }

        public float TravelledMetres { get; }

        /// <summary>Zero or less where the sound can no longer be heard.</summary>
        public float RangeLeftMetres { get; }
    }
}
