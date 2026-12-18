namespace Stilargo.Gameplay.Interiors
{
    /// <summary>The timing of one opening.</summary>
    public readonly struct OpeningMotion
    {
        public OpeningMotion(float delaySeconds, float openSeconds, float lootShowSeconds)
        {
            DelaySeconds = delaySeconds;
            OpenSeconds = openSeconds;
            LootShowSeconds = lootShowSeconds;
        }

        public float DelaySeconds { get; }

        public float OpenSeconds { get; }

        public float LootShowSeconds { get; }
    }
}
