namespace Stilargo.Core.City.Growth
{
    /// <summary>One climber model: its name and how much wall it takes at full size.</summary>
    public sealed class ClimberPatch
    {
        public ClimberPatch(string name, float widthMetres, float heightMetres)
        {
            Name = name;
            WidthMetres = widthMetres;
            HeightMetres = heightMetres;
        }

        public string Name { get; }

        public float WidthMetres { get; }

        public float HeightMetres { get; }
    }
}
