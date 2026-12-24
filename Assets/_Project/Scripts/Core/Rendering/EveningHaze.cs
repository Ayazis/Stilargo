namespace Stilargo.Core.Rendering
{
    /// <summary>The colour distance fades to in the evening, and how bright it is.</summary>
    public sealed class EveningHaze
    {
        public const float DefaultNits = 17000f;
        public static readonly LinearColor DefaultColor = new LinearColor(0.133f, 0.168f, 0.275f);
        public static readonly EveningHaze Default = new EveningHaze(DefaultColor, DefaultNits);

        public EveningHaze(LinearColor color, float nits)
        {
            LightingPreset.RequireNonNegative(nits, nameof(nits));
            Color = color;
            Nits = nits;
        }

        public LinearColor Color { get; }

        public float Nits { get; }
    }
}
